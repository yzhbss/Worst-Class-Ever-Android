using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using Unity.Profiling;
using UnityEngine;
using cfg;
using libx;

public class DrawerComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private readonly struct InitialSpawnWork : IDisposable
	{
		private static int frame = -1;

		private static double usedMs;

		private readonly bool enabled;

		private readonly double started;

		internal static bool ShouldWait(bool drawerOpen)
		{
			if (frame == Time.frameCount)
			{
				return usedMs >= (drawerOpen ? 4.0 : 2.0);
			}
			return false;
		}

		internal InitialSpawnWork(bool enabled)
		{
			this.enabled = enabled;
			started = (enabled ? Time.realtimeSinceStartupAsDouble : 0.0);
		}

		public void Dispose()
		{
			if (enabled)
			{
				if (frame != Time.frameCount)
				{
					frame = Time.frameCount;
					usedMs = 0.0;
				}
				usedMs += (Time.realtimeSinceStartupAsDouble - started) * 1000.0;
			}
		}
	}

	private sealed class PendingAddItem
	{
		public bool received;

		public ulong itemUID;
	}

	private struct GridSpace
	{
		public int gridID;

		public RectInt cells;
	}

	private struct GridItem
	{
		public int id;

		public Vector3 scale;

		public DrawerFootprintCatalog.GridShape normal;

		public DrawerFootprintCatalog.GridShape rotated;
	}

	private static readonly Dictionary<string, DrawerFootprintCatalog.ItemFootprint> prefabFootprints = new Dictionary<string, DrawerFootprintCatalog.ItemFootprint>();

	private static readonly ProfilerMarker initialPackMarker = new ProfilerMarker("Drawer.InitialPack");

	private static bool loadedFootprints;

	private Vector3 _tempV31;

	public bool openState;

	public Vector3 closePos;

	public Vector3 openPos;

	public Vector3 openPos_other;

	private Vector3 _targetPos;

	private CleaningDrawerArea? cleaningInteractionArea;

	public TableConfig config;

	private IDrawerOwner drawerOwner;

	private BedConfig bedConfig;

	private bool cleaningDrawerHasFood;

	private bool itemsInitialized;

	private readonly List<DrawerPlacementGrid> placementGrids = new List<DrawerPlacementGrid>();

	private readonly Dictionary<int, DrawerPlacementGrid> gridsByID = new Dictionary<int, DrawerPlacementGrid>();

	private readonly HashSet<int> missingGridIDs = new HashSet<int>();

	private bool hasPlacementGrids;

	private bool gridsBound;

	private readonly List<ulong> itemUIDs = new List<ulong>();

	private readonly Dictionary<ulong, GridSpace> itemCells = new Dictionary<ulong, GridSpace>();

	private readonly Dictionary<ulong, int> itemSlots = new Dictionary<ulong, int>();

	private int generationVersion;

	private readonly LinkedList<ulong> pendingRefills = new LinkedList<ulong>();

	private ulong refillOpenerUID;

	private bool isRefilling;

	private bool fillAllOnOpen;

	private int drawerStateVersion;

	private bool initialItemsLoading;

	private bool refillAfterInitialization;

	private static uint nextAddItemRequestID;

	private readonly Dictionary<ulong, PendingAddItem> pendingAddItems = new Dictionary<ulong, PendingAddItem>();

	internal ulong LastStateRequest { get; private set; }

	internal override bool ShouldRunFixedUpdate => !_targetPos.Equals(Vector3.zero);

	internal CleaningDrawerArea CleaningInteractionArea
	{
		get
		{
			if (!cleaningInteractionArea.HasValue)
			{
				ObjectModel objectModel = base.owner?.model;
				cleaningInteractionArea = ((objectModel != null && objectModel.GetPart(EUnitPartType.Part1) != null && objectModel.GetPart(EUnitPartType.Part2) != null) ? CleaningDrawerArea.FromColliders(objectModel.transform, closePos, openPos) : default(CleaningDrawerArea));
			}
			return cleaningInteractionArea.Value;
		}
	}

	public ToiletConfig StallConfig { get; private set; }

	public bool IsBedDrawer => bedConfig != null;

	public Unit DrawerOccupant
	{
		get
		{
			if (!(StallConfig != null))
			{
				return drawerOwner?.DrawerOccupant;
			}
			return GetSeatUnit()?.GetComponent<ChairComponent>()?.sitter;
		}
	}

	private bool CanGenerateItems => CanCreateItems(manual: false);

	private bool IsHotPotDrawer
	{
		get
		{
			if (config != null)
			{
				return config.GetComponentInParent<HotPotConfig>() != null;
			}
			return false;
		}
	}

	private bool IsExamDrawer
	{
		get
		{
			if (config != null)
			{
				return config.IsExamDesk;
			}
			return false;
		}
	}

	private bool IsToiletDrawer => StallConfig != null;

	internal bool IsCleaningClassroomDesk { get; private set; }

	private bool CanRefillWhileClosed
	{
		get
		{
			if (!IsHotPotDrawer && !IsToiletDrawer)
			{
				return IsBedDrawer;
			}
			return true;
		}
	}

	private int RefillRemainingThreshold
	{
		get
		{
			if (!IsToiletDrawer)
			{
				if (!IsBedDrawer)
				{
					if (!(drawerOwner is DoodleDrawerConfig))
					{
						return config.refillRemainingThreshold;
					}
					return 0;
				}
				return bedConfig.refillRemainingThreshold;
			}
			return StallConfig.refillRemainingThreshold;
		}
	}

	internal int StateVersion => drawerStateVersion;

	internal static void ClearFootprintCache()
	{
		prefabFootprints.Clear();
		loadedFootprints = false;
	}

	internal static void PrepareFootprints()
	{
		if (!loadedFootprints)
		{
			DrawerFootprintCatalog catalog = Resources.Load<DrawerFootprintCatalog>("Config/DrawerFootprints")
				?? PortConfigBundle.Load<DrawerFootprintCatalog>("DrawerFootprints");
			catalog?.CopyTo(prefabFootprints);
			loadedFootprints = true;
		}
	}

	internal static bool TryGetFootprint(string path, out DrawerFootprintCatalog.ItemFootprint footprint)
	{
		PrepareFootprints();
		return prefabFootprints.TryGetValue(path, out footprint);
	}

	private int GetStoredItemCount(Unit takeOut = null, int? gridID = null)
	{
		int num = 0;
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		IReadOnlyList<Unit> mountedUnits = instance.GetMountedUnits(base.owner.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit = mountedUnits[i];
			if (unit != null && unit != takeOut && unit.isActived && !unit.IsDead)
			{
				MountingPointDataNet mount = unit.GetData<RoleData>().NetData.MountingPointNet;
				if (mount.HaveValue && mount.MountingUID == base.owner.UID && CountsForGrid(in mount, gridID))
				{
					num++;
				}
			}
		}
		if (itemUIDs.Count == 0 || IsCleaningClassroomDesk)
		{
			return num;
		}
		foreach (ulong itemUID in itemUIDs)
		{
			Unit unitByUID = instance.GetUnitByUID(itemUID);
			if (unitByUID != null && unitByUID != takeOut && unitByUID.isActived && !unitByUID.IsDead)
			{
				RoleData data = unitByUID.GetData<RoleData>();
				MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
				if (mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L && mountingPointNet.MountingUID != base.owner.UID && mountingPointNet.SourceDrawerUID == base.owner.UID && CountsForGrid(in data.NetData.DrawerReturnMount, gridID))
				{
					num++;
				}
			}
		}
		return num;
	}

	private static bool CountsForGrid(in MountingPointDataNet mount, int? gridID)
	{
		if (gridID.HasValue)
		{
			if (mount.HaveValue && mount.UseDrawerGrid)
			{
				return mount.DrawerGridID == gridID.Value;
			}
			return false;
		}
		return true;
	}

	private bool HasGridCapacity(DrawerPlacementGrid grid, Unit takeOut = null)
	{
		if (IsCurrentGrid(grid))
		{
			return GetStoredItemCount(takeOut, grid.GridID) < grid.MaxStoredItems;
		}
		return false;
	}

	internal bool HasStorageCapacity(Unit takeOut = null)
	{
		if (!hasPlacementGrids)
		{
			return GetStoredItemCount(takeOut) < ConfigManager.LevelSceneSetting.drawerCapacity;
		}
		foreach (DrawerPlacementGrid placementGrid in placementGrids)
		{
			if (HasGridCapacity(placementGrid, takeOut))
			{
				return true;
			}
		}
		return false;
	}

	public Unit GetSeatUnit()
	{
		if (!(StallConfig != null))
		{
			return config?.GetChairUnit();
		}
		return StallConfig.GetToiletUnit();
	}

	internal void ConfigureCleaningDesk(bool selectedForFood)
	{
		IsCleaningClassroomDesk = drawerOwner is TableConfig tableConfig && !(tableConfig is TeacherTableConfig) && !IsToiletDrawer;
		cleaningDrawerHasFood = IsCleaningClassroomDesk & selectedForFood;
		RefreshCleaningTargetFloor();
	}

	private void RefreshCleaningTargetFloor()
	{
		int floor = 0;
		if (IsCleaningClassroomDesk && base.owner.transform != null)
		{
			floor = (ClassroomConfig.Active?.FindInterior(base.owner.Position))?.floorIndex ?? 12;
		}
		MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, floor);
	}

	private bool NeedsSingleRefill(Unit justRemoved = null)
	{
		if (!IsHotPotDrawer)
		{
			return GetStoredItemCount(justRemoved) <= RefillRemainingThreshold;
		}
		return true;
	}

	private bool CanCreateItems(bool manual)
	{
		if ((drawerOwner == null) | manual)
		{
			return drawerOwner != null;
		}
		if (IsCleaningClassroomDesk)
		{
			if (drawerOwner.AllowDrawerItemGeneration && cleaningDrawerHasFood)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
		if (drawerOwner.AllowDrawerItemGeneration)
		{
			if (config is TeacherTableConfig)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return true;
		}
		return false;
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
		MsgCenter.Register<ulong, ulong>(2005, OnItemUseCompleted);
		openState = false;
		_targetPos = Vector3.zero;
		closePos = (openPos = (openPos_other = Vector3.zero));
		config = null;
		StallConfig = null;
		drawerOwner = null;
		bedConfig = null;
		itemsInitialized = false;
		IsCleaningClassroomDesk = false;
		cleaningDrawerHasFood = false;
		ClearPlacementGrids();
		itemUIDs.Clear();
		itemCells.Clear();
		itemSlots.Clear();
		pendingRefills.Clear();
		refillOpenerUID = 0uL;
		isRefilling = false;
		fillAllOnOpen = false;
		initialItemsLoading = false;
		refillAfterInitialization = false;
		drawerStateVersion++;
		generationVersion++;
		pendingAddItems.Clear();
	}

	public override void OnPassive()
	{
		generationVersion++;
		pendingAddItems.Clear();
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(2005, this);
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		_targetPos = Vector3.zero;
		if (IsCleaningClassroomDesk)
		{
			MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, 0);
		}
		cleaningInteractionArea = null;
		StallConfig = null;
		drawerOwner = null;
		bedConfig = null;
		ClearPlacementGrids();
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		cleaningInteractionArea = null;
		IsCleaningClassroomDesk = false;
		cleaningDrawerHasFood = false;
		StallConfig = null;
		drawerOwner = null;
		bedConfig = null;
		ClearPlacementGrids();
		itemUIDs.Clear();
		itemCells.Clear();
		itemSlots.Clear();
		pendingRefills.Clear();
		base.OnRecycle();
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if (IsCleaningClassroomDesk)
		{
			if (state == EClassroomState.Classing)
			{
				TryInitOpenCleaningDrawer();
			}
			return;
		}
		if (config is TeacherTableConfig && state != EClassroomState.Classing)
		{
			generationVersion++;
			itemsInitialized = false;
			initialItemsLoading = false;
			refillAfterInitialization = false;
			isRefilling = false;
			fillAllOnOpen = false;
			RemoveMissingItems();
			pendingRefills.Clear();
			return;
		}
		if (state == EClassroomState.Classing && NetRuntime.IsServer && !itemsInitialized && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 15)
		{
			CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
			if (activeLayout != null)
			{
				activeLayout.ScheduleDrawer(this, generationVersion, base.owner.model);
				return;
			}
		}
		TryInitRandomItemsForSeatedPlayer(state == EClassroomState.Classing);
	}

	internal void StartCampusStock(int version, ObjectModel model)
	{
		if (base.IsActive && generationVersion == version && !itemsInitialized && model != null && (object)base.owner.model == model)
		{
			TryInitRandomItemsForSeatedPlayer(compactClassroomSpawn: true);
		}
	}

	internal void TryInitOpenCleaningDrawer()
	{
		if (cleaningDrawerHasFood && openState && !itemsInitialized)
		{
			InitRandomItems(syncMsg: true, compactClassroomSpawn: true).Forget();
		}
	}

	public void TryInitRandomItemsForSeatedPlayer()
	{
		TryInitRandomItemsForSeatedPlayer(compactClassroomSpawn: false);
	}

	private void TryInitRandomItemsForSeatedPlayer(bool compactClassroomSpawn)
	{
		if (MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing || !CanGenerateItems || IsCleaningClassroomDesk)
		{
			return;
		}
		if (config is TeacherTableConfig)
		{
			InitRandomItems(syncMsg: true, compactClassroomSpawn).Forget();
			return;
		}
		Unit drawerOccupant = DrawerOccupant;
		if (drawerOccupant != null && drawerOccupant.isPlayer)
		{
			if (IsExamDrawer && itemsInitialized)
			{
				RefillFood().Forget();
			}
			else
			{
				InitRandomItems(syncMsg: true, compactClassroomSpawn).Forget();
			}
		}
	}

	public UniTask<List<UnitDataNet>> InitRandomItems(bool syncMsg = true)
	{
		return InitRandomItems(syncMsg, compactClassroomSpawn: false);
	}

	private async UniTask<List<UnitDataNet>> InitRandomItems(bool syncMsg, bool compactClassroomSpawn)
	{
		if (itemsInitialized || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || !CanGenerateItems)
		{
			return null;
		}
		List<int> initialRandomPoolIds = drawerOwner.GetInitialRandomPoolIds();
		if (initialRandomPoolIds == null)
		{
			return null;
		}
		List<int> list = new List<int>();
		if (initialRandomPoolIds.IsNullOrEmpty())
		{
			return await InitItemList(list, syncMsg, compactClassroomSpawn);
		}
		IReadOnlyDictionary<int, float> currentMultipliers = StudentItemWeights.GetCurrentMultipliers();
		foreach (int item in initialRandomPoolIds)
		{
			if (item > 0)
			{
				IReadOnlyDictionary<int, float> weightMultipliers = currentMultipliers;
				List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(item, 1, null, null, 1f, weightMultipliers);
				if (randomWithCfg == null)
				{
					Debug.LogWarning($"抽屉物品 RandomPool ID 不存在：{item}", config);
				}
				else
				{
					list.AddRange(randomWithCfg);
				}
			}
		}
		return await InitItemList(list, syncMsg, compactClassroomSpawn);
	}

	public bool ContainsGeneratedItem(ulong itemUID)
	{
		return itemUIDs.Contains(itemUID);
	}

	public async UniTask<Unit> AddItemAsync(int itemID)
	{
		if (!base.IsActive || base.owner?.model == null || config == null || MonoSingletonT<NetManager>.Instance == null)
		{
			return null;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return await AddItemOnServerAsync(itemID, 0uL);
		}
		if (!NetRuntime.IsClientOnly || !NetRuntime.IsConnected || NetRuntime.Connection == null)
		{
			return null;
		}
		uint requestID = ++nextAddItemRequestID;
		int version = generationVersion;
		NetworkConnection connection = NetRuntime.Connection;
		PendingAddItem pending = new PendingAddItem();
		pendingAddItems.Add(requestID, pending);
		float deadline = Time.realtimeSinceStartup + 30f;
		try
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new DrawerAddItemRequest_C2S
			{
				drawerUID = base.owner.UID,
				requestID = requestID,
				itemID = itemID
			});
			await UniTask.WaitUntil(() => pending.received || !base.IsActive || version != generationVersion || !NetRuntime.IsConnected || NetRuntime.Connection != connection || Time.realtimeSinceStartup >= deadline);
			if (!pending.received || pending.itemUID == 0L || !base.IsActive || version != generationVersion || !NetRuntime.IsConnected || NetRuntime.Connection != connection)
			{
				return null;
			}
			await UniTask.WaitUntil(() => MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pending.itemUID) != null || MonoSingletonT<UnitManager>.Instance.WasUnitRecycled(pending.itemUID) || !base.IsActive || version != generationVersion || !NetRuntime.IsConnected || NetRuntime.Connection != connection || Time.realtimeSinceStartup >= deadline);
			if (!base.IsActive || version != generationVersion || !NetRuntime.IsConnected || NetRuntime.Connection != connection)
			{
				return null;
			}
			return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pending.itemUID);
		}
		finally
		{
			pendingAddItems.Remove(requestID);
		}
	}

	public void ApplyAddItemResult(DrawerAddItemResponse_S2C response)
	{
		if (base.owner != null && response.drawerUID == base.owner.UID && pendingAddItems.TryGetValue(response.requestID, out var value))
		{
			value.itemUID = response.itemUID;
			value.received = true;
		}
	}

	internal async UniTask<Unit> AddItemOnServerAsync(int itemID, ulong cooldownPlayerUID = 0uL, int creatorItemID = 0)
	{
		if (!base.IsActive || base.owner?.model == null || !CanCreateItems(manual: true) || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return null;
		}
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(itemID);
		if (orDefault == null || orDefault.Type != 6 || string.IsNullOrEmpty(orDefault.ModelPath))
		{
			Debug.LogWarning($"抽屉无法添加道具，学生道具 ID 无效：{itemID}", config);
			return null;
		}
		if (hasPlacementGrids)
		{
			List<UnitDataNet> list = await InitGridItems(new List<int> { itemID }, syncMsg: true, refill: true, null, manual: true, compactClassroomSpawn: false, cooldownPlayerUID, creatorItemID);
			return (list.Count > 0) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(list[0].UID) : null;
		}
		int num = FindFreeItemSlot();
		if (num < 0 || !StudentItemWeights.CanSpawnFoodRefillItem(cooldownPlayerUID, itemID))
		{
			return null;
		}
		UnitDataNet unitDataNet = CreateSlotItem(itemID, num, syncMsg: true, compactClassroomSpawn: false, creatorItemID);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(unitDataNet.UID);
		if (unitByUID != null)
		{
			StudentItemWeights.OnRefillItemSpawned(cooldownPlayerUID, itemID);
		}
		return unitByUID;
	}

	private void OnItemUseCompleted(ulong itemUID, ulong userUID)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID);
		MountingPointDataNet? mountingPointDataNet = unitByUID?.GetData<RoleData>()?.NetData.MountingPointNet;
		if (mountingPointDataNet.HasValue && mountingPointDataNet.Value.SourceDrawerUID == base.owner.UID && mountingPointDataNet.Value.MountingUID == userUID)
		{
			if (NetRuntime.IsAuthority && itemUIDs.Contains(itemUID))
			{
				StudentItemWeights.LogRefillCooldownOnUse(userUID, unitByUID.ID);
			}
			OnItemDetached(itemUID, allowRefill: true, userUID);
		}
	}

	public void OnItemDetached(ulong itemUID, bool allowRefill = true, ulong playerUID = 0uL)
	{
		if (base.IsActive && !(MonoSingletonT<NetManager>.Instance == null) && MonoSingletonT<NetManager>.Instance.IsHost() && itemUIDs.Remove(itemUID))
		{
			itemCells.Remove(itemUID);
			itemSlots.Remove(itemUID);
			if ((!IsCleaningClassroomDesk & allowRefill) && CanGenerateItems && NeedsSingleRefill(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID)))
			{
				Unit unit = ((playerUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID) : DrawerOccupant);
				pendingRefills.AddLast((unit != null && unit.isPlayer && unit.IsStudent) ? unit.UID : 0);
				RefillFood().Forget();
			}
		}
	}

	private async UniTask RefillFood()
	{
		if (IsCleaningClassroomDesk || !CanGenerateItems || isRefilling || (!openState && !CanRefillWhileClosed) || !base.IsActive || !itemsInitialized || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (initialItemsLoading)
		{
			refillAfterInitialization = true;
			return;
		}
		isRefilling = true;
		int version = generationVersion;
		try
		{
			await UniTask.Yield();
			while (CanGenerateItems && base.IsActive && (openState || CanRefillWhileClosed) && version == generationVersion)
			{
				bool fillAll = fillAllOnOpen;
				LinkedListNode<ulong> request = pendingRefills.First;
				if (!fillAll && request == null)
				{
					break;
				}
				int? stateVersion = ((!fillAll && CanRefillWhileClosed) ? ((int?)null) : new int?(drawerStateVersion));
				if (!fillAll && !NeedsSingleRefill())
				{
					pendingRefills.Clear();
					break;
				}
				ulong playerUID = (fillAll ? refillOpenerUID : request.Value);
				Unit refillStudent = (IsExamDrawer ? DrawerOccupant : null);
				bool flag = await RefillOneFood(stateVersion, playerUID);
				if (!CanGenerateItems || !base.IsActive || version != generationVersion)
				{
					break;
				}
				if (stateVersion.HasValue && stateVersion != drawerStateVersion)
				{
					continue;
				}
				if (!flag)
				{
					if (IsExamDrawer && DrawerOccupant != refillStudent && (DrawerOccupant?.IsStudent ?? false))
					{
						continue;
					}
					if (fillAll)
					{
						fillAllOnOpen = HasStorageCapacity();
						if (!fillAllOnOpen)
						{
							pendingRefills.Clear();
						}
					}
					break;
				}
				if (request != null && request.List == pendingRefills)
				{
					pendingRefills.Remove(request);
				}
			}
		}
		finally
		{
			if (version == generationVersion)
			{
				isRefilling = false;
			}
		}
	}

	private async UniTask<bool> RefillOneFood(int? stateVersion, ulong playerUID)
	{
		if (!HasStorageCapacity())
		{
			return false;
		}
		if (!CanGenerateItems)
		{
			return false;
		}
		int refillRandomPoolId = drawerOwner.GetRefillRandomPoolId();
		if (refillRandomPoolId <= 0)
		{
			return false;
		}
		RandomPool pool = Tables.TbRandomPool.GetOrDefault(refillRandomPoolId);
		if (pool == null)
		{
			Debug.LogWarning($"抽屉补货 RandomPool ID 不存在：{refillRandomPoolId}", config);
			return false;
		}
		int version = generationVersion;
		IReadOnlyDictionary<int, float> itemWeightMultipliers = StudentItemWeights.GetRefillMultipliers(pool, playerUID, out var cooldownPlayerUID);
		List<int> randomWithCfgWithCount = RandomUtil.GetRandomWithCfgWithCount(pool, 1, 1, null, null, 1f, itemWeightMultipliers);
		if (randomWithCfgWithCount.IsNullOrEmpty())
		{
			if (!IsExamDrawer)
			{
				Debug.LogWarning($"抽屉补货 RandomPool ID 不存在或未抽到物品：{refillRandomPoolId}", config);
			}
			return false;
		}
		int firstItemID = randomWithCfgWithCount[UnityEngine.Random.Range(0, randomWithCfgWithCount.Count)];
		List<int> candidates = new List<int>();
		AddRefillCandidates(candidates, pool.Pool, pool.Weights, itemWeightMultipliers);
		AddRefillCandidates(candidates, pool.Pool2, pool.Weights2, itemWeightMultipliers);
		if (IsExamDrawer && !TrySelectExamRefillItem(ref pool, itemWeightMultipliers, candidates, ref firstItemID))
		{
			return false;
		}
		int itemID = firstItemID;
		do
		{
			if (!CanGenerateItems || !base.IsActive || version != generationVersion || (stateVersion.HasValue && stateVersion != drawerStateVersion) || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
			{
				return false;
			}
			candidates.Remove(itemID);
			if (!CanRefillExamItem(itemID) || !StudentItemWeights.CanSpawnRefillItem(cooldownPlayerUID, itemID))
			{
				continue;
			}
			cfg.Unit unit = Tables.TbUnit.Get(itemID);
			if (unit == null || unit.Type != 6)
			{
				continue;
			}
			if (!hasPlacementGrids)
			{
				int num = FindFreeItemSlot();
				if (num < 0)
				{
					return false;
				}
				UnitDataNet unitDataNet = CreateSlotItem(itemID, num, syncMsg: true);
				if (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(unitDataNet.UID) != null)
				{
					StudentItemWeights.OnRefillItemSpawned(cooldownPlayerUID, itemID);
					if (DebugUtil.IsLogEnabled)
					{
						DebugUtil.LogI($"[道具CD] 补货池 {pool.Id}，生成物品 {itemID}");
					}
					return true;
				}
			}
			else if ((await InitGridItems(new List<int> { itemID }, syncMsg: true, refill: true, stateVersion, manual: false, compactClassroomSpawn: false, cooldownPlayerUID)).Count > 0)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"[道具CD] 补货池 {pool.Id}，生成物品 {itemID}");
				}
				return true;
			}
		}
		while (TryDrawRefillCandidate(pool, itemWeightMultipliers, candidates, ref itemID));
		return false;
	}

	private bool TrySelectExamRefillItem(ref RandomPool pool, IReadOnlyDictionary<int, float> itemWeightMultipliers, List<int> candidates, ref int firstItemID)
	{
		bool pickedCheatSheet = IsExamCheatSheet(firstItemID);
		candidates.RemoveAll((int itemID) => IsExamCheatSheet(itemID) != pickedCheatSheet);
		if (!pickedCheatSheet)
		{
			return candidates.Contains(firstItemID);
		}
		candidates.RemoveAll((int itemID) => !CanRefillExamItem(itemID));
		if (candidates.Count == 0)
		{
			int existingId = StudentRandomPoolIds.GetExistingId(10, MonoSingletonT<UnitManager>.Instance.StudentCount, 4);
			RandomPool orDefault = Tables.TbRandomPool.GetOrDefault(existingId);
			if (orDefault == null)
			{
				return false;
			}
			AddRefillCandidates(candidates, orDefault.Pool, orDefault.Weights, itemWeightMultipliers);
			AddRefillCandidates(candidates, orDefault.Pool2, orDefault.Weights2, itemWeightMultipliers);
			candidates.RemoveAll((int itemID) =>
			{
				cfg.Unit orDefault2 = Tables.TbUnit.GetOrDefault(itemID);
				return orDefault2 == null || orDefault2.SubType != 601;
			});
			pool = orDefault;
			return TryDrawRefillCandidate(pool, itemWeightMultipliers, candidates, ref firstItemID);
		}
		if (candidates.Contains(firstItemID))
		{
			return true;
		}
		return TryDrawRefillCandidate(pool, itemWeightMultipliers, candidates, ref firstItemID);
	}

	private static bool TryDrawRefillCandidate(RandomPool pool, IReadOnlyDictionary<int, float> itemWeightMultipliers, List<int> candidates, ref int firstItemID)
	{
		if (candidates.Count == 0)
		{
			return false;
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		if (itemWeightMultipliers != null)
		{
			foreach (KeyValuePair<int, float> itemWeightMultiplier in itemWeightMultipliers)
			{
				dictionary[itemWeightMultiplier.Key] = itemWeightMultiplier.Value;
			}
		}
		ExcludeOtherRefillItems(pool.Pool, candidates, dictionary);
		ExcludeOtherRefillItems(pool.Pool2, candidates, dictionary);
		IReadOnlyDictionary<int, float> weightMultipliers = dictionary;
		List<int> randomWithCfgWithCount = RandomUtil.GetRandomWithCfgWithCount(pool, 1, 1, null, null, 1f, weightMultipliers);
		if (randomWithCfgWithCount.IsNullOrEmpty())
		{
			return false;
		}
		firstItemID = randomWithCfgWithCount[UnityEngine.Random.Range(0, randomWithCfgWithCount.Count)];
		return true;
	}

	private static bool IsExamCheatSheet(int itemID)
	{
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(itemID);
		if (orDefault == null)
		{
			return false;
		}
		return orDefault.SubType == 612;
	}

	private bool CanRefillExamItem(int itemID)
	{
		if (!IsExamDrawer || !IsExamCheatSheet(itemID))
		{
			return true;
		}
		List<float> list = Tables.TbItem.GetOrDefault(itemID)?.Effect;
		if (list == null || list.Count == 0)
		{
			return false;
		}
		int num = (int)list[0];
		if (num <= 0 || !NetRuntime.IsServer)
		{
			return false;
		}
		Unit drawerOccupant = DrawerOccupant;
		if (drawerOccupant != null && drawerOccupant.isActived && drawerOccupant.IsStudent)
		{
			return !ExamAuthority.GetStudent(drawerOccupant).Completed.Contains(num);
		}
		return true;
	}

	private static void ExcludeOtherRefillItems(List<int> items, List<int> candidates, Dictionary<int, float> weights)
	{
		if (items == null)
		{
			return;
		}
		foreach (int item in items)
		{
			if (!candidates.Contains(item))
			{
				weights[item] = 0f;
			}
		}
	}

	private static void AddRefillCandidates(List<int> candidates, List<int> items, List<int> weights, IReadOnlyDictionary<int, float> itemWeightMultipliers)
	{
		if (items == null)
		{
			return;
		}
		bool flag = weights != null && weights.Count > 0;
		for (int i = 0; i < items.Count; i++)
		{
			if ((!flag || (i < weights.Count && weights[i] > 0)) && (itemWeightMultipliers == null || !itemWeightMultipliers.TryGetValue(items[i], out var value) || !(value <= 0f)) && !candidates.Contains(items[i]))
			{
				candidates.Add(items[i]);
			}
		}
	}

	public UniTask<List<UnitDataNet>> InitItemList(List<int> itemList, bool syncMsg = true)
	{
		return InitItemList(itemList, syncMsg, compactClassroomSpawn: false);
	}

	private async UniTask<List<UnitDataNet>> InitItemList(List<int> itemList, bool syncMsg, bool compactClassroomSpawn)
	{
		if (itemsInitialized || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || !CanGenerateItems)
		{
			return null;
		}
		if (!hasPlacementGrids && drawerOwner.DrawerItemPositions.IsNullOrEmpty())
		{
			Debug.LogWarning("抽屉没有找到 DrawerPlacementGrid，也没有配置 ItemPosList，无法生成道具。", base.owner.model);
			return null;
		}
		if (IsCleaningClassroomDesk && !openState)
		{
			return null;
		}
		itemsInitialized = true;
		List<UnitDataNet> itemDataList = new List<UnitDataNet>();
		if (itemList.IsNullOrEmpty())
		{
			if (fillAllOnOpen)
			{
				RefillFood().Forget();
			}
			return itemDataList;
		}
		int initialVersion = generationVersion;
		initialItemsLoading = true;
		try
		{
			IDrawerOwner initialOwner = drawerOwner;
			ObjectModel initialModel = base.owner.model;
			if (compactClassroomSpawn && !IsCleaningClassroomDesk)
			{
				CampusGateLayoutComponent layout = CampusGateLayoutComponent.ActiveLayout;
				if (layout != null)
				{
					do
					{
						await UniTask.NextFrame();
						if (initialVersion != generationVersion || !base.IsActive)
						{
							return itemDataList;
						}
						if (CampusGateLayoutComponent.ActiveLayout != layout || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
						{
							itemsInitialized = false;
							return itemDataList;
						}
					}
					while (!layout.TryStartCampusStock());
					goto IL_0292;
				}
			}
			if (!hasPlacementGrids)
			{
				while (compactClassroomSpawn && initialVersion == generationVersion && InitialSpawnWork.ShouldWait(openState))
				{
					await UniTask.NextFrame();
				}
			}
			goto IL_0292;
			IL_0292:
			if (initialVersion != generationVersion || !base.IsActive)
			{
				return itemDataList;
			}
			if (drawerOwner != initialOwner || base.owner.model != initialModel || !CanGenerateItems || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost() || (compactClassroomSpawn && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing))
			{
				itemsInitialized = false;
				return itemDataList;
			}
			if (hasPlacementGrids)
			{
				DrawerComponent drawerComponent = this;
				bool compactClassroomSpawn2 = compactClassroomSpawn;
				List<UnitDataNet> list = await drawerComponent.InitGridItems(itemList, syncMsg, refill: false, null, manual: false, compactClassroomSpawn2, 0uL);
				if (compactClassroomSpawn && initialVersion == generationVersion && list.Count == 0 && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
				{
					itemsInitialized = false;
				}
				return list;
			}
			using (new InitialSpawnWork(compactClassroomSpawn))
			{
				CreateInitialSlotItems(itemList, itemDataList, syncMsg, compactClassroomSpawn);
			}
			return itemDataList;
		}
		finally
		{
			if (initialVersion == generationVersion)
			{
				initialItemsLoading = false;
				if (refillAfterInitialization || fillAllOnOpen)
				{
					refillAfterInitialization = false;
					RefillFood().Forget();
				}
			}
		}
	}

	private void CreateInitialSlotItems(List<int> itemList, List<UnitDataNet> itemDataList, bool syncMsg, bool compactClassroomSpawn)
	{
		foreach (int item in itemList)
		{
			int num = FindFreeItemSlot();
			if (num < 0)
			{
				break;
			}
			cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(item);
			if (orDefault == null || orDefault.Type != 6)
			{
				Debug.LogWarning($"抽屉随机池中配置了无效的学生道具 ID：{item}", config);
			}
			else
			{
				itemDataList.Add(CreateSlotItem(item, num, syncMsg, compactClassroomSpawn));
			}
		}
	}

	private async UniTask<List<UnitDataNet>> InitGridItems(List<int> itemList, bool syncMsg, bool refill = false, int? stateVersion = null, bool manual = false, bool compactClassroomSpawn = false, ulong cooldownPlayerUID = 0uL, int creatorItemID = 0)
	{
		List<UnitDataNet> result = new List<UnitDataNet>();
		List<int> remaining = new List<int>(itemList);
		int version = generationVersion;
		DrawerPlacementGrid[] array = placementGrids.ToArray();
		Dictionary<DrawerPlacementGrid, float> freeAreas;
		if (refill && !manual && array.Length > 1)
		{
			RemoveMissingItems();
			freeAreas = new Dictionary<DrawerPlacementGrid, float>(array.Length);
			DrawerPlacementGrid[] array2 = array;
			foreach (DrawerPlacementGrid drawerPlacementGrid in array2)
			{
				if (IsCurrentGrid(drawerPlacementGrid))
				{
					RectInt rectInt = DrawerGridLayout.FindLargestFreeArea(drawerPlacementGrid.Columns, drawerPlacementGrid.Rows, GetOccupiedCells(drawerPlacementGrid.GridID));
					freeAreas[drawerPlacementGrid] = (float)(rectInt.width * rectInt.height) * drawerPlacementGrid.CellSize * drawerPlacementGrid.CellSize;
				}
			}
			Array.Sort(array, (DrawerPlacementGrid a, DrawerPlacementGrid b) => FreeArea(b).CompareTo(FreeArea(a)));
		}
		DrawerPlacementGrid[] array3 = array;
		foreach (DrawerPlacementGrid grid in array3)
		{
			if (!base.IsActive || version != generationVersion || !IsCurrentGrid(grid) || (stateVersion.HasValue && stateVersion != drawerStateVersion) || remaining.Count == 0)
			{
				break;
			}
			int candidateIndex = 0;
			List<int> singleItem = null;
			while (candidateIndex < remaining.Count)
			{
				int num2 = grid.MaxStoredItems - GetStoredItemCount(null, grid.GridID);
				if (num2 <= 0)
				{
					break;
				}
				bool singleSlot = !refill && num2 == 1;
				List<int> itemList2 = remaining;
				if (singleSlot)
				{
					if (singleItem == null)
					{
						singleItem = new List<int> { 0 };
					}
					singleItem[0] = remaining[candidateIndex];
					itemList2 = singleItem;
				}
				List<UnitDataNet> list = await InitItemsOnGrid(grid, itemList2, syncMsg, refill, stateVersion, manual, compactClassroomSpawn, cooldownPlayerUID, creatorItemID);
				if (!base.IsActive || version != generationVersion || !IsCurrentGrid(grid))
				{
					return result;
				}
				foreach (UnitDataNet item in list)
				{
					if (singleSlot)
					{
						remaining.RemoveAt(candidateIndex);
					}
					else
					{
						remaining.Remove(item.ID);
					}
					result.Add(item);
				}
				if (!singleSlot)
				{
					break;
				}
				if (list.Count == 0)
				{
					candidateIndex++;
				}
				else if (grid.MaxStoredItems == 1)
				{
					break;
				}
			}
		}
		if (!refill && remaining.Count > 0)
		{
			Debug.LogWarning($"本次抽屉布局摆放了 {result.Count}/{itemList.Count} 件物品，未放下的物品已跳过。", config);
		}
		return result;
		float FreeArea(DrawerPlacementGrid drawerPlacementGrid2)
		{
			if (!(drawerPlacementGrid2 != null) || !freeAreas.TryGetValue(drawerPlacementGrid2, out var value))
			{
				return -1f;
			}
			return value;
		}
	}

	private async UniTask<List<UnitDataNet>> InitItemsOnGrid(DrawerPlacementGrid placementGrid, List<int> itemList, bool syncMsg, bool refill, int? stateVersion, bool manual, bool compactClassroomSpawn, ulong cooldownPlayerUID, int creatorItemID)
	{
		int version = generationVersion;
		List<UnitDataNet> result = new List<UnitDataNet>();
		if (!CanCreateItems(manual) || !HasGridCapacity(placementGrid))
		{
			return result;
		}
		int currentFloor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		bool allowTightGridRotation = refill && !manual && ((currentFloor == 6 && IsToiletDrawer) || (currentFloor == 8 && IsBedDrawer) || currentFloor == 11);
		List<GridItem> candidates = new List<GridItem>();
		List<DrawerGridLayout.Item> footprints = new List<DrawerGridLayout.Item>();
		Transform placementRoot = placementGrid.transform;
		if (placementRoot.localToWorldMatrix.determinant == 0f)
		{
			Debug.LogWarning("抽屉挂载节点或其父节点的缩放不能为零，无法换算物品位置。", placementGrid);
			return result;
		}
		foreach (int itemID in itemList)
		{
			if (refill && !manual && !CanRefillExamItem(itemID))
			{
				continue;
			}
			cfg.Unit itemConfig = Tables.TbUnit.Get(itemID);
			if (itemConfig == null || itemConfig.Type != 6 || string.IsNullOrEmpty(itemConfig.ModelPath))
			{
				Debug.LogWarning($"抽屉随机池中配置了无效的学生道具 ID：{itemID}", config);
				continue;
			}
			if (!TryGetFootprint(itemConfig.ModelPath, out var footprint))
			{
				AssetRequest request = AssetsMgr.LoadAsync<GameObject>(itemConfig.ModelPath);
				try
				{
					if (!request.isDone)
					{
						await UniTask.WaitUntil(() => request.isDone);
					}
					if (!CanCreateItems(manual) || !base.IsActive || version != generationVersion || base.owner?.model == null || !IsCurrentGrid(placementGrid) || placementGrid.transform != placementRoot)
					{
						return result;
					}
					GameObject gameObject = request.asset as GameObject;
					if (gameObject == null)
					{
						Debug.LogWarning("道具预制体加载失败：" + itemConfig.ModelPath + "，" + request.error, config);
						continue;
					}
					ItemPlacementGrid componentInChildren = gameObject.GetComponentInChildren<ItemPlacementGrid>(includeInactive: true);
					if (componentInChildren == null)
					{
						Debug.LogWarning($"道具 {itemID} 缺少 ItemPlacementGrid，无法计算占地，已跳过。", config);
						continue;
					}
					if (gameObject.transform.localToWorldMatrix.determinant == 0f)
					{
						Debug.LogWarning($"道具 {itemID} 的根节点缩放不能为零，无法换算底面中心，已跳过。", config);
						continue;
					}
					footprint = new DrawerFootprintCatalog.ItemFootprint(gameObject.transform, componentInChildren, gameObject.transform.localScale);
					prefabFootprints[itemConfig.ModelPath] = footprint;
				}
				finally
				{
					AssetsMgr.Unload(request);
				}
			}
			GridItem item = new GridItem
			{
				id = itemID,
				scale = footprint.scale,
				normal = footprint.GetShape(placementGrid, rotated: false),
				rotated = footprint.GetShape(placementGrid, rotated: true)
			};
			bool flag = item.normal.cells.x <= placementGrid.Columns && item.normal.cells.y <= placementGrid.Rows;
			bool flag2 = footprint.allowRotate || (allowTightGridRotation && !flag && (itemConfig.SubType == 604 || itemConfig.SubType == 606));
			bool flag3 = flag2 && item.rotated.cells.x <= placementGrid.Columns && item.rotated.cells.y <= placementGrid.Rows;
			if (flag || flag3)
			{
				candidates.Add(item);
				footprints.Add(new DrawerGridLayout.Item
				{
					size = item.normal.cells,
					rotatedSize = item.rotated.cells,
					allowRotate = flag2
				});
			}
		}
		while (compactClassroomSpawn && version == generationVersion && InitialSpawnWork.ShouldWait(openState))
		{
			await UniTask.NextFrame();
		}
		if (!CanCreateItems(manual) || !base.IsActive || version != generationVersion || base.owner?.model == null || !IsCurrentGrid(placementGrid) || placementGrid.transform != placementRoot || (compactClassroomSpawn && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing) || (stateVersion.HasValue && stateVersion != drawerStateVersion) || MonoSingletonT<NetManager>.Instance == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return result;
		}
		using (new InitialSpawnWork(compactClassroomSpawn))
		{
			RemoveMissingItems();
			List<RectInt> occupiedCells = GetOccupiedCells(placementGrid.GridID);
			for (int num = 0; num < candidates.Count; num++)
			{
				int storedItemCount = GetStoredItemCount(null, placementGrid.GridID);
				if (storedItemCount >= placementGrid.MaxStoredItems || (refill && !manual && !fillAllOnOpen && !NeedsSingleRefill()))
				{
					break;
				}
				GridItem gridItem = candidates[num];
				if ((refill && !manual && !CanRefillExamItem(gridItem.id)) || (manual ? (!StudentItemWeights.CanSpawnFoodRefillItem(cooldownPlayerUID, gridItem.id)) : (!StudentItemWeights.CanSpawnRefillItem(cooldownPlayerUID, gridItem.id))))
				{
					continue;
				}
				DrawerGridLayout.Placement placement;
				using (initialPackMarker.Auto())
				{
					if (!DrawerGridLayout.TryPlaceDrawerItem(placementGrid.Columns, placementGrid.Rows, footprints[num], occupiedCells, placementGrid.MaxStoredItems, storedItemCount, out placement))
					{
						continue;
					}
				}
				DrawerFootprintCatalog.GridShape gridShape = (placement.rotated ? gridItem.rotated : gridItem.normal);
				Vector3 position = placementGrid.WorldMatrix.MultiplyPoint3x4(placementGrid.GetCellCenter(placement.cells));
				Vector3 vector5 = placementRoot.InverseTransformPoint(position) - gridShape.centerOffset;
				MountingPointDataNet mount = CreateItemMount(EUnitPartType.None);
				mount.UseLocalPose = true;
				mount.UseDrawerGrid = true;
				mount.DrawerGridID = placementGrid.GridID;
				mount.LocalPosition = vector5;
				mount.LocalRotation = gridShape.rotation.eulerAngles;
				mount.LocalScale = gridItem.scale;
				UnitDataNet unitDataNet = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(gridItem.id, placementRoot.TransformPoint(vector5), (placementRoot.rotation * gridShape.rotation).eulerAngles, delegate(ref UnitDataNet data)
				{
					data.MountingPointNet = mount;
					data.DrawerReturnMount = mount;
					data.CreaterItemID = creatorItemID;
					data.IsInteraction = true;
					data.IgnoreSync = true;
				}, 0uL, syncMsg && !compactClassroomSpawn);
				if (syncMsg & compactClassroomSpawn)
				{
					SendClassroomItemBorn(unitDataNet, byte.MaxValue);
				}
				if (MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(unitDataNet, isLocal: true) != null)
				{
					StudentItemWeights.OnRefillItemSpawned(cooldownPlayerUID, gridItem.id);
					itemUIDs.Add(unitDataNet.UID);
					itemCells.Add(unitDataNet.UID, new GridSpace
					{
						gridID = placementGrid.GridID,
						cells = placement.cells
					});
					occupiedCells.Add(placement.cells);
					result.Add(unitDataNet);
				}
			}
			return result;
		}
	}

	private void RemoveMissingItems()
	{
		for (int num = itemUIDs.Count - 1; num >= 0; num--)
		{
			ulong num2 = itemUIDs[num];
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num2);
			if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead)
			{
				itemUIDs.RemoveAt(num);
				itemCells.Remove(num2);
				itemSlots.Remove(num2);
			}
		}
	}

	private int FindFreeItemSlot(Unit takeOut = null)
	{
		if (GetStoredItemCount(takeOut) >= ConfigManager.LevelSceneSetting.drawerCapacity)
		{
			return -1;
		}
		RemoveMissingItems();
		if (drawerOwner.DrawerItemPositions.IsNullOrEmpty())
		{
			return -1;
		}
		int num = Mathf.Min(drawerOwner.DrawerItemPositions.Count, 4);
		for (int i = 0; i < num; i++)
		{
			bool flag = false;
			foreach (KeyValuePair<ulong, int> itemSlot in itemSlots)
			{
				if (itemSlot.Value == i && (takeOut == null || itemSlot.Key != takeOut.UID))
				{
					flag = true;
				}
			}
			if (drawerOwner.DrawerItemPositions[i] != null && !flag)
			{
				return i;
			}
		}
		return -1;
	}

	private UnitDataNet CreateSlotItem(int itemID, int slot, bool syncMsg, bool compactClassroomSpawn = false, int creatorItemID = 0)
	{
		UnitDataNet unitDataNet = MonoSingletonT<UnitManager>.Instance.CreateUnitNetData(itemID, drawerOwner.DrawerItemPositions[slot].position, Vector3.zero, delegate(ref UnitDataNet data)
		{
			data.MountingPointNet = CreateItemMount(GetSlotPart(slot));
			data.DrawerReturnMount = data.MountingPointNet;
			data.IsInteraction = true;
			data.IgnoreSync = true;
			data.CreaterItemID = creatorItemID;
		}, 0uL, syncMsg && !compactClassroomSpawn);
		if (syncMsg & compactClassroomSpawn)
		{
			SendClassroomItemBorn(unitDataNet, (byte)slot);
		}
		MonoSingletonT<UnitManager>.Instance.CreateCommonUnit(unitDataNet, isLocal: true);
		itemUIDs.Add(unitDataNet.UID);
		itemSlots.Add(unitDataNet.UID, slot);
		return unitDataNet;
	}

	public bool TryStoreHeldItem(Unit player, Unit item, out MountingPointDataNet mount, Unit takeOut = null)
	{
		mount = default;
		if (!NetRuntime.IsAuthority || !base.IsActive || base.owner?.model == null || player == null || !player.IsSitting || DrawerOccupant != player || item?.model == null || item.GetData<RoleData>()?.NetData.MountingPointNet.MountingUID != player.UID)
		{
			return false;
		}
		UnitDataNet netData = item.GetData<RoleData>().NetData;
		if (netData.MountingPointNet.SourceDrawerUID == base.owner.UID && itemUIDs.Contains(item.UID) && netData.DrawerReturnMount.HaveValue)
		{
			mount = netData.DrawerReturnMount;
			if (mount.UseDrawerGrid && GetPlacementGrid(mount.DrawerGridID) == null)
			{
				mount = default;
				return false;
			}
			return true;
		}
		if (takeOut?.GetData<RoleData>()?.NetData.MountingPointNet.SourceDrawerUID == base.owner.UID)
		{
			takeOut = null;
		}
		if (!HasStorageCapacity(takeOut))
		{
			return false;
		}
		RemoveMissingItems();
		if (!hasPlacementGrids)
		{
			if (drawerOwner == null)
			{
				return false;
			}
			int num = FindFreeItemSlot(takeOut);
			if (num < 0)
			{
				return false;
			}
			mount = CreateItemMount(num switch
			{
				0 => EUnitPartType.Part3, 
				1 => EUnitPartType.Part4, 
				2 => EUnitPartType.Part5, 
				_ => EUnitPartType.Part6, 
			});
			mount.UseLocalPose = true;
			mount.LocalScale = (item.createMountData.UseLocalPose ? item.createMountData.LocalScale : Vector3.one);
			if (!itemUIDs.Contains(item.UID))
			{
				itemUIDs.Add(item.UID);
			}
			itemSlots[item.UID] = num;
			return true;
		}
		ItemPlacementGrid componentInChildren = item.model.GetComponentInChildren<ItemPlacementGrid>(includeInactive: true);
		if (componentInChildren == null)
		{
			return false;
		}
		Vector3 vector5 = (item.createMountData.UseLocalPose ? item.createMountData.LocalScale : Vector3.one);
		DrawerFootprintCatalog.ItemFootprint itemFootprint = new DrawerFootprintCatalog.ItemFootprint(item.transform, componentInChildren, vector5);
		foreach (DrawerPlacementGrid placementGrid in placementGrids)
		{
			if (!IsCurrentGrid(placementGrid) || placementGrid.transform.localToWorldMatrix.determinant == 0f)
			{
				continue;
			}
			DrawerFootprintCatalog.GridShape shape = itemFootprint.GetShape(placementGrid, rotated: false);
			DrawerFootprintCatalog.GridShape shape2 = itemFootprint.GetShape(placementGrid, rotated: true);
			List<RectInt> occupiedCells = GetOccupiedCells(placementGrid.GridID, takeOut);
			if (DrawerGridLayout.TryPlaceDrawerItem(placementGrid.Columns, placementGrid.Rows, new DrawerGridLayout.Item
			{
				size = shape.cells,
				rotatedSize = shape2.cells,
				allowRotate = componentInChildren.AllowRotate90
			}, occupiedCells, placementGrid.MaxStoredItems, GetStoredItemCount(takeOut, placementGrid.GridID), out var placement))
			{
				DrawerFootprintCatalog.GridShape gridShape = (placement.rotated ? shape2 : shape);
				mount = CreateItemMount(EUnitPartType.None);
				mount.UseLocalPose = true;
				mount.UseDrawerGrid = true;
				mount.DrawerGridID = placementGrid.GridID;
				mount.LocalPosition = placementGrid.transform.InverseTransformPoint(placementGrid.WorldMatrix.MultiplyPoint3x4(placementGrid.GetCellCenter(placement.cells))) - gridShape.centerOffset;
				mount.LocalRotation = gridShape.rotation.eulerAngles;
				mount.LocalScale = vector5;
				if (!itemUIDs.Contains(item.UID))
				{
					itemUIDs.Add(item.UID);
				}
				itemCells[item.UID] = new GridSpace
				{
					gridID = placementGrid.GridID,
					cells = placement.cells
				};
				return true;
			}
		}
		return false;
	}

	public List<Transform> GetItemTransforms()
	{
		List<Transform> list = new List<Transform>();
		foreach (ulong itemUID in itemUIDs)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID);
			if (unitByUID?.transform != null && unitByUID.transform.IsChildOf(base.owner.transform))
			{
				list.Add(unitByUID.transform);
			}
		}
		return list;
	}

	private MountingPointDataNet CreateItemMount(EUnitPartType part)
	{
		return CreateItemMount(base.owner.UID, part);
	}

	private static MountingPointDataNet CreateItemMount(ulong drawerUID, EUnitPartType part)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			IsKinematic = true,
			IsInteraction = true,
			LayerName = "Interaction",
			MountingPoint = part,
			MountingUID = drawerUID,
			SourceDrawerUID = drawerUID,
			isSync = false
		};
	}

	private static EUnitPartType GetSlotPart(int slot)
	{
		return slot switch
		{
			1 => EUnitPartType.Part4, 
			2 => EUnitPartType.Part5, 
			3 => EUnitPartType.Part6, 
			_ => EUnitPartType.Part3, 
		};
	}

	private void SendClassroomItemBorn(UnitDataNet item, byte slot)
	{
		MountingPointDataNet mountingPointNet = item.MountingPointNet;
		ClassroomDrawerItemBorn_S2C message = new ClassroomDrawerItemBorn_S2C
		{
			drawerUID = base.owner.UID,
			unitUID = item.UID,
			itemID = item.ID,
			slot = slot,
			useToiletFoodLogic = item.UseToiletFoodLogic,
			gridID = mountingPointNet.DrawerGridID,
			localPosition = mountingPointNet.LocalPosition,
			localRotation = mountingPointNet.LocalRotation
		};
		NetworkQualityLog.RecordClassroomDrawerSpawn(message, item);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
	}

	internal static MountingPointDataNet CreateClassroomItemMount(ClassroomDrawerItemBorn_S2C message)
	{
		bool flag = message.slot == byte.MaxValue;
		MountingPointDataNet result = CreateItemMount(message.drawerUID, flag ? EUnitPartType.None : GetSlotPart(message.slot));
		if (flag)
		{
			result.UseLocalPose = (result.UseDrawerGrid = true);
			result.DrawerGridID = message.gridID;
			result.LocalPosition = message.localPosition;
			result.LocalRotation = message.localRotation;
		}
		return result;
	}

	internal bool TryResolveClassroomItemPose(ClassroomDrawerItemBorn_S2C message, out Vector3 position, out Vector3 rotation)
	{
		position = (rotation = Vector3.zero);
		if (message.slot == byte.MaxValue)
		{
			DrawerPlacementGrid placementGrid = GetPlacementGrid(message.gridID);
			if (placementGrid == null)
			{
				return false;
			}
			position = placementGrid.transform.TransformPoint(message.localPosition);
			rotation = (placementGrid.transform.rotation * Quaternion.Euler(message.localRotation)).eulerAngles;
			return true;
		}
		List<Transform> list = drawerOwner?.DrawerItemPositions;
		if (list == null || message.slot >= list.Count || list[message.slot] == null)
		{
			return false;
		}
		position = list[message.slot].position;
		return true;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		cleaningInteractionArea = null;
		BindMovementParts(obj);
		config = obj.GetComponentInParent<TableConfig>();
		StallConfig = obj.GetComponentInParent<ToiletConfig>();
		bedConfig = FindBedConfig(obj);
		if (bedConfig != null)
		{
			BedDrawerConfig bedDrawerConfig = obj.GetComponent<BedDrawerConfig>() ?? obj.gameObject.AddComponent<BedDrawerConfig>();
			bedDrawerConfig.BindBed(bedConfig);
			drawerOwner = bedDrawerConfig;
		}
		else
		{
			IDrawerOwner component = obj.GetComponent<DoodleDrawerConfig>();
			drawerOwner = component ?? config;
		}
		BindPlacementGrids(obj);
		if (IsCleaningClassroomDesk)
		{
			RefreshCleaningTargetFloor();
		}
		_targetPos = closePos;
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
		if (config is TeacherTableConfig)
		{
			TryInitRandomItemsForSeatedPlayer();
		}
	}

	private List<RectInt> GetOccupiedCells(int gridID, Unit takeOut = null)
	{
		List<RectInt> list = new List<RectInt>();
		foreach (KeyValuePair<ulong, GridSpace> itemCell in itemCells)
		{
			if (itemCell.Value.gridID == gridID && (takeOut == null || itemCell.Key != takeOut.UID))
			{
				list.Add(itemCell.Value.cells);
			}
		}
		return list;
	}

	private bool IsCurrentGrid(DrawerPlacementGrid grid)
	{
		if (grid != null && gridsByID.TryGetValue(grid.GridID, out var value))
		{
			return value == grid;
		}
		return false;
	}

	public DrawerPlacementGrid GetPlacementGrid(int gridID)
	{
		if (gridsByID.TryGetValue(gridID, out var value) && value != null)
		{
			return value;
		}
		if (gridsBound && missingGridIDs.Add(gridID))
		{
			Debug.LogError($"抽屉 {base.owner.UID} 找不到唯一的 Grid ID {gridID}，请检查 DrawerPlacementGrid 配置。", base.owner.model);
		}
		return null;
	}

	private void ClearPlacementGrids()
	{
		placementGrids.Clear();
		gridsByID.Clear();
		missingGridIDs.Clear();
		hasPlacementGrids = false;
		gridsBound = false;
	}

	private void BindPlacementGrids(ObjectModel obj)
	{
		ClearPlacementGrids();
		bool flag = true;
		DrawerPlacementGrid[] componentsInChildren = obj.GetComponentsInChildren<DrawerPlacementGrid>(includeInactive: true);
		foreach (DrawerPlacementGrid drawerPlacementGrid in componentsInChildren)
		{
			if (!(drawerPlacementGrid.GetComponentInParent<ObjectModel>(includeInactive: true) != obj))
			{
				hasPlacementGrids = true;
				if (drawerPlacementGrid.GridID < 0 || gridsByID.ContainsKey(drawerPlacementGrid.GridID))
				{
					Debug.LogError($"抽屉 {base.owner.UID} 的 Grid ID {drawerPlacementGrid.GridID} 重复或为负数，已停止网格摆放。", drawerPlacementGrid);
					flag = false;
				}
				else
				{
					gridsByID.Add(drawerPlacementGrid.GridID, drawerPlacementGrid);
					placementGrids.Add(drawerPlacementGrid);
				}
			}
		}
		if (!flag)
		{
			placementGrids.Clear();
			gridsByID.Clear();
		}
		placementGrids.Sort((DrawerPlacementGrid left, DrawerPlacementGrid right) => left.GridID.CompareTo(right.GridID));
		gridsBound = true;
	}

	private static BedConfig FindBedConfig(ObjectModel obj)
	{
		Transform parent = obj.transform.parent;
		while (parent != null)
		{
			BedConfig[] componentsInChildren = parent.GetComponentsInChildren<BedConfig>(includeInactive: true);
			foreach (BedConfig bedConfig in componentsInChildren)
			{
				if (bedConfig.drawer == obj)
				{
					return bedConfig;
				}
			}
			parent = parent.parent;
		}
		return obj.GetComponentInParent<BedConfig>();
	}

	protected virtual void BindMovementParts(ObjectModel obj)
	{
		if (closePos == Vector3.zero)
		{
			Transform part = obj.GetPart(EUnitPartType.Part2);
			if (part != null)
			{
				closePos = part.position;
			}
		}
		if (openPos == Vector3.zero)
		{
			Transform part2 = obj.GetPart(EUnitPartType.Part1);
			if (part2 != null)
			{
				openPos = part2.position;
			}
		}
		if (openPos_other == Vector3.zero)
		{
			Transform part3 = obj.GetPart(EUnitPartType.Part7);
			if (part3 != null)
			{
				openPos_other = part3.position;
			}
		}
	}

	public void CloseDrawer(bool isLocalPlayer = true)
	{
		CloseDrawer(isLocalPlayer, sync: true);
	}

	internal void CloseDrawer(bool isLocalPlayer, bool sync)
	{
		if (openState)
		{
			openState = false;
			drawerStateVersion++;
			if (!CanRefillWhileClosed && !IsExamDrawer)
			{
				pendingRefills.Clear();
			}
			fillAllOnOpen = false;
			_targetPos = closePos;
			if (isLocalPlayer && bedConfig == null && MonoSingletonT<UnitManager>.Instance.localPlayer.IsSitting)
			{
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("DrawerClose");
			}
			if (sync)
			{
				SendDrawerState();
			}
		}
	}

	public void OpenDrawer(bool isLocalPlayer = true)
	{
		if (!openState)
		{
			openState = true;
			drawerStateVersion++;
			OnDrawerOpened(isLocalPlayer ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : 0);
			_targetPos = ((isLocalPlayer || IsCleaningClassroomDesk) ? openPos : openPos_other);
			if (isLocalPlayer && bedConfig == null && MonoSingletonT<UnitManager>.Instance.localPlayer.IsSitting)
			{
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<AnimationComponent>()?.PlayAnimSync("DrawerOpen");
			}
			SendDrawerState();
		}
	}

	private void SendDrawerState()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new DrawerStateMessageResponse_S2C
			{
				unitUID = base.owner.UID,
				openState = openState
			});
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new DrawerStateMessageRequest_C2S
			{
				unitUID = base.owner.UID,
				openState = openState,
				requestID = ++LastStateRequest
			});
		}
	}

	public void OnResponseDrawerState(bool openState, ulong playerUID = 0uL)
	{
		if (drawerOwner == null && StallConfig == null)
		{
			return;
		}
		Vector3 vector5 = openPos;
		if (!IsCleaningClassroomDesk && DrawerOccupant != MonoSingletonT<UnitManager>.Instance.localPlayer)
		{
			vector5 = openPos_other;
		}
		bool num = this.openState != openState;
		this.openState = openState;
		if (num)
		{
			drawerStateVersion++;
			if (openState)
			{
				OnDrawerOpened(playerUID);
			}
			else
			{
				if (!CanRefillWhileClosed && !IsExamDrawer)
				{
					pendingRefills.Clear();
				}
				fillAllOnOpen = false;
			}
		}
		_targetPos = (openState ? vector5 : closePos);
	}

	private void OnDrawerOpened(ulong playerUID)
	{
		if (drawerOwner is DoodleDrawerConfig)
		{
			return;
		}
		if (IsCleaningClassroomDesk)
		{
			if (cleaningDrawerHasFood && !itemsInitialized)
			{
				InitRandomItems().Forget();
			}
			return;
		}
		if (IsBedDrawer || IsToiletDrawer)
		{
			Unit drawerOccupant = DrawerOccupant;
			if (drawerOccupant != null && drawerOccupant.UnitSubType == EUnitSubType.Student_NPC)
			{
				return;
			}
		}
		if (IsHotPotDrawer)
		{
			fillAllOnOpen = false;
			RefillFood().Forget();
			return;
		}
		if (!CanRefillWhileClosed)
		{
			pendingRefills.Clear();
		}
		Unit unit = ((playerUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID) : DrawerOccupant);
		refillOpenerUID = ((unit != null && unit.isPlayer && unit.IsStudent) ? unit.UID : 0);
		fillAllOnOpen = true;
		if (!itemsInitialized && config is TeacherTableConfig && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			InitRandomItems().Forget();
		}
		RefillFood().Forget();
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		Transform transform = base.owner.transform;
		if (!(transform == null))
		{
			Vector3 position = transform.position;
			if (position == _targetPos)
			{
				_targetPos = Vector3.zero;
				return;
			}
			Vector3 vector5 = Vector3.Lerp(position, _targetPos, iDt * 5f);
			transform.position = (((vector5 - _targetPos).sqrMagnitude < 9.999999E-09f) ? _targetPos : vector5);
		}
	}

	public bool CanPlayerInteract(Unit player)
	{
		if (player == null || player.BedBlocksItems)
		{
			return false;
		}
		if (IsBedDrawer)
		{
			return player.IsHalfLying;
		}
		if (player.IsSitting)
		{
			return true;
		}
		if (player.IsStudent && IsCleaningClassroomDesk && !player.IsStun && !player.BodyActionsBlocked)
		{
			EUnitFsmStateType eUnitFsmStateType = (EUnitFsmStateType)player.CurState();
			return eUnitFsmStateType == EUnitFsmStateType.PlayerIdle || eUnitFsmStateType == EUnitFsmStateType.PlayerMove;
		}
		return false;
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (SeatInteractionUtility.CanInteract(MonoSingletonT<UnitManager>.Instance.localPlayer, base.owner) && !MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher && CanPlayerInteract(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			if (openState)
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Close")));
			}
			else
			{
				interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Open")));
			}
		}
	}

	public void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (SeatInteractionUtility.CanInteract(MonoSingletonT<UnitManager>.Instance.localPlayer, base.owner) && !MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher && CanPlayerInteract(MonoSingletonT<UnitManager>.Instance.localPlayer) && cmdType == eCmdType.Interect1 && eClickType == eClickType.Down)
		{
			StudentItemUseComponent component = MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<StudentItemUseComponent>();
			component?.TryReturnBook();
			if (MonoSingletonT<ClassroomManager>.Instance.currentFloor != 12)
			{
				component?.TempBlockInterect(0.5f);
			}
			if (openState)
			{
				CloseDrawer();
			}
			else
			{
				OpenDrawer();
			}
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	public void CreateTargetItem(int itemID)
	{
		AddItemAsync(itemID);
	}
}
