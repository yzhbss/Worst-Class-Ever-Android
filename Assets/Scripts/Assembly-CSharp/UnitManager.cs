using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Unity.Profiling;
using UnityEngine;
using cfg;
using libx;

public class UnitManager : MonoSingletonT<UnitManager>
{
	public class UnitSoundSource
	{
		public Unit sourceUnit;

		public ulong sourceUID;

		public Vector3 position;

		public float size;

		public float decaySpeed;
	}

	public struct GenerateRequest
	{
		public string path;

		public UniTaskCompletionSource<ObjectModel> taskSource;

		public bool fromPool;

		public GenerateRequest(string path, UniTaskCompletionSource<ObjectModel> taskSource, bool fromPool)
		{
			this.path = path;
			this.taskSource = taskSource;
			this.fromPool = fromPool;
		}
	}

	public delegate void RefAction(ref UnitDataNet arg);

	private static readonly ProfilerMarker CreateUnitMarker = new ProfilerMarker("Unit.CreateCommon");

	private static readonly GameplayProbe ReuseModelMarker = new GameplayProbe("Unit.Model.PoolLookup");

	private static readonly GameplayProbe LoadAssetMarker = new GameplayProbe("Unit.Model.RequestAsset");

	private static readonly GameplayProbe InstantiateModelMarker = new GameplayProbe("Unit.Model.RequestInstantiate");

	public Dictionary<ulong, Unit> unitsDict;

	private readonly Dictionary<ulong, List<Unit>> mountedUnits = new Dictionary<ulong, List<Unit>>();

	internal readonly List<ulong> ClassroomMechanismUIDs = new List<ulong>();

	internal readonly List<ulong> TrickVoiceSenseUIDs = new List<ulong>();

	internal readonly List<Unit> NpcCharacters = new List<Unit>();

	internal readonly List<Unit> NpcTeachers = new List<Unit>();

	internal readonly List<Unit> NpcSeats = new List<Unit>();

	internal readonly List<Unit> NpcToilets = new List<Unit>();

	internal readonly List<Unit> NpcBlackboards = new List<Unit>();

	internal readonly List<Unit> NpcDoors = new List<Unit>();

	internal readonly List<Unit> Pens = new List<Unit>();

	internal readonly List<Unit> NpcConveyors = new List<Unit>();

	private readonly Dictionary<(int floor, EUnitSubType type), List<Unit>> cleaningTargetsByFloor = new Dictionary<(int, EUnitSubType), List<Unit>>();

	private readonly Dictionary<Unit, int> cleaningTargetFloors = new Dictionary<Unit, int>();

	private readonly HashSet<ulong> recycledUnitUIDs = new HashSet<ulong>();

	private readonly Queue<ulong> recycledUnitOrder = new Queue<ulong>();

	private const int MaxRecycledUnitRecords = 4096;

	private Queue<GenerateRequest> generateQueue;

	public readonly List<UnitSoundSource> soundSources = new List<UnitSoundSource>();

	public static GameObjectPoolDic<ObjectModel> modelPool;

	private readonly UnitUIDAllocator mUIDAllocator = new UnitUIDAllocator();

	public int batchCount = 10;

	internal readonly List<MarkedUnitSpawn> MarkedUnitSpawns = new List<MarkedUnitSpawn>();

	public bool syncUnitOver;

	public bool isShowingLoading;

	public List<Unit> playerList = new List<Unit>();

	private int cachedStudentCount = -1;

	public Unit localPlayer { get; private set; }

	public ulong localPlayerUID => localPlayer?.UID ?? 0;

	public int localPlayerID => localPlayer?.ID ?? 0;

	public static uint UNIT_UID_INSTANCE_AUTOSYNC { get; private set; }

	public uint UIDJoinId => mUIDAllocator.JoinId;

	public int StudentCount
	{
		get
		{
			if (cachedStudentCount >= 0)
			{
				return cachedStudentCount;
			}
			int num = 0;
			foreach (Unit player in playerList)
			{
				if (player != null && player.isPlayer && player.IsStudent && !player.IsInBackrooms)
				{
					num++;
				}
			}
			return cachedStudentCount = num;
		}
	}

	internal event Action<ulong> MountedUnitsChanged;

	public event Action PlayerListChanged;

	internal IReadOnlyList<Unit> GetMountedUnits(ulong parentUID)
	{
		if (PortDllVm.HasHookMethod("GetMountedUnits")) PortDllVm.PrefixByMethod("GetMountedUnits", this, new object[] { parentUID });
		if (mountedUnits.TryGetValue(parentUID, out var value))
		{
			return value;
		}
		return Array.Empty<Unit>();
	}

	internal void NotifyPillarAvailability(ulong uid)
	{
		if (PortDllVm.HasHookMethod("NotifyPillarAvailability")) PortDllVm.PrefixByMethod("NotifyPillarAvailability", this, new object[] { uid });
		if (!mountedUnits.TryGetValue(uid, out var value))
		{
			return;
		}
		foreach (Unit item in value)
		{
			item.NameLabelVisibilityDirty = true;
		}
	
		if (PortDllVm.HasHookMethod("NotifyPillarAvailability")) PortDllVm.PostfixByMethod("NotifyPillarAvailability", this, new object[] { uid }, null);}

	internal void NotifyMountedItemChanged(ulong parentUID)
	{
		if (parentUID != 0L)
		{
			MountedUnitsChanged?.Invoke(parentUID);
		}
	}

	internal void ChangeMountParent(Unit unit, ulong previous, ulong current, bool orderChanged = false)
	{
		if (PortDllVm.HasHookMethod("ChangeMountParent")) PortDllVm.PrefixByMethod("ChangeMountParent", this, new object[] { unit, previous, current });
		if (previous == current && !orderChanged)
		{
			return;
		}
		if (previous != 0L && mountedUnits.TryGetValue(previous, out var value))
		{
			value.Remove(unit);
			if (value.Count == 0)
			{
				mountedUnits.Remove(previous);
			}
			MountedUnitsChanged?.Invoke(previous);
		}
		if (current == 0L || !unit.isActived || unit.IsDead)
		{
			return;
		}
		if (!mountedUnits.TryGetValue(current, out var value2))
		{
			mountedUnits.Add(current, value2 = new List<Unit>());
		}
		if (value2.Contains(unit))
		{
			return;
		}
		int num = value2.Count;
		MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.MountingPoint == EUnitPartType.BackpackContents)
		{
			while (num > 0 && value2[num - 1].GetData<RoleData>().NetData.MountingPointNet.BackpackOrder > mountingPointNet.BackpackOrder)
			{
				num--;
			}
		}
		value2.Insert(num, unit);
		MountedUnitsChanged?.Invoke(current);
		if (PortDllVm.HasHookMethod("ChangeMountParent")) PortDllVm.PostfixByMethod("ChangeMountParent", this, new object[] { unit, previous, current }, null);
	}

	internal IReadOnlyList<Unit> GetCleaningTargets(int floor, EUnitSubType type)
	{
		if (PortDllVm.HasHookMethod("GetCleaningTargets")) PortDllVm.PrefixByMethod("GetCleaningTargets", this, new object[] { floor, type });
		if (!cleaningTargetsByFloor.TryGetValue((floor, type), out var value))
		{
			return Array.Empty<Unit>();
		}
		return value;
	}

	internal void SetCleaningTargetFloor(Unit unit, int floor)
	{
		if (PortDllVm.HasHookMethod("SetCleaningTargetFloor")) PortDllVm.PrefixByMethod("SetCleaningTargetFloor", this, new object[] { unit, floor });
		EUnitSubType unitSubType = unit.UnitSubType;
		if (cleaningTargetFloors.TryGetValue(unit, out var value))
		{
			if (value == floor)
			{
				return;
			}
			List<Unit> list = cleaningTargetsByFloor[(value, unitSubType)];
			list.Remove(unit);
			if (list.Count == 0)
			{
				cleaningTargetsByFloor.Remove((value, unitSubType));
			}
			cleaningTargetFloors.Remove(unit);
		}
		if (floor > 0)
		{
			if (!cleaningTargetsByFloor.TryGetValue((floor, unitSubType), out var value2))
			{
				value2 = new List<Unit>();
				cleaningTargetsByFloor.Add((floor, unitSubType), value2);
			}
			value2.Add(unit);
			cleaningTargetFloors.Add(unit, floor);
		}
	
		if (PortDllVm.HasHookMethod("SetCleaningTargetFloor")) PortDllVm.PostfixByMethod("SetCleaningTargetFloor", this, new object[] { unit, floor }, null);}

	private List<Unit> GetNpcTargetList(EUnitSubType type)
	{
		if (PortDllVm.HasHookMethod("GetNpcTargetList")) PortDllVm.PrefixByMethod("GetNpcTargetList", this, new object[] { type });
		switch (type)
		{
		case EUnitSubType.Teacher:
		case EUnitSubType.Student:
		case EUnitSubType.Student_NPC:
			return NpcCharacters;
		case EUnitSubType.Chair:
		case EUnitSubType.ComputerChair:
		case EUnitSubType.Toilet:
			return NpcSeats;
		case EUnitSubType.Pen:
			return Pens;
		case EUnitSubType.BlackBoard:
			return NpcBlackboards;
		case EUnitSubType.ClassroomBackDoor:
			return NpcDoors;
		case EUnitSubType.ConveyorBelt:
			return NpcConveyors;
		default:
			return null;
		}
	}

	internal void RegisterNpcTarget(Unit unit)
	{
		if (PortDllVm.HasHookMethod("RegisterNpcTarget")) PortDllVm.PrefixByMethod("RegisterNpcTarget", this, new object[] { unit });
		EUnitSubType unitSubType = unit.UnitSubType;
		GetNpcTargetList(unitSubType)?.Add(unit);
		if (unitSubType == EUnitSubType.Teacher)
		{
			NpcTeachers.Add(unit);
		}
		if (unitSubType == EUnitSubType.Toilet)
		{
			NpcToilets.Add(unit);
		}
	
		if (PortDllVm.HasHookMethod("RegisterNpcTarget")) PortDllVm.PostfixByMethod("RegisterNpcTarget", this, new object[] { unit }, null);}

	internal void InvalidateStudentCount()
	{
		if (PortDllVm.HasHookMethod("InvalidateStudentCount")) PortDllVm.PrefixByMethod("InvalidateStudentCount", this, null);
		cachedStudentCount = -1;
		ClassroomManager.InvalidateMechanismProgress();
	
		if (PortDllVm.HasHookMethod("InvalidateStudentCount")) PortDllVm.PostfixByMethod("InvalidateStudentCount", this, null, null);}

	protected override void OnInit()
	{
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PrefixByMethod("OnInit", this, null);
		base.OnInit();
		unitsDict = new Dictionary<ulong, Unit>();
		MsgCenter.Register(161, InvalidateStudentCount);
		generateQueue = new Queue<GenerateRequest>();
		modelPool = new GameObjectPoolDic<ObjectModel>();
	
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PostfixByMethod("OnInit", this, null, null);}

	protected override void OnSingletonDestroy()
	{
		if (PortDllVm.HasHookMethod("OnSingletonDestroy")) PortDllVm.PrefixByMethod("OnSingletonDestroy", this, null);
		MsgCenter.UnRegister(161, this);
		base.OnSingletonDestroy();
		ClearRoomState();
		modelPool = null;
	
		if (PortDllVm.HasHookMethod("OnSingletonDestroy")) PortDllVm.PostfixByMethod("OnSingletonDestroy", this, null, null);}

	private void ClearQueue()
	{
		if (PortDllVm.HasHookMethod("ClearQueue")) PortDllVm.PrefixByMethod("ClearQueue", this, null);
		if (generateQueue != null)
		{
			while (generateQueue.Count > 0)
			{
				generateQueue.Dequeue().taskSource?.TrySetCanceled();
			}
		}
	
		if (PortDllVm.HasHookMethod("ClearQueue")) PortDllVm.PostfixByMethod("ClearQueue", this, null, null);}

	protected override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		SyncTransformComponet.UpdateScheduledItems(iDt);
		if (generateQueue != null && generateQueue.Count != 0)
		{
			int num = Mathf.Min(batchCount, generateQueue.Count);
			for (int i = 0; i < num; i++)
			{
				GenerateModel(generateQueue.Dequeue()).Forget();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}

	public UniTask<ObjectModel> LoadModel(string path, bool fromPool)
	{
		if (PortDllVm.HasHookMethod("LoadModel")) PortDllVm.PrefixByMethod("LoadModel", this, new object[] { path, fromPool });
		if (string.IsNullOrEmpty(path))
		{
			return UniTask.FromResult<ObjectModel>(null);
		}
		UniTaskCompletionSource<ObjectModel> uniTaskCompletionSource = new UniTaskCompletionSource<ObjectModel>();
		generateQueue.Enqueue(new GenerateRequest(path, uniTaskCompletionSource, fromPool));
		return uniTaskCompletionSource.Task;
	}

	public async UniTask GenerateModel(GenerateRequest request)
	{
		GameObject instance = null;
		try
		{
			if (string.IsNullOrEmpty(request.path) || request.path.EndsWith(".unity"))
			{
				throw new ArgumentException("模型加载路径无效：" + request.path, "path");
			}
			ObjectModel objectModel;
			using (ReuseModelMarker.Auto(null, request.path))
			{
				objectModel = ((!request.fromPool) ? null : modelPool?.Get(request.path));
			}
			if (objectModel != null)
			{
				request.taskSource?.TrySetResult(objectModel);
				return;
			}
			UniTask<GameObject> uniTask;
			using (LoadAssetMarker.Auto(null, request.path))
			{
				uniTask = AssetsMgr.LoadAssetAsync<GameObject>(request.path);
			}
			GameObject gameObject = await uniTask;
			if (gameObject == null)
			{
				throw new InvalidOperationException("模型资源加载失败：" + request.path);
			}
			AsyncInstantiateOperation<GameObject> handle;
			using (InstantiateModelMarker.Auto(null, request.path))
			{
				handle = UnityEngine.Object.InstantiateAsync(gameObject);
			}
			await handle.ToUniTask();
			if (handle.Result != null && handle.Result.Length != 0)
			{
				instance = handle.Result[0];
				objectModel = instance.GetOrAddComponent<ObjectModel>();
				if (objectModel != null)
				{
					objectModel.path = request.path;
				}
				request.taskSource?.TrySetResult(objectModel);
				return;
			}
			throw new InvalidOperationException("模型实例化失败：" + request.path);
		}
		catch (Exception exception)
		{
			if (instance != null)
			{
				UnityEngine.Object.Destroy(instance);
			}
			request.taskSource?.TrySetException(exception);
		}
	}

	public void PushModel(ObjectModel model)
	{
		if (PortDllVm.HasHookMethod("PushModel")) PortDllVm.PrefixByMethod("PushModel", this, new object[] { model });
		if (!(model == null) && !string.IsNullOrEmpty(model.path))
		{
			if (modelPool == null)
			{
				UnityEngine.Object.Destroy(model.gameObject);
			}
			else
			{
				modelPool.Push(model.path, model);
			}
		}
	
		if (PortDllVm.HasHookMethod("PushModel")) PortDllVm.PostfixByMethod("PushModel", this, new object[] { model }, null);}

	public void ClearRoomState()
	{
		if (PortDllVm.HasHookMethod("ClearRoomState")) PortDllVm.PrefixByMethod("ClearRoomState", this, null);
		DebugPerformanceComparison.Reset();
		syncUnitOver = false;
		MarkedUnitSpawns.Clear();
		if (MonoSingletonT<StudentNPCManager>.IsSingletonActive())
		{
			MonoSingletonT<StudentNPCManager>.Instance.Clear();
		}
		ClearQueue();
		soundSources.Clear();
		BackAllUnit();
		DrawerComponent.ClearFootprintCache();
		BedManager.Reset();
		recycledUnitUIDs.Clear();
		recycledUnitOrder.Clear();
		localPlayer = null;
		modelPool?.Dispose();
		modelPool = new GameObjectPoolDic<ObjectModel>();
		mUIDAllocator.Reset();
		UNIT_UID_INSTANCE_AUTOSYNC = 0u;
	
		if (PortDllVm.HasHookMethod("ClearRoomState")) PortDllVm.PostfixByMethod("ClearRoomState", this, null, null);}

	private ulong GenerateUID()
	{
		if (PortDllVm.HasHookMethod("GenerateUID")) PortDllVm.PrefixByMethod("GenerateUID", this, null);
		if (!mUIDAllocator.TryAllocate(out var uid))
		{
			throw new InvalidOperationException($"实体 UID 分配失败，入房编号:{mUIDAllocator.JoinId}，序号:{mUIDAllocator.LastSequence}");
		}
		return uid;
	}

	public ulong GenerateUnitUID()
	{
		if (PortDllVm.HasHookMethod("GenerateUnitUID")) PortDllVm.PrefixByMethod("GenerateUnitUID", this, null);
		return GenerateUID();
	}

	private ulong GetAutoSyncUID(uint setUID)
	{
		if (PortDllVm.HasHookMethod("GetAutoSyncUID")) PortDllVm.PrefixByMethod("GetAutoSyncUID", this, new object[] { setUID });
		if (setUID != 0)
		{
			UNIT_UID_INSTANCE_AUTOSYNC = Math.Max(UNIT_UID_INSTANCE_AUTOSYNC, setUID);
			return UnitUID.Compose(0u, setUID);
		}
		if (UNIT_UID_INSTANCE_AUTOSYNC == uint.MaxValue)
		{
			throw new InvalidOperationException("场景同步实体 UID 已耗尽。");
		}
		return UnitUID.Compose(0u, ++UNIT_UID_INSTANCE_AUTOSYNC);
	}

	public bool TryBeginUIDSession(uint joinId)
	{
		if (PortDllVm.HasHookMethod("TryBeginUIDSession")) PortDllVm.PrefixByMethod("TryBeginUIDSession", this, new object[] { joinId });
		return mUIDAllocator.TryInitialize(joinId);
	}

	public void SetAutoSyncUID(uint offset)
	{
		if (PortDllVm.HasHookMethod("SetAutoSyncUID")) PortDllVm.PrefixByMethod("SetAutoSyncUID", this, new object[] { offset });
		UNIT_UID_INSTANCE_AUTOSYNC = Math.Max(UNIT_UID_INSTANCE_AUTOSYNC, offset);
	
		if (PortDllVm.HasHookMethod("SetAutoSyncUID")) PortDllVm.PostfixByMethod("SetAutoSyncUID", this, new object[] { offset }, null);}

	public void BackUnit(ulong uid, bool removeImm = true)
	{
		if (PortDllVm.HasHookMethod("BackUnit")) PortDllVm.PrefixByMethod("BackUnit", this, new object[] { uid, removeImm });
		if (!unitsDict.TryGetValue(uid, out var value))
		{
			return;
		}
		if (removeImm)
		{
			if (recycledUnitUIDs.Add(value.UID))
			{
				recycledUnitOrder.Enqueue(value.UID);
				if (recycledUnitOrder.Count > 4096)
				{
					recycledUnitUIDs.Remove(recycledUnitOrder.Dequeue());
				}
			}
			ChangeMountParent(value, value.GetData<RoleData>()?.NetData.MountingPointNet.MountingUID ?? 0, 0uL);
			unitsDict.Remove(value.UID);
			if (MonoSingletonT<StudentNPCManager>.IsSingletonActive())
			{
				MonoSingletonT<StudentNPCManager>.Instance.RecycleCleaningTarget(uid);
			}
			if (value.TracksClassroomRound)
			{
				ClassroomMechanismUIDs.Remove(value.UID);
				TrickVoiceSenseUIDs.Remove(value.UID);
			}
			EUnitSubType unitSubType = value.UnitSubType;
			if (unitSubType == EUnitSubType.PunishPillar)
			{
				NotifyPillarAvailability(uid);
			}
			if (unitSubType == EUnitSubType.Broom || unitSubType == EUnitSubType.BroomStorage || unitSubType == EUnitSubType.Drawer)
			{
				SetCleaningTargetFloor(value, 0);
			}
			GetNpcTargetList(unitSubType)?.Remove(value);
			if (unitSubType == EUnitSubType.Teacher)
			{
				NpcTeachers.Remove(value);
			}
			if (unitSubType == EUnitSubType.Toilet)
			{
				NpcToilets.Remove(value);
			}
			if (playerList.Remove(value))
			{
				InvalidateStudentCount();
				PlayerListChanged?.Invoke();
			}
		}
		UpdateManager.RemoveUpdater(value);
		UpdateManager.RemoveFixedUpdater(value);
		UpdateManager.RemoveLateUpdater(value);
	
		if (PortDllVm.HasHookMethod("BackUnit")) PortDllVm.PostfixByMethod("BackUnit", this, new object[] { uid, removeImm }, null);}

	public void AddUnit(Unit unit)
	{
		if (PortDllVm.HasHookMethod("AddUnit")) PortDllVm.PrefixByMethod("AddUnit", this, new object[] { unit });
		if (!unitsDict.ContainsKey(unit.UID))
		{
			unitsDict.Add(unit.UID, unit);
		}
	
		if (PortDllVm.HasHookMethod("AddUnit")) PortDllVm.PostfixByMethod("AddUnit", this, new object[] { unit }, null);}

	public bool WasUnitRecycled(ulong uid)
	{
		if (PortDllVm.HasHookMethod("WasUnitRecycled")) PortDllVm.PrefixByMethod("WasUnitRecycled", this, new object[] { uid });
		return recycledUnitUIDs.Contains(uid);
	}

	public void BackAllUnit()
	{
		if (PortDllVm.HasHookMethod("BackAllUnit")) PortDllVm.PrefixByMethod("BackAllUnit", this, null);
		if (unitsDict == null)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		foreach (KeyValuePair<ulong, Unit> item in unitsDict)
		{
			list.Add(item.Value);
		}
		foreach (Unit item2 in list)
		{
			if (item2 != null && unitsDict.ContainsKey(item2.UID))
			{
				item2.Back();
			}
		}
		unitsDict.Clear();
		mountedUnits.Clear();
		ClassroomMechanismUIDs.Clear();
		TrickVoiceSenseUIDs.Clear();
		NpcCharacters.Clear();
		NpcTeachers.Clear();
		NpcSeats.Clear();
		NpcToilets.Clear();
		Pens.Clear();
		cleaningTargetsByFloor.Clear();
		cleaningTargetFloors.Clear();
		NpcBlackboards.Clear();
		NpcDoors.Clear();
		NpcConveyors.Clear();
		playerList.Clear();
		InvalidateStudentCount();
		localPlayer = null;
	
		if (PortDllVm.HasHookMethod("BackAllUnit")) PortDllVm.PostfixByMethod("BackAllUnit", this, null, null);}

	public async UniTask LoadPlayerModels()
	{
		if (unitsDict == null || unitsDict.Count == 0)
		{
			return;
		}
		List<UniTask> list = new List<UniTask>();
		foreach (KeyValuePair<ulong, Unit> item in unitsDict)
		{
			Unit value = item.Value;
			if (value != null && value.isPlayer)
			{
				ModelComponent component = value.GetComponent<ModelComponent>();
				if (component != null && !component.IsModelLoaded)
				{
					list.Add(component.LoadModel(fromPool: true));
				}
			}
		}
		if (list.Count > 0)
		{
			await UniTask.WhenAll(list);
		}
	}

	public void ResetPlayerData(bool useGravity = true)
	{
		if (PortDllVm.HasHookMethod("ResetPlayerData")) PortDllVm.PrefixByMethod("ResetPlayerData", this, new object[] { useGravity });
		foreach (Unit item in unitsDict.Values.Where((Unit unit) => unit.isPlayer).ToList())
		{
			if (item.isLocalPlayer)
			{
				item.GetComponent<InputComponent>()?.ForceStopMove();
				if (item.GetComponent<ForceComponent>() != null && item.GetComponent<ForceComponent>().rigidBody != null)
				{
					item.GetComponent<ForceComponent>().rigidBody.useGravity = useGravity;
				}
				item.GetComponent<AbilityComponent>()?.ResetAllAbility();
			}
		}
	
		if (PortDllVm.HasHookMethod("ResetPlayerData")) PortDllVm.PostfixByMethod("ResetPlayerData", this, new object[] { useGravity }, null);}

	public void HideLocalPlayerMesh()
	{
		if (PortDllVm.HasHookMethod("HideLocalPlayerMesh")) PortDllVm.PrefixByMethod("HideLocalPlayerMesh", this, null);
		foreach (Unit player in playerList)
		{
			player.RefreshBodyMesh();
		}
	
		if (PortDllVm.HasHookMethod("HideLocalPlayerMesh")) PortDllVm.PostfixByMethod("HideLocalPlayerMesh", this, null, null);}

	public void ClearNonPlayerUnits()
	{
		if (PortDllVm.HasHookMethod("ClearNonPlayerUnits")) PortDllVm.PrefixByMethod("ClearNonPlayerUnits", this, null);
		syncUnitOver = false;
		MarkedUnitSpawns.Clear();
		if (unitsDict == null || unitsDict.Count == 0)
		{
			return;
		}
		List<Unit> list = new List<Unit>();
		foreach (KeyValuePair<ulong, Unit> item in unitsDict)
		{
			Unit value = item.Value;
			if (value != null && !value.isPlayer)
			{
				list.Add(value);
			}
		}
		foreach (Unit item2 in list)
		{
			item2.Back();
		}
	
		if (PortDllVm.HasHookMethod("ClearNonPlayerUnits")) PortDllVm.PostfixByMethod("ClearNonPlayerUnits", this, null, null);}

	public Unit GetUnitByUID(ulong UID)
	{
		if (PortDllVm.HasHookMethod("GetUnitByUID")) PortDllVm.PrefixByMethod("GetUnitByUID", this, new object[] { UID });
		if (unitsDict == null)
		{
			return null;
		}
		if (unitsDict.TryGetValue(UID, out var value))
		{
			return value;
		}
		return null;
	}

	public Unit GetUnitByID(int ID)
	{
		if (PortDllVm.HasHookMethod("GetUnitByID")) PortDllVm.PrefixByMethod("GetUnitByID", this, new object[] { ID });
		foreach (Unit value in unitsDict.Values)
		{
			if (value.ID == ID)
			{
				return value;
			}
		}
		return null;
	}

	public bool IsUnitLocal(ulong UID)
	{
		if (PortDllVm.HasHookMethod("IsUnitLocal")) PortDllVm.PrefixByMethod("IsUnitLocal", this, new object[] { UID });
		if (unitsDict.IsNullOrEmpty())
		{
			return false;
		}
		if (unitsDict.TryGetValue(UID, out var value))
		{
			return value.isLocal;
		}
		return false;
	}

	public bool ExitUnit(ulong unitUID)
	{
		if (PortDllVm.HasHookMethod("ExitUnit")) PortDllVm.PrefixByMethod("ExitUnit", this, new object[] { unitUID });
		if (unitsDict.IsNullOrEmpty())
		{
			unitsDict = new Dictionary<ulong, Unit>();
			return false;
		}
		return unitsDict.ContainsKey(unitUID);
	}

	public Unit CreatePlayerDirectly(int id, Vector3 pos, bool isLocal, RefAction refAct = null, Vector3 rot = default(Vector3), ulong uid = 0uL, bool loadModelImmediately = true)
	{
		if (PortDllVm.HasHookMethod("CreatePlayerDirectly")) PortDllVm.PrefixByMethod("CreatePlayerDirectly", this, new object[] { id, pos, isLocal, refAct, rot, uid, loadModelImmediately });
		UnitDataNet data = CreateUnitNetData(id, pos, rot, refAct, uid);
		return CreatePlayer(data, isLocal, loadModelImmediately, allowExisting: false);
	}

	private bool CreateUnit(int id, ulong uid, bool isLocal, out Unit unit, bool ignoreLog = false)
	{
		if (ExitUnit(uid))
		{
			unit = unitsDict[uid];
			if (!ignoreLog)
			{
				DebugUtil.LogE($"CreateUnit，该uID，已经存在:{uid}");
			}
			return false;
		}
		unit = ObjectManager.comPools.Get<Unit>();
		unit.Init(id, uid, isLocal);
		return true;
	}

	public UnitDataNet CreateUnitNetData(int id, Vector3 pos, Vector3 rot, RefAction refAct = null, ulong uid = 0uL, bool syncMsg = true, bool fromPool = true)
	{
		if (PortDllVm.HasHookMethod("CreateUnitNetData")) PortDllVm.PrefixByMethod("CreateUnitNetData", this, new object[] { id, pos, rot, refAct, uid, syncMsg, fromPool });
		UnitDataNet arg = new UnitDataNet
		{
			ID = id,
			UID = ((uid != 0) ? uid : GenerateUID()),
			Position = pos,
			BornPosition = pos,
			Rotation = rot,
			IsInteraction = true,
			FromPool = fromPool
		};
		refAct?.Invoke(ref arg);
		int useToiletFoodLogic;
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(arg.ID);
			if (orDefault != null && orDefault.SubType == 601 && !ThrowablePeelFoodComponent.HasThrowablePeel(arg.ID) && arg.ID != 6101)
			{
				if (!arg.ToiletFoodLeftovers)
				{
					int currentFloor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
					if (currentFloor != 6 && currentFloor != 12)
					{
						if (arg.MountingPointNet.SourceDrawerUID != 0L)
						{
							Unit unitByUID = GetUnitByUID(arg.MountingPointNet.SourceDrawerUID);
							useToiletFoodLogic = ((unitByUID != null && unitByUID.GetComponent<DrawerComponent>()?.IsCleaningClassroomDesk == true) ? 1 : 0);
						}
						else
						{
							useToiletFoodLogic = 0;
						}
						goto IL_0132;
					}
				}
				useToiletFoodLogic = 1;
			}
			else
			{
				useToiletFoodLogic = 0;
			}
			goto IL_0132;
		}
		goto IL_0137;
		IL_0137:
		if ((arg.ID != 1001 && arg.ID != 2001 && arg.ID != 1002) & syncMsg)
		{
			SendUnitBornMessage(arg);
		}
		return arg;
		IL_0132:
		arg.UseToiletFoodLogic = (byte)useToiletFoodLogic != 0;
		goto IL_0137;
	}

	private void SendUnitBornMessage(UnitDataNet data)
	{
		if (PortDllVm.HasHookMethod("SendUnitBornMessage")) PortDllVm.PrefixByMethod("SendUnitBornMessage", this, new object[] { data });
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			UnitBornMessageResponse_S2C message = new UnitBornMessageResponse_S2C
			{
				unitUID = data.UID,
				netData = data
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		else
		{
			UnitBornMessageRequest_C2S message2 = new UnitBornMessageRequest_C2S
			{
				unitUID = data.UID,
				netData = data
			};
			MonoSingletonT<RoomManager>.Instance.SendToServer(message2);
		}
	
		if (PortDllVm.HasHookMethod("SendUnitBornMessage")) PortDllVm.PostfixByMethod("SendUnitBornMessage", this, new object[] { data }, null);}

	private static void AddTeacherSkillState(Unit unit, bool isServer)
	{
		if (PortDllVm.HasHookMethod("AddTeacherSkillState")) PortDllVm.PrefixByMethod("AddTeacherSkillState", null, new object[] { unit, isServer });
		if (unit.IsTeacher && (unit.isLocalPlayer | isServer) && unit.GetComponent<SkillComponent>() == null)
		{
			unit.AddComponent(ObjectManager.comPools.Get<SkillComponent>());
		}
	
		if (PortDllVm.HasHookMethod("AddTeacherSkillState")) PortDllVm.PostfixByMethod("AddTeacherSkillState", null, new object[] { unit, isServer }, null);}

	public Unit CreatePlayer(UnitDataNet data, bool isLocal, bool loadModelImmediately = true, bool allowExisting = true)
	{
		if (PortDllVm.HasHookMethod("CreatePlayer")) PortDllVm.PrefixByMethod("CreatePlayer", this, new object[] { data, isLocal, loadModelImmediately, allowExisting });
		if (!CreateUnit(data.ID, data.UID, isLocal, out var unit))
		{
			if (allowExisting && unit != null && unit.isPlayer && unit.ID == data.ID && (!isLocal || unit == localPlayer))
			{
				return unit;
			}
			DebugUtil.LogE($"CreatePlayer UID 冲突，拒绝使用已有实体:{data.UID}");
			return null;
		}
		unit.isPlayer = true;
		if (isLocal)
		{
			localPlayer = unit;
			localPlayer.isLocalPlayer = true;
		}
		else
		{
			unit.isOtherPlayer = true;
		}
		RoleData roleData = ObjectManager.comPools.Get<RoleData>();
		roleData.NetData = data;
		unit.AddData(roleData);
		TransformData transformData = ObjectManager.comPools.Get<TransformData>();
		transformData.Position = data.Position;
		transformData.Rotation = data.Rotation;
		unit.AddData(transformData);
		PlayerAttributesData data2 = ObjectManager.comPools.Get<PlayerAttributesData>();
		unit.AddData(data2);
		unit.AddComponent(ObjectManager.comPools.Get<RoleDataComponent>());
		ModelComponent modelComponent = ObjectManager.comPools.Get<ModelComponent>();
		unit.AddComponent(modelComponent);
		unit.AddComponent(ObjectManager.comPools.Get<PlayerInvisibilityComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<PlayerSpeedBoostComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<LocomotionComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<FsmComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<InputComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<ForceComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<SyncTransformComponet>());
		unit.AddComponent(ObjectManager.comPools.Get<AnimationComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<AbilityComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<TrickVoiceSenseComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<CorridorReturnComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<PlayerRunwayComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<EmojiComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<EffectComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<EyeFollowComponent>());
		if (unit.isLocalPlayer)
		{
			if (ConstantDefine.PlayerClimbingEnabled)
			{
				unit.AddComponent(ObjectManager.comPools.Get<MountainStaminaComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<PlayerClimbComponent>());
			}
			unit.AddComponent(ObjectManager.comPools.Get<CameraComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<FlashBlindComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<InkScreenComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<TargetComponent>());
			if (unit.IsTeacher)
			{
				AddTeacherSkillState(unit, isServer: false);
				unit.AddComponent(ObjectManager.comPools.Get<TeacherSprintComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<StudentItemUseComponent>());
			}
			else if (unit.IsStudent)
			{
				unit.AddComponent(ObjectManager.comPools.Get<StudentItemUseComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<StudentRadioExerciseComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<StudentComputerControlComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<StudentExamComponent>());
			}
		}
		if (unit.IsTeacher)
		{
			AddTeacherSkillState(unit, NetRuntime.IsServer);
			if (unit.ID == 1002 && (unit.isLocalPlayer || NetRuntime.IsServer))
			{
				unit.AddComponent(ObjectManager.comPools.Get<TeacherMeleeComponent>());
			}
			unit.AddComponent(ObjectManager.comPools.Get<CatchComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<TeacherStunComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<TeacherExhaustionComponent>());
		}
		else if (unit.IsStudent)
		{
			unit.AddComponent(ObjectManager.comPools.Get<StudentExamMemoryComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<BeCatchedComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentBedComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentSportsComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentRadioExercisePoseComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<PlayerShrinkComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<PlayerDroneComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentCrawlComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentTrickComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<NameLabelComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentInterectComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentStunComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<MouthItemUseComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentComputerExpressionComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentExpressionComponent>());
		}
		unit.SetAwake();
		UpdateManager.AddUpdater(unit);
		UpdateManager.AddFixedUpdater(unit);
		UpdateManager.AddLateUpdater(unit);
		if (loadModelImmediately)
		{
			modelComponent.LoadModel(data.FromPool).Forget();
		}
		if (isLocal)
		{
			MsgCenter.Broadcast(60);
		}
		playerList.TryAdd(unit);
		InvalidateStudentCount();
		PlayerListChanged?.Invoke();
		return unit;
	}

	public Unit CreateUnitAuto(UnitDataNet netData, bool isLocal = false)
	{
		if (PortDllVm.HasHookMethod("CreateUnitAuto")) PortDllVm.PrefixByMethod("CreateUnitAuto", this, new object[] { netData, isLocal });
		if (Tables.TbUnit.Get(netData.ID) == null)
		{
			return null;
		}
		return CreateCommonUnit(netData, isLocal);
	}

	public Unit CreateUnitAuto(int unitID, Vector3 position, Vector3 rotation, RefAction refAction = null)
	{
		if (PortDllVm.HasHookMethod("CreateUnitAuto")) PortDllVm.PrefixByMethod("CreateUnitAuto", this, new object[] { unitID, position, rotation, refAction });
		UnitDataNet netData = CreateUnitNetData(unitID, position, rotation, refAction, 0uL);
		return CreateUnitAuto(netData);
	}

	internal Unit CreateLooseItem(int itemID, Vector3 position, Vector3 rotation, bool serverSimulatedDrop = false)
	{
		if (PortDllVm.HasHookMethod("CreateLooseItem")) PortDllVm.PrefixByMethod("CreateLooseItem", this, new object[] { itemID, position, rotation });
		UnitDataNet data = CreateUnitNetData(itemID, position, rotation, delegate(ref UnitDataNet item)
		{
			item.MountingPointNet = new MountingPointDataNet
			{
				HaveValue = true,
				MountingPoint = EUnitPartType.None,
				IsInteraction = true,
				LayerName = "Interaction",
				ServerSimulatedDrop = serverSimulatedDrop,
				isSync = true
			};
		}, 0uL, NetRuntime.IsConnected);
		return CreateCommonUnit(data, isLocal: true);
	}

	public Unit CreateCommonUnitDirectly(int id, Vector3 pos, Vector3 rot = default(Vector3), RefAction refAct = null, bool fromPool = true)
	{
		if (PortDllVm.HasHookMethod("CreateCommonUnitDirectly")) PortDllVm.PrefixByMethod("CreateCommonUnitDirectly", this, new object[] { id, pos, rot, refAct, fromPool });
		UnitDataNet data = CreateUnitNetData(id, pos, rot, refAct, 0uL, syncMsg: true, fromPool);
		return CreateCommonUnit(data, isLocal: true);
	}

	public Unit CreateCommonUnit(UnitDataNet data, bool isLocal)
	{
		if (PortDllVm.HasHookMethod("CreateCommonUnit")) PortDllVm.PrefixByMethod("CreateCommonUnit", this, new object[] { data, isLocal });
		return CreateCommonUnit(data, isLocal, loadModelImmediately: true);
	}

	internal Unit CreateCommonUnit(UnitDataNet data, bool isLocal, bool loadModelImmediately)
	{
		if (PortDllVm.HasHookMethod("CreateCommonUnit")) PortDllVm.PrefixByMethod("CreateCommonUnit", this, new object[] { data, isLocal, loadModelImmediately });
		using (CreateUnitMarker.Auto())
		{
			if (!CreateUnit(data.ID, data.UID, isLocal, out var unit))
			{
				return unit;
			}
			RoleData roleData = ObjectManager.comPools.Get<RoleData>();
			roleData.NetData = data;
			unit.AddData(roleData);
			TransformData transformData = ObjectManager.comPools.Get<TransformData>();
			transformData.Position = data.Position;
			transformData.Rotation = data.Rotation;
			unit.AddData(transformData);
			unit.AddComponent(ObjectManager.comPools.Get<RoleDataComponent>());
			ModelComponent modelComponent = ObjectManager.comPools.Get<ModelComponent>();
			unit.AddComponent(modelComponent);
			unit.AddComponent(ObjectManager.comPools.Get<SyncTransformComponet>());
			unit.AddComponent(ObjectManager.comPools.Get<LocomotionComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<AnimationComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<ForceComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<EffectComponent>());
			GenerateComponentByType(unit);
			unit.SetAwake();
			UpdateManager.AddUpdater(unit);
			UpdateManager.AddFixedUpdater(unit);
			UpdateManager.AddLateUpdater(unit);
			if (loadModelImmediately)
			{
				modelComponent.LoadModel(data.FromPool).Forget();
			}
			unit.SetPosition(data.Position);
			unit.SetRotation(data.Rotation);
			return unit;
		}
	}

	public Unit CreateCommonUnitAndBindObject(UnitDataNet data, bool isLocal, ObjectModel markObj)
	{
		if (PortDllVm.HasHookMethod("CreateCommonUnitAndBindObject")) PortDllVm.PrefixByMethod("CreateCommonUnitAndBindObject", this, new object[] { data, isLocal, markObj });
		if (markObj == null)
		{
			Debug.LogError("MarkObjNull::::" + data.ID);
			return null;
		}
		if (!CreateUnit(data.ID, data.UID, isLocal, out var unit, ignoreLog: true))
		{
			unit.BindObject(markObj);
			return unit;
		}
		RoleData roleData = ObjectManager.comPools.Get<RoleData>();
		roleData.NetData = data;
		unit.AddData(roleData);
		TransformData transformData = ObjectManager.comPools.Get<TransformData>();
		transformData.Position = data.Position;
		transformData.Rotation = data.Rotation;
		unit.AddData(transformData);
		unit.AddComponent(ObjectManager.comPools.Get<RoleDataComponent>());
		ModelComponent comp = ObjectManager.comPools.Get<ModelComponent>();
		unit.AddComponent(comp);
		unit.AddComponent(ObjectManager.comPools.Get<LocomotionComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<SyncTransformComponet>());
		unit.AddComponent(ObjectManager.comPools.Get<AnimationComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<ForceComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<EffectComponent>());
		GenerateComponentByType(unit);
		unit.SetAwake();
		UpdateManager.AddUpdater(unit);
		UpdateManager.AddFixedUpdater(unit);
		UpdateManager.AddLateUpdater(unit);
		unit.BindObject(markObj);
		unit.SetPosition(data.Position);
		unit.SetRotation(data.Rotation);
		unit.ignoreJoinRoomInit = true;
		return unit;
	}

	internal DroneComponent CreateDroneUnit(int id, ulong uid, Vector3 position, float yaw)
	{
		if (PortDllVm.HasHookMethod("CreateDroneUnit")) PortDllVm.PrefixByMethod("CreateDroneUnit", this, new object[] { id, uid, position, yaw });
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(id);
		if (uid == 0L || unitsDict.ContainsKey(uid) || orDefault == null || orDefault.SubType != 619 || string.IsNullOrEmpty(orDefault.ModelPath))
		{
			return null;
		}
		AssetRequest assetRequest = AssetsMgr.Load<GameObject>(orDefault.ModelPath);
		if (assetRequest == null)
		{
			return null;
		}
		GameObject gameObject2;
		try
		{
			if (!(assetRequest.asset is GameObject gameObject) || !gameObject.TryGetComponent<ObjectModel>(out var _) || !gameObject.TryGetComponent<DroneConfig>(out var component2) || !component2.IsValid || Tables.TbItem.GetOrDefault(component2.itemID) == null)
			{
				return null;
			}
			gameObject2 = UnityEngine.Object.Instantiate(gameObject, position, Quaternion.Euler(0f, yaw, 0f));
			assetRequest.Require(gameObject2);
		}
		finally
		{
			assetRequest.Release();
		}
		if (!CreateUnit(id, uid, NetRuntime.IsServer, out var unit))
		{
			UnityEngine.Object.Destroy(gameObject2);
			return null;
		}
		Vector3 vector5 = new Vector3(0f, yaw, 0f);
		RoleData roleData = ObjectManager.comPools.Get<RoleData>();
		roleData.UnitTable = orDefault;
		roleData.NetData = CreateUnitNetData(id, position, vector5, null, uid, syncMsg: false, fromPool: false);
		roleData.NetData.IsInteraction = false;
		unit.AddData(roleData);
		TransformData transformData = ObjectManager.comPools.Get<TransformData>();
		transformData.Position = position;
		transformData.Rotation = vector5;
		unit.AddData(transformData);
		unit.AddComponent(ObjectManager.comPools.Get<LocomotionComponent>());
		GenerateComponentByType(unit);
		unit.ignoreJoinRoomInit = true;
		unit.SetAwake();
		unit.BindObject(gameObject2.GetComponent<ObjectModel>());
		UpdateManager.AddUpdater(unit);
		UpdateManager.AddFixedUpdater(unit);
		return unit.GetComponent<DroneComponent>();
	}

	private Vector3 GetMarkedUnitSpawnPosition(AutoSyncObject markObj)
	{
		if (PortDllVm.HasHookMethod("GetMarkedUnitSpawnPosition")) PortDllVm.PrefixByMethod("GetMarkedUnitSpawnPosition", this, new object[] { markObj });
		if (markObj == null)
		{
			return Vector3.zero;
		}
		return markObj.transform.position;
	}

	public UniTask CreateUnitByMark(List<AutoSyncObject> unitMark)
	{
		if (PortDllVm.HasHookMethod("CreateUnitByMark")) PortDllVm.PrefixByMethod("CreateUnitByMark", this, new object[] { unitMark });
		return CreateUnitByMark(unitMark, CancellationToken.None);
	}

	internal async UniTask CreateUnitByMark(List<AutoSyncObject> unitMark, CancellationToken cancellationToken)
	{
		syncUnitOver = false;
		MarkedUnitSpawns.Clear();
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		IReadOnlyDictionary<int, float> currentMultipliers = StudentItemWeights.GetCurrentMultipliers();
		foreach (AutoSyncObject item in unitMark)
		{
			bool flag = item.randomID != 0;
			int num = item.markUnitID;
			if (flag)
			{
				int randomID = item.randomID;
				IReadOnlyDictionary<int, float> weightMultipliers = currentMultipliers;
				List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(randomID, 1, null, null, 1f, weightMultipliers);
				if (randomWithCfg.IsNullOrEmpty())
				{
					continue;
				}
				num = randomWithCfg[0];
			}
			Vector3 markedUnitSpawnPosition = GetMarkedUnitSpawnPosition(item);
			UnitDataNet data = CreateUnitNetData(num, markedUnitSpawnPosition, item.transform.eulerAngles, null, 0uL, syncMsg: false);
			MarkedUnitSpawns.Add(new MarkedUnitSpawn
			{
				MarkUID = item.syncUID,
				UnitUID = data.UID,
				RandomUnitID = (flag ? new int?(num) : ((int?)null)),
				UseToiletFoodLogic = data.UseToiletFoodLogic
			});
			if (flag)
			{
				CreateCommonUnit(data, isLocal: true);
			}
			else
			{
				CreateCommonUnitAndBindObject(data, isLocal: true, item);
			}
		}
		ClassroomConfig active = ClassroomConfig.Active;
		if (active != null)
		{
			ClassroomItem classroomByFloor = active.GetClassroomByFloor(12);
			await MonoSingletonT<ClassroomManager>.Instance.CacheCleaningExteriorGroundAsync(classroomByFloor, cancellationToken);
		}
		cancellationToken.ThrowIfCancellationRequested();
		syncUnitOver = true;
	}

	internal void Client_SyncUnitByMark(AutoSyncObject syncObj, MarkedUnitSpawn entry)
	{
		if (PortDllVm.HasHookMethod("Client_SyncUnitByMark")) PortDllVm.PrefixByMethod("Client_SyncUnitByMark", this, new object[] { syncObj, entry });
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			bool flag = syncObj.randomID != 0;
			if (entry.UnitUID == 0L || flag != entry.RandomUnitID.HasValue)
			{
				throw new InvalidOperationException($"场景标记 {entry.MarkUID} 的单位编号或随机生成参数无效。");
			}
			UnitDataNet unitDataNet = CreateUnitNetData(entry.RandomUnitID ?? syncObj.markUnitID, GetMarkedUnitSpawnPosition(syncObj), syncObj.transform.eulerAngles, null, entry.UnitUID, syncMsg: false);
			unitDataNet.UseToiletFoodLogic = entry.UseToiletFoodLogic;
			if (!flag)
			{
				CreateCommonUnitAndBindObject(unitDataNet, isLocal: false, syncObj);
			}
			else
			{
				CreateUnitAuto(unitDataNet);
			}
		}
	
		if (PortDllVm.HasHookMethod("Client_SyncUnitByMark")) PortDllVm.PostfixByMethod("Client_SyncUnitByMark", this, new object[] { syncObj, entry }, null);}

	public void AutoAssignmentUID(List<AutoSyncObject> autoSyncObjectList)
	{
		if (PortDllVm.HasHookMethod("AutoAssignmentUID")) PortDllVm.PrefixByMethod("AutoAssignmentUID", this, new object[] { autoSyncObjectList });
		foreach (AutoSyncObject autoSyncObject in autoSyncObjectList)
		{
			AutoSyncUnit(new UnitDataNet
			{
				ID = 0,
				UID = GetAutoSyncUID(autoSyncObject.syncUID),
				IsInteraction = true,
				Position = autoSyncObject.transform.position,
				BornPosition = autoSyncObject.transform.position,
				Rotation = autoSyncObject.transform.eulerAngles
			}, autoSyncObject);
		}
	
		if (PortDllVm.HasHookMethod("AutoAssignmentUID")) PortDllVm.PostfixByMethod("AutoAssignmentUID", this, new object[] { autoSyncObjectList }, null);}

	private Unit AutoSyncUnit(UnitDataNet data, AutoSyncObject syncObj)
	{
		if (PortDllVm.HasHookMethod("AutoSyncUnit")) PortDllVm.PrefixByMethod("AutoSyncUnit", this, new object[] { data, syncObj });
		if (!CreateUnit(data.ID, data.UID, MonoSingletonT<NetManager>.Instance.IsHost(), out var unit, ignoreLog: true))
		{
			unit.BindObject(syncObj);
			return unit;
		}
		RoleData roleData = ObjectManager.comPools.Get<RoleData>();
		roleData.NetData = data;
		unit.AddData(roleData);
		TransformData transformData = ObjectManager.comPools.Get<TransformData>();
		transformData.Position = data.Position;
		transformData.Rotation = data.Rotation;
		unit.AddData(transformData);
		unit.AddComponent(ObjectManager.comPools.Get<RoleDataComponent>());
		ModelComponent comp = ObjectManager.comPools.Get<ModelComponent>();
		unit.AddComponent(comp);
		unit.AddComponent(ObjectManager.comPools.Get<SyncTransformComponet>());
		unit.AddComponent(ObjectManager.comPools.Get<LocomotionComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<ForceComponent>());
		unit.AddComponent(ObjectManager.comPools.Get<EffectComponent>());
		unit.SetAwake();
		UpdateManager.AddUpdater(unit);
		UpdateManager.AddFixedUpdater(unit);
		UpdateManager.AddLateUpdater(unit);
		unit.BindObject(syncObj);
		unit.SetPosition(data.Position);
		unit.SetRotation(data.Rotation);
		unit.ignoreJoinRoomInit = true;
		return unit;
	}

	public void GenerateComponentByType(Unit unit)
	{
		if (PortDllVm.HasHookMethod("GenerateComponentByType")) PortDllVm.PrefixByMethod("GenerateComponentByType", this, new object[] { unit });
		switch (unit.UnitSubType)
		{
		case EUnitSubType.CampusShelf:
			unit.AddComponent(ObjectManager.comPools.Get<CampusShelfComponent>());
			break;
		case EUnitSubType.CampusCrosswalk:
			unit.AddComponent(ObjectManager.comPools.Get<CampusCrosswalkComponent>());
			break;
		case EUnitSubType.CampusSignal:
			unit.AddComponent(ObjectManager.comPools.Get<CampusSignalComponent>());
			break;
		case EUnitSubType.CampusCar:
			unit.AddComponent(ObjectManager.comPools.Get<CampusCarComponent>());
			break;
		case EUnitSubType.CampusScanner:
			unit.AddComponent(ObjectManager.comPools.Get<CampusScannerComponent>());
			break;
		case EUnitSubType.CampusDelivery:
			unit.AddComponent(ObjectManager.comPools.Get<CampusDeliveryComponent>());
			break;
		case EUnitSubType.Backpack:
			unit.AddComponent(ObjectManager.comPools.Get<BackpackComponent>());
			break;
		case EUnitSubType.DroneAirframe:
			unit.AddComponent(ObjectManager.comPools.Get<DroneComponent>());
			break;
		case EUnitSubType.PlaygroundBroadcast:
			unit.AddComponent(ObjectManager.comPools.Get<PlaygroundBroadcastComponent>());
			break;
		case EUnitSubType.RadioExercisePlatform:
			unit.AddComponent(ObjectManager.comPools.Get<RadioExercisePlatformComponent>());
			break;
		case EUnitSubType.Playground:
			unit.AddComponent(ObjectManager.comPools.Get<PlaygroundComponent>());
			break;
		case EUnitSubType.SportsEquipment:
			unit.AddComponent(ObjectManager.comPools.Get<SportsEquipmentComponent>());
			break;
		case EUnitSubType.DoodleBoard:
			unit.AddComponent(ObjectManager.comPools.Get<DoodleBoardComponent>());
			break;
		case EUnitSubType.IceBox:
			unit.AddComponent(ObjectManager.comPools.Get<IceBoxComponent>());
			break;
		case EUnitSubType.ItemDispenser:
		case EUnitSubType.TrashCan:
			unit.AddComponent(ObjectManager.comPools.Get<ItemDispenserComponent>());
			break;
		case EUnitSubType.Toilet:
			unit.AddComponent(ObjectManager.comPools.Get<ToiletComponent>());
			break;
		case EUnitSubType.ToiletDoor:
			unit.AddComponent(ObjectManager.comPools.Get<ToiletDoorComponent>());
			break;
		case EUnitSubType.Plunger:
			unit.AddComponent(ObjectManager.comPools.Get<PlungerComponent>());
			if (unit.UnitType != EUnitType.StudentTrickItem && unit.UnitType != EUnitType.StudentStudyItem)
			{
				unit.AddData(ObjectManager.comPools.Get<ItemData>());
				unit.AddComponent(ObjectManager.comPools.Get<StudentItemComponent>());
			}
			break;
		case EUnitSubType.ToiletFood:
			unit.AddComponent(ObjectManager.comPools.Get<ToiletFoodComponent>());
			break;
		case EUnitSubType.Student_NPC:
			unit.AddComponent(ObjectManager.comPools.Get<StudentSportsComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<PlayerRunwayComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentBedComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentNPCComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentRadioExercisePoseComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<FsmComponent>());
			if (unit.isLocal)
			{
				unit.AddComponent(ObjectManager.comPools.Get<StudentItemUseComponent>());
			}
			unit.AddComponent(ObjectManager.comPools.Get<BeCatchedComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentInterectComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentStunComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<EyeFollowComponent>());
			break;
		case EUnitSubType.Bed:
			unit.AddComponent(ObjectManager.comPools.Get<BedComponent>());
			break;
		case EUnitSubType.Chair:
			unit.AddComponent(ObjectManager.comPools.Get<ChairComponent>());
			break;
		case EUnitSubType.BlackBoard:
			unit.AddComponent(ObjectManager.comPools.Get<BlackBoardComponent>());
			break;
		case EUnitSubType.TeachingPlanComponent:
			unit.AddComponent(ObjectManager.comPools.Get<TeachingPlanComponent>());
			break;
		case EUnitSubType.Drawer:
			unit.AddComponent(ObjectManager.comPools.Get<DrawerComponent>());
			break;
		case EUnitSubType.ToiletDrawer:
			unit.AddComponent(ObjectManager.comPools.Get<ToiletDrawerComponent>());
			break;
		case EUnitSubType.Food:
			if (unit.ID != 6101)
			{
				if (unit.ID == 6020)
				{
					unit.AddComponent(ObjectManager.comPools.Get<BananaComponent>());
				}
				else if (unit.ID == 6044)
				{
					unit.AddComponent(ObjectManager.comPools.Get<ThrowablePeelFoodComponent>());
				}
				else if (unit.GetData<RoleData>().NetData.UseToiletFoodLogic)
				{
					unit.AddComponent(ObjectManager.comPools.Get<ToiletFoodComponent>());
				}
				else
				{
					unit.AddComponent(ObjectManager.comPools.Get<FoodComponent>());
				}
				if (unit.ID == 6013)
				{
					unit.AddComponent(ObjectManager.comPools.Get<SpeedPotionComponent>());
				}
				break;
			}
			goto case EUnitSubType.InvisibilityPotion;
		case EUnitSubType.InvisibilityPotion:
			unit.AddComponent(ObjectManager.comPools.Get<FoodComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<InvisibilityPotionComponent>());
			break;
		case EUnitSubType.ShrinkPotion:
			unit.AddComponent(ObjectManager.comPools.Get<FoodComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<ShrinkPotionComponent>());
			break;
		case EUnitSubType.FakeClassBell:
			unit.AddComponent(ObjectManager.comPools.Get<FakeClassBellComponent>());
			break;
		case EUnitSubType.Drone:
			unit.AddComponent(ObjectManager.comPools.Get<DroneItemComponent>());
			break;
		case EUnitSubType.BroomStorage:
			unit.AddComponent(ObjectManager.comPools.Get<BroomStorageComponent>());
			break;
		case EUnitSubType.Broom:
			unit.AddComponent(ObjectManager.comPools.Get<BroomComponent>());
			break;
		case EUnitSubType.CampusSpeaker:
			unit.AddComponent(ObjectManager.comPools.Get<CampusSpeakerComponent>());
			break;
		case EUnitSubType.Pliers:
			unit.AddComponent(ObjectManager.comPools.Get<PliersComponent>());
			break;
		case EUnitSubType.Book:
			unit.AddComponent(ObjectManager.comPools.Get<BookComponent>());
			break;
		case EUnitSubType.Pen:
			unit.AddComponent(ObjectManager.comPools.Get<PenComponent>());
			break;
		case EUnitSubType.Chalk:
			unit.AddComponent(ObjectManager.comPools.Get<ProjectileComponent>());
			break;
		case EUnitSubType.PunishPillar:
			unit.AddComponent(ObjectManager.comPools.Get<PunishPillarComponent>());
			break;
		case EUnitSubType.TeacherRoomDoor:
			unit.AddComponent(ObjectManager.comPools.Get<TeacherRoomDoorComponent>());
			break;
		case EUnitSubType.Cabinet_Student:
			unit.AddComponent(ObjectManager.comPools.Get<Cabinet_StudentComponent>());
			break;
		case EUnitSubType.Cabinet_Teacher:
			unit.AddComponent(ObjectManager.comPools.Get<Cabinet_TeacherComponent>());
			break;
		case EUnitSubType.Cabinet_Teacher2:
			unit.AddComponent(ObjectManager.comPools.Get<Cabinet_Teacher2Component>());
			break;
		case EUnitSubType.SurveillanceCamera:
			unit.AddComponent(ObjectManager.comPools.Get<SurveillanceCameraComponent>());
			break;
		case EUnitSubType.Elevator:
			unit.AddComponent(ObjectManager.comPools.Get<ElevatorComponent>());
			break;
		case EUnitSubType.Window:
			unit.AddComponent(ObjectManager.comPools.Get<WindowComponent>());
			break;
		case EUnitSubType.RadioBroadcast:
			unit.AddComponent(ObjectManager.comPools.Get<RadioBroadcastComponent>());
			break;
		case EUnitSubType.LightSwitch:
			unit.AddComponent(ObjectManager.comPools.Get<LightSwitchComponent>());
			break;
		case EUnitSubType.LightGroup:
			unit.AddComponent(ObjectManager.comPools.Get<LightGroupComponent>());
			break;
		case EUnitSubType.StartClassRing:
			unit.AddComponent(ObjectManager.comPools.Get<StartClassRingComponent>());
			break;
		case EUnitSubType.ClassroomDoor:
			unit.AddComponent(ObjectManager.comPools.Get<ClassroomDoorComponent>());
			break;
		case EUnitSubType.ClassroomBackDoor:
			unit.AddComponent(ObjectManager.comPools.Get<ClassroomBackDoorComponent>());
			break;
		case EUnitSubType.BubbleGum:
			unit.AddComponent(ObjectManager.comPools.Get<BubbleGumComponent>());
			break;
		case EUnitSubType.Balloon:
			unit.AddComponent(ObjectManager.comPools.Get<BalloonComponent>());
			break;
		case EUnitSubType.Phone:
			unit.AddComponent(ObjectManager.comPools.Get<PhoneComponent>());
			break;
		case EUnitSubType.Smoke:
			unit.AddComponent(ObjectManager.comPools.Get<SmokeComponent>());
			break;
		case EUnitSubType.Flashbang:
			unit.AddComponent(ObjectManager.comPools.Get<FlashbangComponent>());
			break;
		case EUnitSubType.Taser:
			unit.AddComponent(ObjectManager.comPools.Get<TaserComponent>());
			break;
		case EUnitSubType.Ink:
			unit.AddComponent(ObjectManager.comPools.Get<InkComponent>());
			break;
		case EUnitSubType.HotPotIngredient:
			unit.AddComponent(ObjectManager.comPools.Get<HotPotIngredientComponent>());
			break;
		case EUnitSubType.HotPotPlate:
			unit.AddComponent(ObjectManager.comPools.Get<HotPotPlateComponent>());
			break;
		case EUnitSubType.ExamPaper:
			unit.AddData(ObjectManager.comPools.Get<ExamPaperData>());
			unit.AddComponent(ObjectManager.comPools.Get<ExamPaperComponent>());
			break;
		case EUnitSubType.ExamAnswerBook:
		case EUnitSubType.ExamCheatSheet:
			unit.AddComponent(ObjectManager.comPools.Get<ExamAnswerItemComponent>());
			break;
		case EUnitSubType.StudentComputer:
			unit.AddData(ObjectManager.comPools.Get<ComputerStationData>());
			unit.AddData(ObjectManager.comPools.Get<SnakeGameData>());
			unit.AddComponent(ObjectManager.comPools.Get<SnakeComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<TetrisComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<BreakoutComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<GoldMinerComponent>());
			unit.AddComponent(ObjectManager.comPools.Get<ComputerStationComponent>());
			break;
		case EUnitSubType.Flashlight:
			unit.AddComponent(ObjectManager.comPools.Get<FlaslightComponent>());
			break;
		case EUnitSubType.TeacherComputer:
			unit.AddComponent(ObjectManager.comPools.Get<TeacherComputerComponent>());
			break;
		case EUnitSubType.ComputerChair:
			unit.AddComponent(ObjectManager.comPools.Get<ComputerChairComponent>());
			break;
		case EUnitSubType.ConveyorBelt:
			unit.AddComponent(ObjectManager.comPools.Get<ConveyorBeltComponent>());
			break;
		case EUnitSubType.HotPot:
			unit.AddComponent(ObjectManager.comPools.Get<HotPotComponent>());
			break;
		case EUnitSubType.CoinOperatedTelephone:
			unit.AddComponent(ObjectManager.comPools.Get<CoinOperatedTelephoneComponent>());
			break;
		}
		switch (unit.UnitType)
		{
		case EUnitType.StudentTrickItem:
		{
			EUnitSubType unitSubType = unit.UnitSubType;
			if (unitSubType == EUnitSubType.DroneAirframe || unitSubType == EUnitSubType.BroomStorage)
			{
				break;
			}
			goto case EUnitType.StudentStudyItem;
		}
		case EUnitType.StudentStudyItem:
			unit.AddData(ObjectManager.comPools.Get<ItemData>());
			unit.AddComponent(ObjectManager.comPools.Get<StudentItemComponent>());
			break;
		case EUnitType.ClassSet:
			unit.AddComponent(ObjectManager.comPools.Get<TableSettingComponent>());
			if (unit.ID == 7057)
			{
				unit.AddComponent(ObjectManager.comPools.Get<CampusGateLayoutComponent>());
				unit.AddComponent(ObjectManager.comPools.Get<CampusRetractableGateComponent>());
			}
			if (unit.ID == ConfigManager.RadioExerciseSetting?.layoutId)
			{
				unit.AddComponent(ObjectManager.comPools.Get<RadioExerciseComponent>());
			}
			break;
		}
		if (unit.GetComponent<StudentItemComponent>() != null)
		{
			unit.AddComponent(ObjectManager.comPools.Get<GroundItemMovementComponent>());
		}
	
		if (PortDllVm.HasHookMethod("GenerateComponentByType")) PortDllVm.PostfixByMethod("GenerateComponentByType", this, new object[] { unit }, null);}

	public void SendUnitTeleportPos(ulong uid, Vector3 position, Vector3 rotation)
	{
		if (PortDllVm.HasHookMethod("SendUnitTeleportPos")) PortDllVm.PrefixByMethod("SendUnitTeleportPos", this, new object[] { uid, position, rotation });
		UnitTeleportPositionMessageRequest_C2S unitTeleportPositionMessageRequest_C2S = new UnitTeleportPositionMessageRequest_C2S
		{
			unitUID = uid,
			position = position,
			rotation = rotation
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(localPlayerUID);
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageRequest(connectByPlayerUID, unitTeleportPositionMessageRequest_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(unitTeleportPositionMessageRequest_C2S);
		}
	
		if (PortDllVm.HasHookMethod("SendUnitTeleportPos")) PortDllVm.PostfixByMethod("SendUnitTeleportPos", this, new object[] { uid, position, rotation }, null);}
}
