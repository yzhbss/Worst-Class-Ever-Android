using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;
using WorstClassEver.Music;
using cfg;

public sealed class Unit : LogicObject
{
	internal struct DetectorPart
	{
		internal Transform node;

		internal Collider shape;

		internal void Bind(Transform target)
		{
			if ((object)node != target || ((object)shape != null && !(shape != null)))
			{
				node = target;
				shape = null;
				if (target != null)
				{
					target.TryGetComponent<Collider>(out shape);
				}
			}
		}
	}

	private static readonly GameplayProbe.Group UpdateSamples = new GameplayProbe.Group("Gameplay.Component.Update.");

	private static readonly GameplayProbe.Group FixedUpdateSamples = new GameplayProbe.Group("Gameplay.Component.FixedUpdate.");

	private static readonly GameplayProbe.Group LateUpdateSamples = new GameplayProbe.Group("Gameplay.Component.LateUpdate.");

	private List<IData> mDataList = new List<IData>();

	private List<IUnitComponent> mCompList = new List<IUnitComponent>();

	private Dictionary<Type, IUnitComponent> componentLookup;

	private readonly List<IUnitComponent> updateComponents = new List<IUnitComponent>();

	private readonly List<IUnitComponent> fixedUpdateComponents = new List<IUnitComponent>();

	private readonly List<IUnitComponent> lateUpdateComponents = new List<IUnitComponent>();

	private readonly HashSet<SkinnedMeshRenderer> shadowsOnlyRenderers = new HashSet<SkinnedMeshRenderer>();

	private int componentVersion;

	private CharacterLayerLayout characterLayerLayout;

	private List<Unit> mTriggeredUnits = new List<Unit>();

	private List<Unit> mColliderUnits = new List<Unit>();

	private LocomotionComponent mLocomotionComp;

	private AbilityComponent mAbilityComponent;

	public Transform Parent;

	private Action<Unit> bindObjectCallback;

	public bool ignoreJoinRoomInit;

	public MountingPointDataNet createMountData;

	private bool pendingDrawerMount;

	private bool pendingCharacterMount;

	private uint mountingRequestSequence;

	public Vector3 createPosition;

	public Vector3 createRotation;

	private bool hasCreatePose;

	internal bool resolveClassroomDrawerScaleOnBind;

	public bool exitSit;

	public Unit currentSitUnit;

	public Unit lastSitUnit;

	public bool returnView;

	internal DetectorPart DetectorBody;

	internal DetectorPart DetectorHead;

	private bool releasingFromPillar;

	private static readonly GameplayProbe BodyMeshSample = new GameplayProbe("Unit.Appearance.RefreshBodyMesh");

	public bool IsDead { get; private set; }

	public bool IsInBackrooms => LastArrivedFloor == 10000;

	public int? LastArrivedFloor
	{
		get
		{
			RoleData data = GetData<RoleData>();
			if (data == null || !data.NetData.HasArrivedFloor)
			{
				return null;
			}
			return data.NetData.LastArrivedFloor;
		}
	}

	public bool IsPicked { get; set; }

	internal bool IsOnCampusShelf { get; private set; }

	public Vector3 BornPosition => GetData<RoleData>()?.NetData.BornPosition ?? Vector3.zero;

	public cfg.Unit UnitTable => GetData<RoleData>()?.UnitTable;

	public EUnitType UnitType => (EUnitType)(UnitTable?.Type ?? 0);

	public EUnitSubType UnitSubType => (EUnitSubType)(UnitTable?.SubType ?? 0);

	public bool IsTeacher => UnitSubType == EUnitSubType.Teacher;

	public bool IsStudent
	{
		get
		{
			EUnitSubType unitSubType = UnitSubType;
			return unitSubType == EUnitSubType.Student || unitSubType == EUnitSubType.Student_NPC;
		}
	}

	public bool IsSitting => CurState() == 100;

	public bool IsOnBed => CurState() == 107;

	public bool IsHalfLying
	{
		get
		{
			if (IsOnBed)
			{
				StudentBedComponent component = GetComponent<StudentBedComponent>();
				if (component == null)
				{
					return false;
				}
				return component.Phase == BedPhase.HalfLying;
			}
			return false;
		}
	}

	public bool IsFullyLying
	{
		get
		{
			if (IsOnBed)
			{
				StudentBedComponent component = GetComponent<StudentBedComponent>();
				if (component == null)
				{
					return false;
				}
				return component.Phase == BedPhase.FullyLying;
			}
			return false;
		}
	}

	public bool BedBlocksItems
	{
		get
		{
			if (IsOnBed)
			{
				return !IsHalfLying;
			}
			return false;
		}
	}

	internal bool IsCarryingWithPliers
	{
		get
		{
			ulong? num = GetComponent<BeCatchedComponent>()?.ShieldTarget?.GetData<RoleData>()?.NetData.PliersItemUID;
			if (num.HasValue)
			{
				return num.GetValueOrDefault() != 0;
			}
			return false;
		}
	}

	public bool IsControllingRemoteDevice
	{
		get
		{
			ulong? num = GetComponent<PlayerDroneComponent>()?.State.token;
			if (num.HasValue)
			{
				return num.GetValueOrDefault() != 0;
			}
			return false;
		}
	}

	public bool BodyActionsBlocked
	{
		get
		{
			if (!IsControllingRemoteDevice && !IsBeControlled())
			{
				return IsOnCaptureMount;
			}
			return true;
		}
	}

	internal bool IsOnCaptureMount
	{
		get
		{
			MountingPointDataNet mountingPointDataNet = GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
			if (!mountingPointDataNet.HaveValue || mountingPointDataNet.MountingUID == 0L || mountingPointDataNet.MountingPoint != EUnitPartType.Part1 || !mountingPointDataNet.IsKinematic || !mountingPointDataNet.IsTrigger)
			{
				return false;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointDataNet.MountingUID);
			if (unitByUID != null)
			{
				if (!unitByUID.IsTeacher)
				{
					return unitByUID.UnitSubType == EUnitSubType.PunishPillar;
				}
				return true;
			}
			return false;
		}
	}

	public bool IsStun
	{
		get
		{
			StudentStunComponent component = GetComponent<StudentStunComponent>();
			if (component == null || !component.isStuned)
			{
				return GetComponent<TeacherStunComponent>()?.IsStunned ?? false;
			}
			return true;
		}
	}

	public bool IsCameraLimited
	{
		get
		{
			if (GetComponent<CameraComponent>() != null)
			{
				return GetComponent<CameraComponent>().IsCameraLimited();
			}
			return false;
		}
	}

	public Unit CurrentCatchUnit
	{
		get
		{
			if (GetComponent<CatchComponent>() != null)
			{
				return GetComponent<CatchComponent>().catchedUnit;
			}
			return null;
		}
	}

	internal bool SleepingOnOtherFloor { get; set; }

	internal bool TracksClassroomRound { get; private set; }

	internal bool NameLabelVisibilityDirty { get; set; }

	public bool releaseFromPillar
	{
		get
		{
			return releasingFromPillar;
		}
		set
		{
			if (releasingFromPillar != value)
			{
				releasingFromPillar = value;
				NameLabelVisibilityDirty = true;
			}
		}
	}

	public Vector3 Position
	{
		get
		{
			Transform transform = base.transform;
			if (!(transform == null))
			{
				return transform.position;
			}
			return Vector3.zero;
		}
	}

	public Vector3 Rotation
	{
		get
		{
			Transform transform = base.transform;
			if (!(transform == null))
			{
				return transform.eulerAngles;
			}
			return Vector3.zero;
		}
	}

	internal bool PendingStudyItemPhysics { get; set; }

	internal event Action<Unit> ModelOrMountChanged;

	internal void RecordElevatorArrival(int floor)
	{
		if (!base.isPlayer)
		{
			return;
		}
		RoleData data = GetData<RoleData>();
		if (data != null)
		{
			bool isInBackrooms = IsInBackrooms;
			data.NetData.HasArrivedFloor = true;
			data.NetData.LastArrivedFloor = floor;
			if (isInBackrooms != (floor == 10000) && MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				MonoSingletonT<UnitManager>.Instance.InvalidateStudentCount();
			}
		}
	}

	internal void CacheDetectorStudent()
	{
		DetectorBody.Bind(GetPartRoot(EUnitPartType.HitBox_Body) ?? base.transform);
		DetectorHead.Bind(GetPartRoot(EUnitPartType.HitBox_Head) ?? GetPartRoot(EUnitPartType.HeadPosition));
	}

	private void ResetModelUpdateState()
	{
		SleepingOnOtherFloor = false;
		DetectorBody = (DetectorHead = default);
	}

	public void Init(int id, ulong uid, bool isLocal)
	{
		ResetForReuse();
		PendingStudyItemPhysics = false;
		ModelOrMountChanged = null;
		TracksClassroomRound = false;
		SetID(id);
		SetUID(uid);
		SetIsLocal(isLocal);
		MonoSingletonT<UnitManager>.Instance.AddUnit(this);
	}

	protected override void OnActive()
	{
		base.OnActive();
		pendingDrawerMount = false;
		pendingCharacterMount = false;
		mountingRequestSequence = 0u;
		MonoSingletonT<UnitManager>.Instance.ChangeMountParent(this, 0uL, GetData<RoleData>()?.NetData.MountingPointNet.MountingUID ?? 0);
		ActiveComps(value: true);
		if (UnitSubType == EUnitSubType.PunishPillar)
		{
			MonoSingletonT<UnitManager>.Instance.NotifyPillarAvailability(base.UID);
		}
		IsPicked = false;
		OnBorn();
		mLocomotionComp = GetComponent<LocomotionComponent>();
		mAbilityComponent = GetComponent<AbilityComponent>();
	}

	protected override void OnPassive()
	{
		pendingCharacterMount = false;
		componentVersion++;
		CampusShelfComponent.ForgetSpawnedItem(base.UID);
		if (UnitSubType == EUnitSubType.Student_NPC && NetRuntime.IsServer)
		{
			BackpackComponent.FindWorn(this)?.owner.ClearMountingPos(resetScale: true);
		}
		bool num = base.isPlayer;
		bool flag = num && IsStudent;
		if (flag)
		{
			MonoSingletonT<ClassroomManager>.Instance.OnStudentUnitPassive(this);
		}
		base.OnPassive();
		IsDead = true;
		MonoSingletonT<UnitManager>.Instance.BackUnit(base.UID);
		IsPicked = false;
		ActiveComps(value: false);
		if (num)
		{
			MsgCenter.Broadcast(MsgID.OnPlayerUnitRemoved, base.UID, flag);
		}
		if (num && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			MsgCenter.Broadcast(MsgID.OnStudentGetCaught);
			MsgCenter.Broadcast(MsgID.OnTrickCountChanged);
		}
	}

	protected override void OnRecycle()
	{
		ClearComps();
		ClearDatas();
		ResetForReuse();
		base.OnRecycle();
	}

	private void ResetForReuse()
	{
		ResetModelUpdateState();
		componentVersion++;
		IsPicked = false;
		IsDead = false;
		Parent = null;
		IsOnCampusShelf = false;
		ignoreJoinRoomInit = false;
		createMountData = default;
		createPosition = Vector3.zero;
		createRotation = Vector3.zero;
		hasCreatePose = false;
		resolveClassroomDrawerScaleOnBind = false;
		pendingDrawerMount = false;
		pendingCharacterMount = false;
		mountingRequestSequence = 0u;
		exitSit = false;
		currentSitUnit = null;
		lastSitUnit = null;
		returnView = false;
		releaseFromPillar = false;
		bindObjectCallback = null;
		mLocomotionComp = null;
		mAbilityComponent = null;
		mTriggeredUnits.Clear();
		mColliderUnits.Clear();
	}

	private void OnBorn()
	{
	}

	internal void WhenModelBound(Action<Unit> callback)
	{
		if (base.model == null)
		{
			bindObjectCallback = (Action<Unit>)Delegate.Combine(bindObjectCallback, callback);
		}
		else
		{
			callback(this);
		}
	}

	public override void BindObject(ObjectModel obj)
	{
		if (resolveClassroomDrawerScaleOnBind)
		{
			resolveClassroomDrawerScaleOnBind = false;
			RoleData data = GetData<RoleData>();
			MountingPointDataNet drawerReturnMount = data.NetData.DrawerReturnMount;
			if (drawerReturnMount.UseDrawerGrid && drawerReturnMount.LocalScale.Equals(Vector3.zero))
			{
				bool num = data.NetData.MountingPointNet.Matches(drawerReturnMount);
				drawerReturnMount.LocalScale = obj.transform.localScale;
				data.NetData.DrawerReturnMount = drawerReturnMount;
				if (num)
				{
					data.NetData.MountingPointNet = drawerReturnMount;
				}
			}
		}
		ResetModelUpdateState();
		obj.TryGetComponent<CharacterLayerLayout>(out characterLayerLayout);
		base.BindObject(obj);
		for (int i = 0; i < mCompList.Count; i++)
		{
			mCompList[i].OnBindObj(obj);
		}
		RoleData data2 = GetData<RoleData>();
		if (data2 != null && data2.UnitTable != null && (data2.UnitTable.Type == 6 || data2.UnitTable.Type == 5))
		{
			SetMountingPoint(data2.NetData.MountingPointNet, sendMsg: false);
			createMountData = (data2.NetData.DrawerReturnMount.HaveValue ? data2.NetData.DrawerReturnMount : data2.NetData.MountingPointNet);
			MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentItemUseComponent>()?.ReconcileItemMount(this, data2.NetData.MountingPointNet);
		}
		if ((IsStudent || UnitSubType == EUnitSubType.Backpack) && data2 != null && data2.NetData.MountingPointNet.HaveValue)
		{
			SetMountingPoint(data2.NetData.MountingPointNet, sendMsg: false);
		}
		if (!hasCreatePose)
		{
			createPosition = obj.transform.position;
			createRotation = obj.transform.eulerAngles;
			hasCreatePose = true;
		}
		if (CampusGateLayoutComponent.ActiveLayout != null && IsStudent)
		{
			CacheDetectorStudent();
		}
		Action<Unit> action = bindObjectCallback;
		bindObjectCallback = null;
		ModelOrMountChanged?.Invoke(this);
		action?.Invoke(this);
	}

	public void ReturnToCreateMountPos(bool resetScale)
	{
		RoleData data = GetData<RoleData>();
		if (!base.isActived || IsDead || data == null)
		{
			return;
		}
		UnitDataNet netData = data.NetData;
		MountingPointDataNet mountingPointDataNet = (netData.DrawerReturnMount.HaveValue ? netData.DrawerReturnMount : createMountData);
		if (mountingPointDataNet.MountingPoint == EUnitPartType.CampusShopShelf)
		{
			ClearMountingPos(resetScale);
			return;
		}
		ulong sourceDrawerUID = mountingPointDataNet.SourceDrawerUID;
		if (sourceDrawerUID != 0L && (netData.MountingPointNet.SourceDrawerUID != sourceDrawerUID || MonoSingletonT<UnitManager>.Instance.GetUnitByUID(sourceDrawerUID) == null))
		{
			ClearMountingPos(resetScale);
			return;
		}
		if (mountingPointDataNet.HaveValue)
		{
			SetMountingPoint(mountingPointDataNet);
			return;
		}
		ClearMountingPos(resetScale);
		MonoSingletonT<UnitManager>.Instance.SendUnitTeleportPos(base.UID, createPosition, createRotation);
		SetPosition(createPosition);
		SetRotation(createRotation);
	}

	public override void DisBindObject(ObjectModel obj)
	{
		ResetModelUpdateState();
		IsOnCampusShelf = false;
		pendingCharacterMount = false;
		for (int i = 0; i < mCompList.Count; i++)
		{
			mCompList[i].OnDisBindObj(obj);
		}
		RestorePlayerShadows();
		base.DisBindObject(obj);
		ModelOrMountChanged?.Invoke(this);
		characterLayerLayout = null;
	}

	public void AddData(IData data)
	{
		if (mDataList != null && !mDataList.Contains(data))
		{
			mDataList.Add(data);
		}
	}

	public void RemoveData(IData data)
	{
		if (mDataList != null && mDataList.Contains(data))
		{
			mDataList.Remove(data);
		}
	}

	public T GetData<T>() where T : class, IData
	{
		for (int i = 0; i < mDataList.Count; i++)
		{
			if (mDataList[i] is T result)
			{
				return result;
			}
		}
		return null;
	}

	public void SetData<T>(T newData) where T : class, IData
	{
		for (int i = 0; i < mDataList.Count; i++)
		{
			if (mDataList[i] is T)
			{
				mDataList[i] = newData;
				break;
			}
		}
	}

	public void AddComponent(IUnitComponent comp)
	{
		if (mCompList != null && !mCompList.Contains(comp))
		{
			comp.Init(this);
			mCompList.Add(comp);
			if (comp is IClassroomMechanism)
			{
				TracksClassroomRound = true;
				MonoSingletonT<UnitManager>.Instance.ClassroomMechanismUIDs.TryAdd(base.UID);
			}
			if (comp is TrickVoiceSenseComponent)
			{
				TracksClassroomRound = true;
				MonoSingletonT<UnitManager>.Instance.TrickVoiceSenseUIDs.TryAdd(base.UID);
			}
			componentLookup?.Clear();
			UnitComponent unitComponent = comp as UnitComponent;
			if (unitComponent == null || unitComponent.ReceivesUpdate)
			{
				updateComponents.Add(comp);
			}
			if (unitComponent == null || unitComponent.ReceivesFixedUpdate)
			{
				fixedUpdateComponents.Add(comp);
			}
			if (unitComponent == null || unitComponent.ReceivesLateUpdate)
			{
				lateUpdateComponents.Add(comp);
			}
			componentVersion++;
		}
	}

	public void RemoveComponent(IUnitComponent comp)
	{
		if (mCompList != null && mCompList.Contains(comp))
		{
			mCompList.Remove(comp);
			componentLookup?.Clear();
			if (comp is IClassroomMechanism && GetComponent<IClassroomMechanism>() == null)
			{
				MonoSingletonT<UnitManager>.Instance.ClassroomMechanismUIDs.Remove(base.UID);
			}
			if (comp is TrickVoiceSenseComponent && GetComponent<TrickVoiceSenseComponent>() == null)
			{
				MonoSingletonT<UnitManager>.Instance.TrickVoiceSenseUIDs.Remove(base.UID);
			}
			if (comp is SyncTransformComponet syncTransformComponet)
			{
				syncTransformComponet.CancelScheduledItemUpdate();
			}
			updateComponents.Remove(comp);
			fixedUpdateComponents.Remove(comp);
			lateUpdateComponents.Remove(comp);
			componentVersion++;
		}
	}

	public T GetComponent<T>() where T : class, IUnitComponent
	{
		Dictionary<Type, IUnitComponent> dictionary = ((mCompList.Count >= 8) ? (componentLookup ?? (componentLookup = new Dictionary<Type, IUnitComponent>())) : null);
		if (dictionary != null && dictionary.TryGetValue(typeof(T), out var value))
		{
			return (T)value;
		}
		foreach (IUnitComponent mComp in mCompList)
		{
			if (mComp is T val)
			{
				if (dictionary != null)
				{
					dictionary[typeof(T)] = val;
				}
				return val;
			}
		}
		if (dictionary != null)
		{
			dictionary[typeof(T)] = null;
		}
		return null;
	}

	private void ActiveComps(bool value)
	{
		if (mCompList == null)
		{
			return;
		}
		int num = componentVersion;
		foreach (IUnitComponent mComp in mCompList)
		{
			mComp.Wake(value);
			if (num != componentVersion)
			{
				break;
			}
		}
	}

	private void ClearComps()
	{
		if (mCompList != null && mCompList.Count != 0)
		{
			componentVersion++;
			GetComponent<ModelComponent>()?.UnLoadModel();
			for (int num = mCompList.Count - 1; num >= 0; num--)
			{
				mCompList[num].Back();
			}
			mCompList.Clear();
			componentLookup?.Clear();
			updateComponents.Clear();
			fixedUpdateComponents.Clear();
			lateUpdateComponents.Clear();
		}
	}

	private void ClearDatas()
	{
		if (mDataList != null && mDataList.Count != 0)
		{
			for (int num = mDataList.Count - 1; num >= 0; num--)
			{
				mDataList[num].Back();
			}
			mDataList.Clear();
		}
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (!base.isActived)
		{
			return;
		}
		if (pendingDrawerMount && base.transform != null)
		{
			MountingPointDataNet mountingPointNet = GetData<RoleData>().NetData.MountingPointNet;
			if (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.transform != null)
			{
				SetMountingPoint(mountingPointNet, sendMsg: false);
			}
		}
		if (pendingCharacterMount && base.transform != null)
		{
			RoleData data = GetData<RoleData>();
			if (data == null || !data.NetData.MountingPointNet.HaveValue || data.NetData.MountingPointNet.MountingUID == 0L)
			{
				pendingCharacterMount = false;
			}
			else
			{
				MountingPointDataNet mountingPointNet2 = data.NetData.MountingPointNet;
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet2.MountingUID);
				if (unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID.transform != null && ((mountingPointNet2.MountingPoint == EUnitPartType.Mouth) ? unitByUID.GetMouthMountAnchor() : unitByUID.GetPartRoot(mountingPointNet2.MountingPoint)) != null)
				{
					SetMountingPoint(mountingPointNet2, sendMsg: false);
				}
			}
		}
		if (SleepingOnOtherFloor || updateComponents.Count == 0)
		{
			return;
		}
		bool traceComponents = UpdateManager.TraceComponents;
		int num = componentVersion;
		for (int i = 0; i < updateComponents.Count; i++)
		{
			IUnitComponent unitComponent = updateComponents[i];
			if (unitComponent is UnitComponent { ShouldRunUpdate: false })
			{
				continue;
			}
			if (traceComponents)
			{
				using (UpdateSamples.Begin(unitComponent.GetType(), this))
				{
					unitComponent.OnUpdate(iDt);
				}
			}
			else
			{
				unitComponent.OnUpdate(iDt);
			}
			if (!base.isActived || num != componentVersion)
			{
				break;
			}
		}
	}

	protected override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!base.isActived || SleepingOnOtherFloor || fixedUpdateComponents.Count == 0)
		{
			return;
		}
		bool traceComponents = UpdateManager.TraceComponents;
		int num = componentVersion;
		foreach (IUnitComponent fixedUpdateComponent in fixedUpdateComponents)
		{
			if (fixedUpdateComponent is UnitComponent { ShouldRunFixedUpdate: false })
			{
				continue;
			}
			if (traceComponents)
			{
				using (FixedUpdateSamples.Begin(fixedUpdateComponent.GetType(), this))
				{
					fixedUpdateComponent.OnFixedUpdate(iDt);
				}
			}
			else
			{
				fixedUpdateComponent.OnFixedUpdate(iDt);
			}
			if (!base.isActived || num != componentVersion)
			{
				break;
			}
		}
	}

	protected override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (!base.isActived || SleepingOnOtherFloor || lateUpdateComponents.Count == 0)
		{
			return;
		}
		bool traceComponents = UpdateManager.TraceComponents;
		int num = componentVersion;
		foreach (IUnitComponent lateUpdateComponent in lateUpdateComponents)
		{
			if (lateUpdateComponent is UnitComponent { ShouldRunLateUpdate: false })
			{
				continue;
			}
			if (traceComponents)
			{
				using (LateUpdateSamples.Begin(lateUpdateComponent.GetType(), this))
				{
					lateUpdateComponent.OnLateUpdate(iDt);
				}
			}
			else
			{
				lateUpdateComponent.OnLateUpdate(iDt);
			}
			if (!base.isActived || num != componentVersion)
			{
				break;
			}
		}
	}

	public void SetPosition(Vector3 position)
	{
		mLocomotionComp.SetPosition(position);
	}

	internal void ApplyPlayerRelocation(Vector3 position)
	{
		RoleData data = GetData<RoleData>();
		Vector3 rotation = ((base.transform != null) ? Rotation : (data?.NetData.Rotation ?? Vector3.zero));
		GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(position, rotation);
		SetPosition(position);
		if (data != null)
		{
			data.NetData.Position = position;
		}
		ForceComponent component = GetComponent<ForceComponent>();
		if (component?.rigidBody != null)
		{
			component.rigidBody.position = position;
			component.SetVelocity(Vector3.zero);
		}
		GetComponent<InputComponent>()?.ResetAfterTeleport();
	}

	public void SetRotation(Vector3 rot, bool force = false)
	{
		mLocomotionComp.SetRotation(rot);
	}

	public int CurState()
	{
		return GetComponent<FsmComponent>()?.CurState() ?? 0;
	}

	public bool ChangeState(int stateID, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		return GetComponent<FsmComponent>()?.ChangeState(stateID, param) ?? false;
	}

	public bool ChangeState(EUnitFsmStateType stateType, FSMChangeStateParam param = default(FSMChangeStateParam))
	{
		return ChangeState((int)stateType, param);
	}

	public Transform GetPartRoot(EUnitPartType partType)
	{
		if (base.model == null || base.model.Parts == null)
		{
			return null;
		}
		if (partType == EUnitPartType.CampusShopShelf)
		{
			return GetComponent<CampusShelfComponent>()?.StockRoot;
		}
		return base.model.Parts.GetValueOrDefault(partType);
	}

	public void SyncBack(bool isNextFrame = false)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAll(new UnitDestroyMessageResponse_S2C
			{
				unitUID = base.UID,
				nextFrameBack = isNextFrame
			});
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new UnitDestroyMessageRequest_C2S
			{
				unitUID = base.UID,
				nextFrameBack = isNextFrame
			});
		}
	}

	public bool IsStaleMountResponse(uint requestID)
	{
		if (requestID != 0 && mountingRequestSequence != 0)
		{
			return requestID != mountingRequestSequence;
		}
		return false;
	}

	internal uint NextMountRequestID()
	{
		if (++mountingRequestSequence == 0)
		{
			mountingRequestSequence++;
		}
		return mountingRequestSequence;
	}

	internal void MarkStudyItemPhysicsChanged()
	{
		EUnitSubType unitSubType = UnitSubType;
		if (unitSubType == EUnitSubType.Book || unitSubType == EUnitSubType.Pen)
		{
			PendingStudyItemPhysics = true;
		}
	}

	internal void SetMountData(RoleData role, MountingPointDataNet mount)
	{
		if (role.NetData.MountingPointNet.MountingPoint == EUnitPartType.CampusShopShelf && mount.MountingPoint != EUnitPartType.CampusShopShelf)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(role.NetData.MountingPointNet.MountingUID)?.GetComponent<CampusShelfComponent>()?.ReleaseShelfItem(base.UID, mount.MountingUID);
		}
		MountingPointDataNet mountingPointNet = role.NetData.MountingPointNet;
		IsOnCampusShelf = false;
		role.NetData.MountingPointNet = mount;
		SleepingOnOtherFloor = false;
		if (CampusGateLayoutComponent.ActiveLayout != null && mount.MountingUID != 0L && (mount.MountingPoint == EUnitPartType.BackpackWear || CampusCarriedItems.IsCarriedInHand(this, mount.MountingPoint)))
		{
			DetectorBody.Bind(base.transform);
		}
		bool flag = mountingPointNet.BackpackOrder != mount.BackpackOrder;
		if ((mountingPointNet.MountingUID != mount.MountingUID) | flag)
		{
			MonoSingletonT<UnitManager>.Instance.ChangeMountParent(this, mountingPointNet.MountingUID, mount.MountingUID, flag);
		}
		else if (mountingPointNet.MountingPoint != mount.MountingPoint || mountingPointNet.HaveValue != mount.HaveValue)
		{
			MonoSingletonT<UnitManager>.Instance.NotifyMountedItemChanged(mount.MountingUID);
		}
		ModelOrMountChanged?.Invoke(this);
		NameLabelVisibilityDirty = true;
		MarkStudyItemPhysicsChanged();
		if (role.NetData.ToiletFoodLeftovers)
		{
			GetComponent<ToiletFoodComponent>()?.RefreshGroundLeftovers((mount.MountingUID == 0L && mount.UseLocalPose) ? new Vector3?(mount.LocalPosition) : ((Vector3?)null));
		}
	}

	public void SetMountingPoint(MountingPointDataNet mountingPointDataNet, bool sendMsg = true)
	{
		if (!mountingPointDataNet.HaveValue)
		{
			return;
		}
		Dance.RestoreBeforeMount(base.transform);
		uint requestID = ((sendMsg && !NetRuntime.IsServer) ? NextMountRequestID() : 0u);
		SyncTransformComponet component = GetComponent<SyncTransformComponet>();
		if (mountingPointDataNet.MountingUID != 0L)
		{
			if (!sendMsg || NetRuntime.IsServer)
			{
				component?.EndLeftoversDrop();
			}
			GetComponent<ForceComponent>()?.RestoreThrowerCollisions();
		}
		Transform transform = ((base.transform != null) ? base.transform.parent : null);
		RoleData data = GetData<RoleData>();
		MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
		if (SeatInteractionUtility.IsLockedGroundLeftover(in data.NetData) && mountingPointDataNet.MountingUID == 0L && mountingPointDataNet.IsInteraction)
		{
			createMountData = mountingPointDataNet;
		}
		ulong sourceDrawerUID = mountingPointNet.SourceDrawerUID;
		if (MonoSingletonT<UnitManager>.Instance?.GetUnitByUID(mountingPointDataNet.MountingUID)?.GetComponent<DrawerComponent>() != null)
		{
			mountingPointDataNet.SourceDrawerUID = mountingPointDataNet.MountingUID;
			createMountData = mountingPointDataNet;
			data.NetData.DrawerReturnMount = mountingPointDataNet;
		}
		else if (mountingPointDataNet.MountingUID == 0L)
		{
			mountingPointDataNet.SourceDrawerUID = ((data.NetData.HotPotPlate.Flight.ThrowerUID != 0L) ? sourceDrawerUID : 0);
		}
		else if (NetRuntime.IsServer | sendMsg)
		{
			DrawerComponent drawerComponent = ((sourceDrawerUID == 0L || mountingPointNet.MountingUID != sourceDrawerUID) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(sourceDrawerUID)?.GetComponent<DrawerComponent>());
			mountingPointDataNet.SourceDrawerUID = ((drawerComponent != null && drawerComponent.IsCleaningClassroomDesk) ? 0 : sourceDrawerUID);
		}
		GetComponent<ExamAnswerItemComponent>()?.NotifyMountChanged(data.NetData.MountingPointNet, mountingPointDataNet);
		GetComponent<StudentItemComponent>()?.NotifyMountChanged(data.NetData.MountingPointNet, mountingPointDataNet);
		data.NetData.IsInteraction = mountingPointDataNet.IsInteraction;
		SetMountData(data, mountingPointDataNet);
		if (mountingPointDataNet.MountingPoint == EUnitPartType.BackpackContents)
		{
			GetComponent<BookComponent>()?.OnStoredInBackpack();
			StudentItemComponent component2 = GetComponent<StudentItemComponent>();
			if (component2 != null)
			{
				component2.holder = null;
			}
		}
		bool flag = mountingPointDataNet.MountingPoint == EUnitPartType.Mouth;
		int num;
		if (!(IsStudent | flag))
		{
			EUnitPartType mountingPoint = mountingPointDataNet.MountingPoint;
			if (mountingPoint != EUnitPartType.BackpackWear && mountingPoint != EUnitPartType.BackpackContents)
			{
				if (UnitSubType == EUnitSubType.Broom)
				{
					mountingPoint = mountingPointDataNet.MountingPoint;
					num = ((mountingPoint == EUnitPartType.StudentSnake || mountingPoint == EUnitPartType.Part1) ? 1 : 0);
				}
				else
				{
					num = 0;
				}
				goto IL_025a;
			}
		}
		num = 1;
		goto IL_025a;
		IL_025a:
		bool flag2 = (byte)num != 0;
		GetComponent<IItemMountHandler>()?.ReconcileMount(mountingPointDataNet);
		pendingDrawerMount = false;
		pendingCharacterMount = flag2 && mountingPointDataNet.MountingUID != 0L && base.transform == null;
		if (base.transform != null)
		{
			if (mountingPointDataNet.IsKinematic || UnitSubType != EUnitSubType.Student_NPC)
			{
				Rigidbody[] componentsInChildren = base.transform.GetComponentsInChildren<Rigidbody>(includeInactive: true);
				foreach (Rigidbody rigidbody in componentsInChildren)
				{
					if (rigidbody != null && rigidbody.GetComponentInParent<ObjectModel>(includeInactive: true) == base.model)
					{
						rigidbody.isKinematic = mountingPointDataNet.IsKinematic || (mountingPointDataNet.ServerSimulatedDrop && !base.isLocal) || (mountingPointDataNet.MountingUID == 0L && (component?.IsRemoteLeftoversDrop ?? false));
					}
				}
			}
			Collider[] componentsInChildren2 = base.transform.GetComponentsInChildren<Collider>(includeInactive: true);
			if (componentsInChildren2 != null)
			{
				Collider[] array = componentsInChildren2;
				foreach (Collider collider in array)
				{
					if (collider != null && collider.GetComponentInParent<ObjectModel>(includeInactive: true) == base.model && !collider.gameObject.CompareTag("IgnoreMountCol"))
					{
						collider.isTrigger = mountingPointDataNet.IsTrigger;
					}
				}
			}
			if (!string.IsNullOrEmpty(mountingPointDataNet.LayerName))
			{
				SetModelAndPlayerLayer(LayerMask.NameToLayer(mountingPointDataNet.LayerName));
			}
			Unit unit = ((MonoSingletonT<UnitManager>.Instance != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointDataNet.MountingUID) : null);
			if (unit != null)
			{
				Transform transform2;
				if (mountingPointDataNet.UseDrawerGrid)
				{
					transform2 = unit.GetComponent<DrawerComponent>()?.GetPlacementGrid(mountingPointDataNet.DrawerGridID)?.transform;
				}
				else if (mountingPointDataNet.UseLocalPose && mountingPointDataNet.MountingPoint == EUnitPartType.None)
				{
					DrawerPlacementGrid drawerPlacementGrid = ((unit.model != null) ? unit.model.GetComponentInChildren<DrawerPlacementGrid>(includeInactive: true) : null);
					transform2 = ((drawerPlacementGrid != null) ? drawerPlacementGrid.transform : unit.transform);
				}
				else
				{
					transform2 = unit.GetPartRoot(mountingPointDataNet.MountingPoint);
					if (flag)
					{
						transform2 = unit.GetMouthMountAnchor();
					}
					else
					{
						EUnitPartType mountingPoint = mountingPointDataNet.OtherPlayerMountingPoint;
						if (mountingPoint != EUnitPartType.None && mountingPoint != EUnitPartType.RenderRoot)
						{
							transform2 = unit.GetPartRoot(unit.isLocal ? mountingPointDataNet.MountingPoint : mountingPointDataNet.OtherPlayerMountingPoint);
						}
					}
				}
				if (transform2 == null && (mountingPointDataNet.UseDrawerGrid || data.NetData.DrawerReturnMount.HaveValue || mountingPointDataNet.MountingPoint == EUnitPartType.CampusShopShelf))
				{
					pendingDrawerMount = true;
				}
				if (flag2 && transform2 == null)
				{
					pendingCharacterMount = true;
				}
				if (transform2 == null && (pendingDrawerMount || pendingCharacterMount))
				{
					Parent = null;
					base.transform.SetParent(null, worldPositionStays: true);
				}
				else
				{
					SetParent(transform2, mountingPointDataNet);
				}
				if (!pendingCharacterMount && !mountingPointDataNet.UseLocalPose && (unit.isPlayer || unit.UnitSubType == EUnitSubType.Student_NPC))
				{
					if (mountingPointDataNet.resetLocalScale)
					{
						base.transform.localScale = Vector3.one;
					}
					if (!flag || !TryPlaceMouthItem(transform2, unit.isLocalPlayer, mountingPointDataNet.resetLocalScale))
					{
						Transform partRoot = GetPartRoot(EUnitPartType.ItemHandPos);
						if (partRoot != null)
						{
							SetPosition(partRoot.position);
							SetRotation(partRoot.eulerAngles);
						}
					}
				}
			}
			else if (mountingPointDataNet.MountingUID == 0L && mountingPointDataNet.UseLocalPose)
			{
				SetParent(null, mountingPointDataNet);
			}
			else
			{
				pendingCharacterMount = flag2 && mountingPointDataNet.MountingUID != 0;
				pendingDrawerMount = mountingPointDataNet.MountingUID != 0L && (mountingPointDataNet.UseDrawerGrid || data.NetData.DrawerReturnMount.HaveValue || mountingPointDataNet.MountingPoint == EUnitPartType.CampusShopShelf);
				Parent = null;
				base.transform.SetParent(null, worldPositionStays: true);
			}
			if (mountingPointDataNet.resetLocalScale && !mountingPointDataNet.UseLocalPose)
			{
				base.transform.localScale = Vector3.one;
			}
			base.model.GroundItemMovement?.RefreshCollisionLayers();
			if (base.isPlayer)
			{
				GetComponent<PlayerShrinkComponent>()?.ReapplyMountedSize();
			}
		}
		component?.SetStopSyncState(!mountingPointDataNet.isSync, !mountingPointNet.Matches(mountingPointDataNet));
		if (NetRuntime.IsServer && sourceDrawerUID != 0L && sourceDrawerUID != mountingPointDataNet.SourceDrawerUID)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(sourceDrawerUID)?.GetComponent<DrawerComponent>()?.OnItemDetached(base.UID, allowRefill: true, mountingPointNet.MountingUID);
		}
		if (transform != null && transform != base.transform.parent)
		{
			MsgCenter.Broadcast(MsgID.OnUnitParentChanged, base.UID, transform);
		}
		if (sendMsg)
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				UnitMountingPointChange_S2C message = new UnitMountingPointChange_S2C
				{
					LocalPlayerUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID,
					UnitUID = base.UID,
					MountingPointDataNet = mountingPointDataNet,
					DrawerReturnMount = data.NetData.DrawerReturnMount
				};
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else
			{
				UnitMountingPointChange_C2S message2 = new UnitMountingPointChange_C2S
				{
					RequestID = requestID,
					LocalPlayerUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID,
					UnitUID = base.UID,
					MountingPointDataNet = mountingPointDataNet,
					ExpectedParentUID = ((CampusGateLayoutComponent.ActiveLayout != null && CampusCarriedItems.IsCarryPoint(mountingPointNet.MountingPoint) && CampusCarriedItems.IsCarryPoint(mountingPointDataNet.MountingPoint)) ? mountingPointNet.MountingUID : 0)
				};
				MonoSingletonT<RoomManager>.Instance.SendToServer(message2);
			}
		}
	}

	public void ClearMountingPos(bool resetScale, bool sendMsg = true)
	{
		string layerName = (base.isPlayer ? "Player" : "Interaction");
		MountingPointDataNet mountingPointDataNet = new MountingPointDataNet
		{
			HaveValue = true
		};
		ThrowablePeelFoodComponent component = GetComponent<ThrowablePeelFoodComponent>();
		mountingPointDataNet.IsInteraction = component == null || component.State != PeelFoodState.ThrownPeel;
		mountingPointDataNet.IsKinematic = false;
		mountingPointDataNet.LayerName = layerName;
		mountingPointDataNet.MountingPoint = EUnitPartType.None;
		mountingPointDataNet.MountingUID = 0uL;
		mountingPointDataNet.resetLocalScale = resetScale;
		mountingPointDataNet.isSync = true;
		MountingPointDataNet mountingPointDataNet2 = mountingPointDataNet;
		SetMountingPoint(mountingPointDataNet2, sendMsg);
	}

	internal Transform GetMouthMountAnchor()
	{
		if (!base.isLocalPlayer)
		{
			return GetPartRoot(EUnitPartType.Mouth);
		}
		return MonoSingletonT<SceneManager>.Instance.CameraCtr?.mousePos;
	}

	private bool TryPlaceMouthItem(Transform anchor, bool localView, bool resetScale)
	{
		if (anchor == null)
		{
			return false;
		}
		Transform partRoot = GetPartRoot(localView ? EUnitPartType.LocalMouth : EUnitPartType.Mouth);
		Transform transform = ((partRoot != null) ? partRoot : GetPartRoot(EUnitPartType.ItemMouthPos));
		if (transform == null)
		{
			return false;
		}
		Vector3 vector5 = base.transform.InverseTransformPoint(transform.position);
		Quaternion quaternion = Quaternion.Inverse(base.transform.rotation) * transform.rotation;
		if (partRoot != null)
		{
			quaternion = Quaternion.Inverse(quaternion);
			Vector3 a = (resetScale ? Vector3.one : base.transform.localScale);
			vector5 = -(quaternion * Vector3.Scale(a, vector5));
		}
		SetPosition(anchor.TransformPoint(vector5));
		SetRotation((anchor.rotation * quaternion).eulerAngles);
		return true;
	}

	private void SetParent(Transform parent, MountingPointDataNet mountingPointData)
	{
		Parent = parent;
		base.transform.SetParent(Parent, worldPositionStays: false);
		Transform partRoot = GetPartRoot(EUnitPartType.HandPosition);
		if (mountingPointData.UseLocalPose)
		{
			base.transform.localPosition = mountingPointData.LocalPosition;
			base.transform.localEulerAngles = mountingPointData.LocalRotation;
			base.transform.localScale = mountingPointData.LocalScale;
		}
		else if (partRoot == null)
		{
			base.transform.localPosition = Vector3.zero;
			base.transform.localEulerAngles = Vector3.zero;
		}
		else
		{
			base.transform.localPosition = partRoot.localPosition;
			base.transform.localEulerAngles = partRoot.localRotation.eulerAngles;
		}
		TransformData data = GetData<TransformData>();
		data.Position = base.transform.position;
		data.Rotation = base.transform.eulerAngles;
		IsOnCampusShelf = mountingPointData.MountingPoint == EUnitPartType.CampusShopShelf && parent != null && mountingPointData.UseLocalPose && mountingPointData.IsKinematic && !mountingPointData.isSync;
	}

	public void SetAbility(EAbilityType abilityType, bool enable)
	{
		mAbilityComponent.SetAbility(abilityType, enable);
	}

	public bool HasAbility(EAbilityType abilityType)
	{
		return mAbilityComponent.HasAbility(abilityType);
	}

	public void RefreshBodyMesh()
	{
		using (BodyMeshSample.Auto(this))
		{
			int num = UnityEngine.Random.Range(1, 5);
			Transform partRoot = GetPartRoot(EUnitPartType.RenderRoot);
			try
			{
				int num2 = GetClassroomBodyMeshIndex(GetData<RoleData>().NetData.BodyMeshIndex);
				if (num2 == 0)
				{
					num2 = num;
				}
				if (partRoot != null)
				{
					for (int i = 1; i < 5; i++)
					{
						partRoot.Find($"Hair{i}")?.SafeSetActive(i == num2);
						partRoot.Find($"Body{i}")?.SafeSetActive(i == num2);
						partRoot.Find($"Cloth{i}")?.SafeSetActive(i == num2);
						partRoot.Find($"Hand{i}")?.SafeSetActive(i == num2);
					}
				}
				SetPlayerLayer();
			}
			catch
			{
			}
		}
	}

	private int GetClassroomBodyMeshIndex(int bodyMeshIndex)
	{
		if (IsStudent && MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			int currentFloor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
			if ((currentFloor == 6 || currentFloor == 8) && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.BeforeClass)
			{
				if (bodyMeshIndex == 0)
				{
					if (base.UID % 2 != 0L)
					{
						return 4;
					}
					return 2;
				}
				if (bodyMeshIndex > 2)
				{
					return 4;
				}
				return 2;
			}
		}
		return bodyMeshIndex;
	}

	public void ExitSitState()
	{
		if (!exitSit)
		{
			exitSit = true;
		}
		GetComponent<AnimationComponent>()?.ClearAllStudentSitAnim();
		ChangeState(EUnitFsmStateType.PlayerIdle);
	}

	public bool ReSetToChair(Unit chair)
	{
		if (currentSitUnit != null)
		{
			return true;
		}
		ChairComponent chairComponent = chair?.GetComponent<ChairComponent>();
		if (chairComponent == null || chairComponent.sitPosTrans == null || chairComponent.isSitted)
		{
			return false;
		}
		if (!ChangeState(EUnitFsmStateType.StudentSit, new FSMChangeStateParam
		{
			uintVal1 = chair.UID,
			boolVal1 = true,
			vec3Val1 = chairComponent.sitPosTrans.position
		}))
		{
			return false;
		}
		GetComponent<SyncTransformComponet>()?.ForceSendTransformSync();
		chairComponent.StudentSit(this);
		return true;
	}

	public string GetPlayerUnitName()
	{
		if (!base.isPlayer)
		{
			return "";
		}
		RoleData data = GetData<RoleData>();
		if (data == null || string.IsNullOrEmpty(data.NetData.Name))
		{
			return GetComponent<NameLabelComponent>()?.playerName ?? "";
		}
		return data.NetData.Name;
	}

	public bool IsBeControlled()
	{
		int num = CurState();
		if (num == 102 || num == 103)
		{
			return true;
		}
		if (GetComponent<StudentStunComponent>() != null && GetComponent<StudentStunComponent>().isStuned)
		{
			return true;
		}
		return false;
	}

	public void SetModelLayer(int layer)
	{
		SetModelLayer(base.transform, layer);
		if (UnitSubType == EUnitSubType.Backpack)
		{
			GetComponent<BackpackComponent>()?.RefreshVisualLayers();
		}
	}

	private void SetModelLayer(Transform root, int layer, bool shadowsOnly = false)
	{
		if (!(root == null) && (!root.TryGetComponent<ObjectModel>(out var component) || component.UID == base.UID))
		{
			root.gameObject.layer = layer;
			if (shadowsOnly && root.TryGetComponent<SkinnedMeshRenderer>(out var component2))
			{
				shadowsOnlyRenderers.Add(component2);
				component2.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
			}
			for (int i = 0; i < root.childCount; i++)
			{
				SetModelLayer(root.GetChild(i), layer, shadowsOnly);
			}
		}
	}

	internal void SetLocalBodyAttachment(SkinnedMeshRenderer skin, bool attached)
	{
		if (!(skin == null))
		{
			if (attached)
			{
				shadowsOnlyRenderers.Add(skin);
				skin.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
			}
			else if (shadowsOnlyRenderers.Remove(skin))
			{
				skin.shadowCastingMode = ShadowCastingMode.On;
			}
		}
	}

	private void RestorePlayerShadows()
	{
		foreach (SkinnedMeshRenderer shadowsOnlyRenderer in shadowsOnlyRenderers)
		{
			if (shadowsOnlyRenderer != null)
			{
				shadowsOnlyRenderer.shadowCastingMode = ShadowCastingMode.On;
			}
		}
		shadowsOnlyRenderers.Clear();
	}

	internal void RevealLocalBodyForRender(List<SkinnedMeshRenderer> revealed)
	{
		foreach (SkinnedMeshRenderer shadowsOnlyRenderer in shadowsOnlyRenderers)
		{
			if (!(shadowsOnlyRenderer == null) && shadowsOnlyRenderer.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
			{
				shadowsOnlyRenderer.shadowCastingMode = ShadowCastingMode.On;
				revealed.Add(shadowsOnlyRenderer);
			}
		}
	}

	public void SetPlayerLayer()
	{
		ApplyCharacterLayers(null);
	}

	public void SetModelAndPlayerLayer(int layer)
	{
		ApplyCharacterLayers(layer);
	}

	private void ApplyCharacterLayers(int? modelLayer)
	{
		if (!base.isPlayer && UnitSubType != EUnitSubType.Student_NPC)
		{
			if (modelLayer.HasValue)
			{
				SetModelLayer(modelLayer.Value);
			}
			return;
		}
		bool flag = base.isLocalPlayer;
		int num = LayerMask.NameToLayer(flag ? "PlayerSelf" : "Player");
		int num2 = LayerMask.NameToLayer(flag ? "HitBox_Self" : "HitBox");
		int classroomBodyMeshIndex = GetClassroomBodyMeshIndex(GetData<RoleData>().NetData.BodyMeshIndex);
		if (!flag)
		{
			RestorePlayerShadows();
		}
		if (modelLayer.HasValue && characterLayerLayout != null && characterLayerLayout.TryApply(modelLayer.Value, num, num2, classroomBodyMeshIndex, flag, this, shadowsOnlyRenderers))
		{
			return;
		}
		if (modelLayer.HasValue)
		{
			SetModelLayer(modelLayer.Value);
		}
		Transform partRoot = GetPartRoot(EUnitPartType.RenderRoot);
		if (partRoot != null)
		{
			if (modelLayer.HasValue || characterLayerLayout == null || !characterLayerLayout.TryGetAppearance(partRoot, classroomBodyMeshIndex, out var hair, out var body, out var cloth))
			{
				hair = partRoot.Find($"Hair{classroomBodyMeshIndex}");
				body = partRoot.Find($"Body{classroomBodyMeshIndex}");
				cloth = partRoot.Find($"Cloth{classroomBodyMeshIndex}");
			}
			SetModelLayer(hair, num, flag);
			SetModelLayer(body, num, flag);
			SetModelLayer(cloth, num, flag);
		}
		SetModelLayer(GetPartRoot(EUnitPartType.BodyMesh), num, flag);
		if (partRoot != null)
		{
			List<Collider> value;
			using (CollectionPool<List<Collider>, Collider>.Get(out value))
			{
				partRoot.GetComponentsInChildren(includeInactive: false, value);
				foreach (Collider item in value)
				{
					if (item.GetComponentInParent<ObjectModel>() == base.model)
					{
						item.gameObject.layer = num;
					}
				}
			}
		}
		base.gameObject.layer = num;
		if (num2 >= 0)
		{
			GameUtility.SetLayerRecursively(GetPartRoot(EUnitPartType.HitBox_Body)?.gameObject, num2);
			GameUtility.SetLayerRecursively(GetPartRoot(EUnitPartType.HitBox_Head)?.gameObject, num2);
		}
	}

	public void ResetCompData()
	{
		foreach (IUnitComponent mComp in mCompList)
		{
			mComp.OnResetData();
		}
	}

	public void OnTriggerEnter(Unit otherUnit, Collider other)
	{
		if (otherUnit == null || otherUnit.UID == base.UID || mTriggeredUnits.Contains(otherUnit))
		{
			return;
		}
		mTriggeredUnits.Add(otherUnit);
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerEnter(otherUnit, other);
			}
		}
	}

	public void OnTriggerExit(Unit otherUnit, Collider other)
	{
		if (otherUnit == null || !mTriggeredUnits.Contains(otherUnit))
		{
			return;
		}
		mTriggeredUnits.Remove(otherUnit);
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerExit(otherUnit, other);
			}
		}
	}

	public void OnTriggerStay(Unit otherUnit, Collider other)
	{
		if (otherUnit == null || !mTriggeredUnits.Contains(otherUnit))
		{
			return;
		}
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerStay(otherUnit, other);
			}
		}
	}

	public void OnTriggerEnter(Collider other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerEnter(other);
			}
		}
	}

	public void OnTriggerExit(Collider other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerExit(other);
			}
		}
	}

	public void OnTriggerStay(Collider other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ITriggerComponent triggerComponent)
			{
				triggerComponent.OnTriggerStay(other);
			}
		}
	}

	public void ClearTrigger()
	{
		mTriggeredUnits.Clear();
	}

	public void OnCollisionEnter(Unit otherUnit, Collision other)
	{
		if (otherUnit == null || mColliderUnits.Contains(otherUnit))
		{
			return;
		}
		mColliderUnits.Add(otherUnit);
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionEnter(otherUnit, other);
			}
		}
	}

	public void OnCollisionExit(Unit otherUnit, Collision other)
	{
		if (otherUnit == null || !mColliderUnits.Contains(otherUnit))
		{
			return;
		}
		mColliderUnits.Remove(otherUnit);
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionExit(otherUnit, other);
			}
		}
	}

	public void OnCollisionStay(Unit otherUnit, Collision other)
	{
		if (otherUnit == null || !mColliderUnits.Contains(otherUnit))
		{
			return;
		}
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionStay(otherUnit, other);
			}
		}
	}

	public void OnCollisionEnter(Collision other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionEnter(other);
			}
		}
	}

	public void OnCollisionExit(Collision other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionExit(other);
			}
		}
	}

	public void OnCollisionStay(Collision other)
	{
		for (int i = 0; i < mCompList.Count; i++)
		{
			if (mCompList[i] is ICollisionComponent collisionComponent)
			{
				collisionComponent.OnCollisionStay(other);
			}
		}
	}
}
