using System.Collections.Generic;
using UnityEngine;

public sealed class CampusShelfComponent : UnitComponent
{
	private sealed class ShopSlot
	{
		public Transform anchor;

		public bool backpack;

		public Vector3 pickup;

		public Transform cabinet;

		public int reservationPenalty;

		public ulong item;

		public ulong reservedBy;

		public float refillAt;
	}

	private CampusShelfConfig config;

	private CampusGateLayoutComponent layout;

	private static readonly Dictionary<ulong, CampusShelfComponent> sourceByItem = new Dictionary<ulong, CampusShelfComponent>();

	private readonly Dictionary<ulong, ShopSlot> spawnedStock = new Dictionary<ulong, ShopSlot>();

	private readonly Dictionary<ulong, ShopSlot> shelfItems = new Dictionary<ulong, ShopSlot>();

	private readonly List<ShopSlot> shopSlots = new List<ShopSlot>();

	private int bagSlotCount;

	private float nextBagRefill = float.PositiveInfinity;

	internal CampusShelfConfig.StockKind StockKind => config.stockKind;

	internal Transform StockRoot => config?.stockRoot;

	internal int LiveGoods { get; private set; }

	internal int DisplayedGoods { get; private set; }

	internal bool HasVacantGoodsSlot
	{
		get
		{
			if (config != null && config.gameObject.activeInHierarchy)
			{
				return shopSlots.Exists(IsVacantGoodsSlot);
			}
			return false;
		}
	}

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (NetRuntime.IsServer)
			{
				return Time.time >= nextBagRefill;
			}
			return false;
		}
	}

	private static bool IsVacantGoodsSlot(ShopSlot slot)
	{
		if (!slot.backpack && slot.item == 0L)
		{
			return slot.anchor != null;
		}
		return false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = (CampusShelfConfig)obj;
	}

	public override void OnFixedUpdate(float dt)
	{
		RestockBags();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		layout?.RemoveShop(this);
		layout = null;
		bool isServer = NetRuntime.IsServer;
		foreach (ulong key in spawnedStock.Keys)
		{
			sourceByItem.Remove(key);
			if (!isServer)
			{
				continue;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(key);
			if (unitByUID != null)
			{
				unitByUID.Back();
				if (NetRuntime.IsConnected)
				{
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new UnitDestroyMessageResponse_S2C
					{
						unitUID = key
					});
				}
			}
		}
		spawnedStock.Clear();
		shelfItems.Clear();
		shopSlots.Clear();
		bagSlotCount = 0;
		nextBagRefill = float.PositiveInfinity;
		int liveGoods = (DisplayedGoods = 0);
		LiveGoods = liveGoods;
		config = null;
	}

	internal int StockShop(CampusGateLayoutComponent market, out int bags)
	{
		bags = 0;
		if (shopSlots.Count != 0 || config?.stockRoot == null || !config.gameObject.activeInHierarchy)
		{
			return 0;
		}
		if (config.backpackSlots != null)
		{
			Transform[] backpackSlots = config.backpackSlots;
			foreach (Transform anchor in backpackSlots)
			{
				AddSlot(anchor, backpack: true);
			}
		}
		bags = (bagSlotCount = shopSlots.Count);
		if (config.foodSlots != null)
		{
			Transform[] backpackSlots = config.foodSlots;
			foreach (Transform anchor2 in backpackSlots)
			{
				AddSlot(anchor2, backpack: false);
			}
		}
		if (config.fixedStockSlots != null)
		{
			CampusShelfConfig.FixedStockSlot[] fixedStockSlots = config.fixedStockSlots;
			for (int i = 0; i < fixedStockSlots.Length; i++)
			{
				CampusShelfConfig.FixedStockSlot fixedStockSlot = fixedStockSlots[i];
				AddSlot(fixedStockSlot.anchor, backpack: false);
			}
		}
		int num = shopSlots.Count - bags;
		if (num > 0)
		{
			layout = market;
		}
		return num;
	}

	internal void StockInitialBag(int index)
	{
		if (!(config == null) && index < shopSlots.Count)
		{
			ShopSlot shopSlot = shopSlots[index];
			if (shopSlot.anchor != null && !FillSlot(shopSlot, config.backpackId))
			{
				ScheduleBagRefill(shopSlot);
			}
		}
	}

	private ShopSlot AddSlot(Transform anchor, bool backpack)
	{
		if (anchor == null || shopSlots.Exists((ShopSlot slot) => slot.anchor == anchor))
		{
			return null;
		}
		ShopSlot shopSlot = new ShopSlot
		{
			anchor = anchor,
			backpack = backpack
		};
		if (backpack)
		{
			shopSlot.pickup = anchor.position + anchor.forward * 0.52f;
			shopSlot.cabinet = anchor.parent;
		}
		shopSlots.Add(shopSlot);
		return shopSlot;
	}

	internal static float ShelfExtraReach(Unit item)
	{
		MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.MountingPoint != EUnitPartType.CampusShopShelf)
		{
			return 0f;
		}
		return Mathf.Max(0f, ((MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.GetComponent<CampusShelfComponent>())?.config?.shelfExtraReach).GetValueOrDefault());
	}

	private MountingPointDataNet ShelfMount(Transform anchor, Vector3 position)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = true,
			IsKinematic = true,
			LayerName = "Interaction",
			MountingUID = base.owner.UID,
			MountingPoint = EUnitPartType.CampusShopShelf,
			UseLocalPose = true,
			LocalPosition = config.stockRoot.InverseTransformPoint(position),
			LocalRotation = (Quaternion.Inverse(config.stockRoot.rotation) * anchor.rotation).eulerAngles,
			LocalScale = Vector3.one
		};
	}

	internal bool TryStockGoods(int id, Vector3 offset)
	{
		ShopSlot shopSlot = null;
		int num = 0;
		foreach (ShopSlot shopSlot2 in shopSlots)
		{
			if (IsVacantGoodsSlot(shopSlot2) && RandomUtil.Range(0, ++num) == 0)
			{
				shopSlot = shopSlot2;
			}
		}
		if (shopSlot != null)
		{
			return FillSlot(shopSlot, id, offset);
		}
		return false;
	}

	private bool FillSlot(ShopSlot slot, int id, Vector3 offset = default(Vector3))
	{
		Vector3 position = slot.anchor.position + slot.anchor.rotation * offset;
		Unit unit = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(id, position, slot.anchor.eulerAngles, delegate(ref UnitDataNet data)
		{
			data.MountingPointNet = ShelfMount(slot.anchor, position);
		});
		if (unit == null)
		{
			return false;
		}
		slot.item = unit.UID;
		shelfItems.Add(unit.UID, slot);
		spawnedStock.Add(unit.UID, slot);
		sourceByItem.Add(unit.UID, this);
		if (!slot.backpack)
		{
			LiveGoods++;
			DisplayedGoods++;
		}
		return true;
	}

	private void ScheduleBagRefill(ShopSlot slot)
	{
		SetReservation(slot, 0uL);
		slot.item = 0uL;
		slot.refillAt = Time.time + Mathf.Max(0.1f, config.restockSeconds);
		nextBagRefill = Mathf.Min(nextBagRefill, slot.refillAt);
	}

	internal void ReleaseShelfItem(ulong uid, ulong pickupParentUID = 0uL)
	{
		if (!shelfItems.TryGetValue(uid, out var value))
		{
			return;
		}
		shelfItems.Remove(uid);
		if (value.backpack)
		{
			ScheduleBagRefill(value);
			return;
		}
		value.item = 0uL;
		DisplayedGoods--;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pickupParentUID);
		if (unitByUID != null && unitByUID.UnitSubType == EUnitSubType.Backpack)
		{
			unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(unitByUID.GetData<RoleData>().NetData.MountingPointNet.MountingUID);
		}
		layout?.ScheduleGoodsRefill(base.owner.UID, (unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent) ? unitByUID.UID : 0);
	}

	internal static void ForgetSpawnedItem(ulong uid)
	{
		if (sourceByItem.Remove(uid, out var value))
		{
			if (value.spawnedStock.Remove(uid, out var value2) && !value2.backpack)
			{
				value.LiveGoods--;
			}
			value.ReleaseShelfItem(uid, 0uL);
		}
	}

	private void RestockBags()
	{
		nextBagRefill = float.PositiveInfinity;
		foreach (ShopSlot shopSlot in shopSlots)
		{
			if (!shopSlot.backpack || shopSlot.item != 0L || shopSlot.refillAt == 0f)
			{
				continue;
			}
			if (Time.time < shopSlot.refillAt)
			{
				nextBagRefill = Mathf.Min(nextBagRefill, shopSlot.refillAt);
				continue;
			}
			shopSlot.refillAt = 0f;
			if (shopSlot.anchor != null && !FillSlot(shopSlot, config.backpackId))
			{
				ScheduleBagRefill(shopSlot);
			}
		}
	}

	private void SetReservation(ShopSlot slot, ulong npc)
	{
		if (slot.reservedBy == npc)
		{
			return;
		}
		int num = ((npc != 0L) ? 1 : (-1));
		slot.reservedBy = npc;
		for (int i = 0; i < bagSlotCount; i++)
		{
			ShopSlot shopSlot = shopSlots[i];
			if (shopSlot != slot && (object)shopSlot.cabinet == slot.cabinet)
			{
				shopSlot.reservationPenalty += num * (((shopSlot.pickup - slot.pickup).sqrMagnitude < 1f) ? 11 : 5);
			}
		}
	}

	internal bool NearBagPickup(Vector3 position)
	{
		for (int i = 0; i < bagSlotCount; i++)
		{
			ShopSlot shopSlot = shopSlots[i];
			Vector3 vector = shopSlot.pickup - position;
			if (vector.x * vector.x + vector.z * vector.z < 1.1024998f && shopSlot.anchor != null)
			{
				return true;
			}
		}
		return false;
	}

	internal ulong ReserveShopBag(Unit npc)
	{
		ShopSlot shopSlot = null;
		float num = float.PositiveInfinity;
		Vector3 position = npc.Position;
		for (int i = 0; i < bagSlotCount; i++)
		{
			ShopSlot shopSlot2 = shopSlots[i];
			if (shopSlot2.item != 0L && shopSlot2.reservedBy == 0L && !(shopSlot2.anchor == null))
			{
				float num2 = Vector3.Distance(position, shopSlot2.pickup) + (float)shopSlot2.reservationPenalty * 0.5f;
				if (num2 < num)
				{
					num = num2;
					shopSlot = shopSlot2;
				}
			}
		}
		if (shopSlot == null)
		{
			return 0uL;
		}
		SetReservation(shopSlot, npc.UID);
		return shopSlot.item;
	}

	internal bool TryGetBagApproach(ulong bag, ulong npc, float npcGroundHeight, out Vector3 point)
	{
		point = default;
		if (!shelfItems.TryGetValue(bag, out var value) || value.reservedBy != npc || value.anchor == null)
		{
			return false;
		}
		point = value.pickup;
		point.y = npcGroundHeight;
		return true;
	}

	internal void ReleaseReservation(ulong bag, ulong npc)
	{
		if (shelfItems.TryGetValue(bag, out var value) && value.reservedBy == npc)
		{
			SetReservation(value, 0uL);
		}
	}
}
