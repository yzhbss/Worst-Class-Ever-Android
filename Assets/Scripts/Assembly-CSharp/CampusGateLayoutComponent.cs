using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using UnityEngine.AI;
using cfg;

public sealed class CampusGateLayoutComponent : UnitComponent
{
	private enum StockResult
	{
		Unavailable = 0,
		Discarded = 1,
		Stocked = 2
	}

	internal enum GateAccess
	{
		Missing = 0,
		Closed = 1,
		Open = 2
	}

	private readonly struct BagVisual
	{
		private readonly MeshFilter loose;

		private readonly Mesh mesh;

		private readonly Material[] looseMaterials;

		private readonly Material[] wornMaterials;

		internal BagVisual(BackpackConfig bag, MeshFilter filter)
		{
			loose = filter;
			mesh = filter.sharedMesh;
			looseMaterials = bag.looseModel.sharedMaterials;
			wornMaterials = bag.wornModel.sharedMaterials;
		}

		internal void Restore(BackpackConfig bag)
		{
			if ((bool)bag)
			{
				if ((bool)loose)
				{
					loose.sharedMesh = mesh;
				}
				if ((bool)bag.looseModel)
				{
					bag.looseModel.sharedMaterials = looseMaterials;
				}
				if ((bool)bag.wornModel)
				{
					bag.wornModel.sharedMesh = mesh;
					bag.wornModel.sharedMaterials = wornMaterials;
				}
			}
		}
	}

	internal sealed class RefillQuota
	{
		private int limit;

		private int remaining;

		internal bool Exhausted => remaining <= 0;

		internal void Reset(int maximum)
		{
			remaining = (limit = maximum);
		}

		internal void Consume()
		{
			remaining--;
		}

		internal void Restore(int count)
		{
			remaining = Mathf.Min(limit, remaining + count);
		}
	}

	private static CampusGateLayoutComponent current;

	private CampusGateLayoutConfig config;

	private readonly Vector3[] deliveryPoints = new Vector3[20];

	private Vector3[] gatePoints;

	private readonly Dictionary<BackpackConfig, BagVisual> bags = new Dictionary<BackpackConfig, BagVisual>();

	private readonly HashSet<Rigidbody> continuousItems = new HashSet<Rigidbody>();

	private readonly List<CampusShelfComponent> shops = new List<CampusShelfComponent>();

	private readonly Queue<(ulong source, ulong playerUID, float readyAt, bool initial)> goodsRefills = new Queue<(ulong, ulong, float, bool)>();

	private readonly List<(ulong source, ulong playerUID)> vacantUntilDelivery = new List<(ulong, ulong)>();

	private readonly RefillQuota normalQuota = new RefillQuota();

	private readonly RefillQuota specialQuota = new RefillQuota();

	private readonly Dictionary<int, Vector3> displayOffsets = new Dictionary<int, Vector3>();

	private const int RefillsPerFrame = 2;

	private const double RefillBudgetSeconds = 0.001;

	private int lastRefillFrame = -1;

	private float nextStockCheck;

	private ulong speakerUID;

	private CampusCrosswalkComponent cachedCrossing;

	private CampusShelfComponent cachedBagShelf;

	private CampusRetractableGateComponent cachedGate;

	private const int PathsPerFrame = 4;

	private int pathFrame = -1;

	private int pathsUsed;

	private readonly Queue<(DrawerComponent drawer, int version, ObjectModel model)> initialDrawers = new Queue<(DrawerComponent, int, ObjectModel)>(48);

	private int stockFrame = -1;

	private int stockCount;

	private double stockDeadline;

	private bool prepareFootprints;

	private int classStartFrame = -1;

	private readonly List<Vector3> shopOccupants = new List<Vector3>();

	internal static CampusGateLayoutComponent ActiveLayout
	{
		get
		{
			CampusGateLayoutComponent campusGateLayoutComponent = current;
			if (campusGateLayoutComponent == null || !campusGateLayoutComponent.IsActive)
			{
				return null;
			}
			return current;
		}
	}

	internal Unit Speaker
	{
		get
		{
			if (speakerUID != 0L)
			{
				return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(speakerUID);
			}
			return null;
		}
	}

	internal BoxCollider DeliveryZone
	{
		get
		{
			if (!(config.delivery != null))
			{
				return null;
			}
			return config.delivery.zone;
		}
	}

	internal Transform ShopSpawn
	{
		get
		{
			if (!(config.delivery != null))
			{
				return null;
			}
			return config.delivery.shopSpawn;
		}
	}

	internal CampusCrosswalkComponent Crossing => ResolveBound(config.crossing, ref cachedCrossing);

	internal CampusShelfComponent BagShelf => ResolveBound(config.bagShelf, ref cachedBagShelf);

	internal bool HasBackpackShelf => config.bagShelf != null;

	internal CampusRetractableGateComponent RetractableGate
	{
		get
		{
			CampusRetractableGateComponent campusRetractableGateComponent = cachedGate;
			if (campusRetractableGateComponent == null || !campusRetractableGateComponent.IsActive || cachedGate.owner != base.owner)
			{
				return cachedGate = base.owner.GetComponent<CampusRetractableGateComponent>();
			}
			return cachedGate;
		}
	}

	internal GateAccess CurrentGateAccess
	{
		get
		{
			CampusRetractableGateComponent retractableGate = RetractableGate;
			if (retractableGate != null && retractableGate.Ready)
			{
				if (!retractableGate.IsOpen)
				{
					return GateAccess.Closed;
				}
				return GateAccess.Open;
			}
			return GateAccess.Missing;
		}
	}

	internal bool CanPlanShopWalk
	{
		get
		{
			if (pathFrame == Time.frameCount)
			{
				return pathsUsed < 3;
			}
			return true;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!prepareFootprints)
			{
				return initialDrawers.Count != 0;
			}
			return true;
		}
	}

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (NetRuntime.IsServer && Time.time >= nextStockCheck && goodsRefills.TryPeek(out (ulong, ulong, float, bool) result))
			{
				return Time.time >= result.Item3;
			}
			return false;
		}
	}

	internal bool IsDeliveryItem(int id)
	{
		return GetDeliveryScore(id) > 0;
	}

	private static T ResolveBound<T>(ObjectModel target, ref T cached) where T : UnitComponent
	{
		if (target == null)
		{
			return cached = null;
		}
		T val = cached;
		if (val != null && val.IsActive && cached.owner.UID == target.UID && (object)cached.owner.model == target)
		{
			return cached;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(target.UID);
		return cached = ((unitByUID != null) ? unitByUID.GetComponent<T>() : null);
	}

	internal bool UsesRetractableGateApproach(ulong uid, int offset = 0)
	{
		Transform[] gateApproaches = config.gateApproaches;
		if (gateApproaches != null && gateApproaches.Length > 0)
		{
			return (ulong)((long)uid + (long)offset) % (ulong)config.gateApproaches.Length == 0;
		}
		return false;
	}

	internal bool TryReservePaths(int count, bool urgent = false)
	{
		int frameCount = Time.frameCount;
		if (pathFrame != frameCount)
		{
			pathFrame = frameCount;
			pathsUsed = 0;
		}
		if (pathsUsed + count > (urgent ? 4 : 3))
		{
			NetworkQualityLog.RecordCampusDeferral();
			return false;
		}
		pathsUsed += count;
		return true;
	}

	internal void ResetInitialStock(EClassroomState state)
	{
		initialDrawers.Clear();
		classStartFrame = ((state == EClassroomState.Classing) ? Time.frameCount : (-1));
	}

	internal void ScheduleDrawer(DrawerComponent drawer, int version, ObjectModel model)
	{
		initialDrawers.Enqueue((drawer, version, model));
	}

	internal bool TryStartCampusStock()
	{
		int frameCount = Time.frameCount;
		if (frameCount == classStartFrame)
		{
			return false;
		}
		if (stockFrame != frameCount)
		{
			stockFrame = frameCount;
			stockCount = 0;
			stockDeadline = Time.realtimeSinceStartupAsDouble + 0.001;
		}
		if (stockCount >= 2 || Time.realtimeSinceStartupAsDouble >= stockDeadline)
		{
			return false;
		}
		stockCount++;
		return true;
	}

	public override void OnUpdate(float dt)
	{
		if (prepareFootprints)
		{
			prepareFootprints = false;
			if (NetRuntime.IsServer)
			{
				DrawerComponent.PrepareFootprints();
			}
		}
		while (initialDrawers.Count != 0 && TryStartCampusStock())
		{
			(DrawerComponent, int, ObjectModel) tuple = initialDrawers.Dequeue();
			tuple.Item1.StartCampusStock(tuple.Item2, tuple.Item3);
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		pathFrame = (stockFrame = (classStartFrame = -1));
		prepareFootprints = NetRuntime.IsServer;
		config = obj.GetComponent<CampusGateLayoutConfig>();
		normalQuota.Reset(config.normalRefillLimit);
		specialQuota.Reset(config.specialRefillLimit);
		current = this;
		if (NetworkClient.active)
		{
			SingletonT<FxManager>.Instance.PrepareFx(100004);
		}
	}

	internal void SetLooseItem(ObjectModel item, bool loose)
	{
		if (!item.TryGetComponent<Rigidbody>(out var component))
		{
			return;
		}
		if (loose && !component.isKinematic)
		{
			ClassroomConfig active = ClassroomConfig.Active;
			if ((object)active != null && active.VisibleFloor == 15)
			{
				if (component.collisionDetectionMode == CollisionDetectionMode.Discrete)
				{
					component.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
					continuousItems.Add(component);
				}
				return;
			}
		}
		if (continuousItems.Remove(component))
		{
			RestoreItemCollision(component);
		}
	}

	private static void RestoreItemCollision(Rigidbody body)
	{
		if (body != null && body.collisionDetectionMode == CollisionDetectionMode.ContinuousDynamic)
		{
			body.collisionDetectionMode = CollisionDetectionMode.Discrete;
		}
	}

	private void RestoreLooseItems()
	{
		foreach (Rigidbody continuousItem in continuousItems)
		{
			RestoreItemCollision(continuousItem);
		}
		continuousItems.Clear();
	}

	public override void OnPassive()
	{
		RestoreLooseItems();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreLooseItems();
		if (current == this)
		{
			current = null;
		}
		cachedCrossing = null;
		cachedBagShelf = null;
		cachedGate = null;
		if (speakerUID != 0L && NetRuntime.IsServer)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(speakerUID);
			if (unitByUID != null)
			{
				unitByUID.Back();
				if (NetRuntime.IsConnected)
				{
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new UnitDestroyMessageResponse_S2C
					{
						unitUID = speakerUID
					});
				}
			}
		}
		speakerUID = 0uL;
		foreach (KeyValuePair<BackpackConfig, BagVisual> bag in bags)
		{
			bag.Value.Restore(bag.Key);
		}
		bags.Clear();
		shopOccupants.Clear();
		shops.Clear();
		initialDrawers.Clear();
		prepareFootprints = false;
		goodsRefills.Clear();
		vacantUntilDelivery.Clear();
		displayOffsets.Clear();
		lastRefillFrame = -1;
		nextStockCheck = 0f;
		config = null;
	}

	internal void FitBag(BackpackConfig bag)
	{
		if ((bool)config && (bool)config.originalBagMesh && (bool)config.combinedBagMesh)
		{
			Material[] combinedBagMaterials = config.combinedBagMaterials;
			if (combinedBagMaterials != null && combinedBagMaterials.Length == 2 && (bool)config.combinedBagMaterials[0] && config.combinedBagMaterials[0].shader.isSupported && (bool)config.combinedBagMaterials[1] && (bool)bag && (bool)bag.wornModel && (bool)bag.looseModel && !bags.ContainsKey(bag) && !(bag.wornModel.sharedMesh != config.originalBagMesh) && bag.looseModel.TryGetComponent<MeshFilter>(out var component) && !(component.sharedMesh != config.originalBagMesh))
			{
				bags.Add(bag, new BagVisual(bag, component));
				MeshFilter meshFilter = component;
				Mesh sharedMesh = (bag.wornModel.sharedMesh = config.combinedBagMesh);
				meshFilter.sharedMesh = sharedMesh;
				MeshRenderer looseModel = bag.looseModel;
				combinedBagMaterials = (bag.wornModel.sharedMaterials = config.combinedBagMaterials);
				looseModel.sharedMaterials = combinedBagMaterials;
			}
		}
	}

	internal void ReleaseBag(BackpackConfig bag)
	{
		if ((bool)bag && bags.Remove(bag, out var value))
		{
			value.Restore(bag);
		}
	}

	internal RefillQuota GetRefillQuota(int id)
	{
		GameSetting gameSetting = ConfigManager.GameSetting;
		if (gameSetting.ItemWeightNormalItemIds.Contains(id))
		{
			return normalQuota;
		}
		if (gameSetting.ItemWeightPowerfulItemIds.Contains(id))
		{
			return specialQuota;
		}
		return null;
	}

	internal void OnPlayerDelivered()
	{
		normalQuota.Restore(config.normalRefillsPerDelivery);
		specialQuota.Restore(config.specialRefillsPerDelivery);
		foreach (var item in vacantUntilDelivery)
		{
			ScheduleGoodsRefill(item.source, item.playerUID);
		}
		vacantUntilDelivery.Clear();
	}

	internal async UniTask StockShopsAsync(IReadOnlyList<Unit> units, Func<bool> isCurrent)
	{
		if (!NetRuntime.IsServer || config == null || shops.Count != 0)
		{
			return;
		}
		SpawnSpeaker();
		CampusGateLayoutConfig layout = config;
		TableSettingConfig component = layout.GetComponent<TableSettingConfig>();
		double budget = (double)Mathf.Max(0.1f, (component != null) ? component.unitBindingBudgetMs : 2f) * 0.001;
		double deadline = Time.realtimeSinceStartupAsDouble + budget;
		int slots = 0;
		int bags;
		foreach (Unit unit in units)
		{
			CampusShelfComponent shelf = unit.GetComponent<CampusShelfComponent>();
			if (shelf == null)
			{
				continue;
			}
			ulong uid = unit.UID;
			int capacity = shelf.StockShop(this, out bags);
			for (int i = 0; i < bags; i++)
			{
				if (Time.realtimeSinceStartupAsDouble >= deadline)
				{
					await UniTask.NextFrame();
					if (!Valid())
					{
						return;
					}
					if (!unit.isActived || unit.UID != uid || unit.GetComponent<CampusShelfComponent>() != shelf)
					{
						capacity = 0;
						break;
					}
					deadline = Time.realtimeSinceStartupAsDouble + budget;
				}
				shelf.StockInitialBag(i);
			}
			if (capacity != 0)
			{
				shops.Add(shelf);
				slots += capacity;
			}
		}
		if (config.displayItems != null)
		{
			CampusGateLayoutConfig.DisplayItem[] displayItems = config.displayItems;
			for (int j = 0; j < displayItems.Length; j++)
			{
				CampusGateLayoutConfig.DisplayItem displayItem = displayItems[j];
				displayOffsets.TryAdd(displayItem.unitId, displayItem.offset);
			}
		}
		int initialCount = Mathf.Min(slots, Mathf.Min(config.goodsOnShelvesLimit, config.liveGoodsLimit));
		CampusShelfComponent opening = ((config.openingShopShelf == null) ? null : shops.Find((CampusShelfComponent candidate) => candidate.owner.UID == config.openingShopShelf.UID));
		HashSet<CampusShelfConfig.StockKind> unavailable = null;
		bags = 0;
		while (bags < initialCount)
		{
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				await UniTask.NextFrame();
				if (!Valid())
				{
					break;
				}
				deadline = Time.realtimeSinceStartupAsDouble + budget;
			}
			if (bags < config.openingShopGoods && (opening?.HasVacantGoodsSlot ?? false))
			{
				if (TryStockGoods(opening, initial: true, 0uL) == StockResult.Stocked)
				{
					bags++;
					continue;
				}
				opening = null;
			}
			if (Restock(0uL, 0uL, initial: true, ref unavailable) != StockResult.Stocked)
			{
				float item = Time.time + 0.5f;
				for (; bags < initialCount; bags++)
				{
					goodsRefills.Enqueue((0uL, 0uL, item, true));
				}
				break;
			}
			bags++;
		}
		bool Valid()
		{
			if (config == layout && layout != null)
			{
				return isCurrent();
			}
			return false;
		}
	}

	private void SpawnSpeaker()
	{
		if (NetRuntime.IsServer && speakerUID == 0L && !(config.delivery?.shopSpawn == null))
		{
			Transform shopSpawn = config.delivery.shopSpawn;
			Unit unit = MonoSingletonT<UnitManager>.Instance.CreateLooseItem(6124, shopSpawn.TransformPoint(config.speakerOffset), new Vector3(0f, shopSpawn.eulerAngles.y + config.speakerYaw, 0f), serverSimulatedDrop: true);
			if (unit != null)
			{
				speakerUID = unit.UID;
			}
		}
	}

	internal void OnSpeakerDelivered(ulong uid)
	{
		if (uid != 0L && uid == speakerUID)
		{
			speakerUID = 0uL;
			SpawnSpeaker();
		}
	}

	internal void ScheduleGoodsRefill(ulong source, ulong playerUID = 0uL)
	{
		if (shops.Count > 0)
		{
			goodsRefills.Enqueue((source, playerUID, Time.time + Mathf.Max(0.1f, config.goodsRestockSeconds), false));
		}
	}

	internal void RemoveShop(CampusShelfComponent shelf)
	{
		if (!shops.Remove(shelf))
		{
			return;
		}
		if (shops.Count == 0)
		{
			goodsRefills.Clear();
			vacantUntilDelivery.Clear();
			return;
		}
		for (int i = 0; i < shelf.DisplayedGoods; i++)
		{
			ScheduleGoodsRefill(shelf.owner.UID, 0uL);
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		RestockGoods(Time.time);
	}

	private void RestockGoods(float now)
	{
		if (lastRefillFrame == Time.frameCount)
		{
			return;
		}
		lastRefillFrame = Time.frameCount;
		double num = Time.realtimeSinceStartupAsDouble + 0.001;
		int num2 = config.liveGoodsLimit;
		foreach (CampusShelfComponent shop in shops)
		{
			num2 -= shop.LiveGoods;
		}
		HashSet<CampusShelfConfig.StockKind> unavailable = null;
		for (int i = 0; i < 2; i++)
		{
			if (!goodsRefills.TryPeek(out (ulong, ulong, float, bool) result))
			{
				break;
			}
			if (!(now >= result.Item3))
			{
				break;
			}
			StockResult stockResult = ((num2 > 0) ? Restock(result.Item1, result.Item2, result.Item4, ref unavailable) : StockResult.Unavailable);
			if (stockResult == StockResult.Unavailable)
			{
				nextStockCheck = now + 0.5f;
				break;
			}
			goodsRefills.Dequeue();
			if (stockResult == StockResult.Discarded)
			{
				vacantUntilDelivery.Add((result.Item1, result.Item2));
			}
			else
			{
				num2--;
			}
			if (Time.realtimeSinceStartupAsDouble >= num)
			{
				break;
			}
		}
	}

	private StockResult Restock(ulong source, ulong playerUID, bool initial, ref HashSet<CampusShelfConfig.StockKind> unavailable)
	{
		while (true)
		{
			CampusShelfComponent campusShelfComponent = PickShopForRefill(source, unavailable);
			if (campusShelfComponent == null)
			{
				break;
			}
			StockResult stockResult = TryStockGoods(campusShelfComponent, initial, playerUID);
			if (stockResult != StockResult.Unavailable)
			{
				return stockResult;
			}
			(unavailable ?? (unavailable = new HashSet<CampusShelfConfig.StockKind>())).Add(campusShelfComponent.StockKind);
		}
		return StockResult.Unavailable;
	}

	private int GoodsPoolId(CampusShelfConfig.StockKind kind)
	{
		return kind switch
		{
			CampusShelfConfig.StockKind.Snack => 150002, 
			CampusShelfConfig.StockKind.Fruit => 150003, 
			CampusShelfConfig.StockKind.Grill => 150004, 
			CampusShelfConfig.StockKind.Sausage => 150005, 
			CampusShelfConfig.StockKind.Baozi => 150006, 
			_ => config.goodsRandomPoolId, 
		};
	}

	private StockResult TryStockGoods(CampusShelfComponent shelf, bool initial, ulong playerUID = 0uL)
	{
		RandomPool orDefault = Tables.TbRandomPool.GetOrDefault(GoodsPoolId(shelf.StockKind));
		if (orDefault == null || orDefault.Pool.Count == 0)
		{
			return StockResult.Unavailable;
		}
		ulong cooldownPlayerUID = 0uL;
		IReadOnlyDictionary<int, float> readOnlyDictionary = (initial ? StudentItemWeights.GetCurrentMultipliers(includePrepare: true) : StudentItemWeights.GetRefillMultipliers(orDefault, playerUID, out cooldownPlayerUID));
		List<int> pool = orDefault.Pool;
		List<int> weights = orDefault.Weights;
		IReadOnlyDictionary<int, float> weightMultipliers = readOnlyDictionary;
		List<int> randomList = RandomUtil.GetRandomList(pool, weights, 1, 1, null, null, 1f, weightMultipliers);
		if (randomList.Count == 0)
		{
			return StockResult.Unavailable;
		}
		int num = randomList[0];
		RefillQuota refillQuota = (initial ? null : GetRefillQuota(num));
		if (refillQuota != null && refillQuota.Exhausted)
		{
			return StockResult.Discarded;
		}
		if (!StudentItemWeights.CanSpawnRefillItem(cooldownPlayerUID, num) || !shelf.TryStockGoods(num, displayOffsets.GetValueOrDefault(num)))
		{
			return StockResult.Unavailable;
		}
		refillQuota?.Consume();
		StudentItemWeights.OnRefillItemSpawned(cooldownPlayerUID, num);
		return StockResult.Stocked;
	}

	private CampusShelfComponent PickShopForRefill(ulong source, HashSet<CampusShelfConfig.StockKind> unavailable)
	{
		CampusShelfComponent campusShelfComponent = null;
		CampusShelfComponent campusShelfComponent2 = null;
		int num = int.MaxValue;
		int num2 = 0;
		foreach (CampusShelfComponent shop in shops)
		{
			if (!shop.HasVacantGoodsSlot || (unavailable != null && unavailable.Contains(shop.StockKind)))
			{
				continue;
			}
			if (shop.owner.UID == source)
			{
				CampusShelfConfig.StockKind stockKind = shop.StockKind;
				if (stockKind == CampusShelfConfig.StockKind.Fruit || stockKind == CampusShelfConfig.StockKind.Baozi)
				{
					return shop;
				}
				campusShelfComponent2 = shop;
			}
			else if (shop.DisplayedGoods < num)
			{
				num = shop.DisplayedGoods;
				campusShelfComponent = shop;
				num2 = 1;
			}
			else if (shop.DisplayedGoods == num && RandomUtil.Range(0, ++num2) == 0)
			{
				campusShelfComponent = shop;
			}
		}
		return campusShelfComponent ?? campusShelfComponent2;
	}

	internal int GetDeliveryScore(int unitId)
	{
		if (unitId == 6124)
		{
			return 8;
		}
		CampusGateLayoutConfig.ContrabandItem[] contrabandItems = config.contrabandItems;
		for (int i = 0; i < contrabandItems.Length; i++)
		{
			CampusGateLayoutConfig.ContrabandItem contrabandItem = contrabandItems[i];
			if (contrabandItem.unitId == unitId)
			{
				return Mathf.Max(1, contrabandItem.deliveryScore) * 3;
			}
		}
		return 3;
	}

	internal void CollectShopOccupants(Unit except)
	{
		shopOccupants.Clear();
		foreach (Unit npcCharacter in MonoSingletonT<UnitManager>.Instance.NpcCharacters)
		{
			if (npcCharacter == null || npcCharacter == except || !npcCharacter.isActived || npcCharacter.IsDead || npcCharacter.transform == null)
			{
				continue;
			}
			shopOccupants.Add(npcCharacter.Position);
			if (except != null)
			{
				StudentNPCComponent component = npcCharacter.GetComponent<StudentNPCComponent>();
				if (component != null && component.TryGetShopDestination(out var point))
				{
					shopOccupants.Add(point);
				}
			}
		}
	}

	internal float ShopClearanceSquared(Vector3 point)
	{
		float num = float.PositiveInfinity;
		foreach (Vector3 shopOccupant in shopOccupants)
		{
			float num2 = point.x - shopOccupant.x;
			float num3 = point.z - shopOccupant.z;
			num = Mathf.Min(num, num2 * num2 + num3 * num3);
		}
		return num;
	}

	internal bool TryGetShopFloorPoint(Unit student, out Vector3 point)
	{
		point = default;
		Transform shopSpawn = ShopSpawn;
		if (shopSpawn == null)
		{
			return false;
		}
		CollectShopOccupants(student);
		CampusCrosswalkComponent crossing = Crossing;
		CampusShelfComponent bagShelf = BagShelf;
		float num = -1f;
		int num2 = UnityEngine.Random.Range(0, 3);
		for (int i = 0; i < 9; i++)
		{
			int num3 = (num2 + i) % 3;
			Vector3 position = ((num3 == 0) ? new Vector3(UnityEngine.Random.Range(-1.8f, 2.25f), 0f, UnityEngine.Random.Range(0.2f, 2.45f)) : new Vector3(UnityEngine.Random.Range(5.6f, 6.6f), 0f, (num3 == 1) ? UnityEngine.Random.Range(-3f, 1.2f) : UnityEngine.Random.Range(3.3f, 5.5f)));
			if (!NavMesh.SamplePosition(shopSpawn.TransformPoint(position), out var hit, 0.35f, -1) || (crossing != null && !crossing.IsOffRoadOnSameSide(shopSpawn.position, hit.position)) || (hit.position - student.Position).sqrMagnitude < 1f || (bagShelf != null && bagShelf.NearBagPickup(hit.position)))
			{
				continue;
			}
			float num4 = ShopClearanceSquared(hit.position);
			if (!(num4 <= num))
			{
				num = num4;
				point = hit.position;
				if (num >= 1.5625f)
				{
					break;
				}
			}
		}
		return num >= 0f;
	}

	internal void CacheDestinations()
	{
		BoxCollider deliveryZone = DeliveryZone;
		if (deliveryZone != null)
		{
			for (int i = 0; i < deliveryPoints.Length; i++)
			{
				Vector3 a = new Vector3((float)(i % 5 - 2) * 0.18f, -0.5f, ((float)(i / 5) - 1.5f) * 0.22f);
				deliveryPoints[i] = deliveryZone.transform.TransformPoint(deliveryZone.center + Vector3.Scale(a, deliveryZone.size));
			}
		}
		Transform[] gateApproaches = config.gateApproaches;
		if (gateApproaches != null)
		{
			if (gatePoints?.Length != gateApproaches.Length * 5)
			{
				gatePoints = new Vector3[gateApproaches.Length * 5];
			}
			for (int j = 0; j < gatePoints.Length; j++)
			{
				gatePoints[j] = gateApproaches[j / 5].TransformPoint(Vector3.right * ((float)(j % 5 - 2) * 0.17f));
			}
		}
	}

	internal Vector3 CampusDestination(bool delivery, ulong uid, int gateOffset)
	{
		if (delivery)
		{
			return deliveryPoints[(uint)(uid % 20)];
		}
		int num = config.gateApproaches.Length;
		int num2 = (int)((ulong)((long)uid + (long)gateOffset) % (ulong)num);
		if (num2 == 0)
		{
			CampusRetractableGateComponent retractableGate = RetractableGate;
			if (retractableGate != null && retractableGate.Ready)
			{
				if (retractableGate.IsOpen)
				{
					return retractableGate.OpenPassage(uid);
				}
				if (num > 1)
				{
					num2 = 1 + (int)(uid / (ulong)num % (ulong)(num - 1));
				}
			}
		}
		return gatePoints[num2 * 5 + (int)(uid % 5)];
	}
}
