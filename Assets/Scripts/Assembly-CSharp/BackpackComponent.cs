using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using cfg;

public sealed class BackpackComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private static readonly int DropSurfaceMask = LayerMask.GetMask("Ground", "Default", "Obstacle", "BlackGround");

	private static readonly int DropBlockerMask = DropSurfaceMask | LayerMask.GetMask("Wall", "Door", "NoClimbObstacle");

	private static readonly Vector3[] DropOffsets = new Vector3[5]
	{
		new Vector3(0f, 0f, 0.65f),
		new Vector3(0.6f, 0f, 0f),
		new Vector3(-0.6f, 0f, 0f),
		new Vector3(0f, 0f, -0.6f),
		Vector3.zero
	};

	private static readonly int SelfVisualLayer = LayerMask.NameToLayer("PlayerSelf");

	private BackpackSettings settings;

	private BackpackConfig visuals;

	private CampusGateLayoutComponent campus;

	private Unit skinWearer;

	private Transform boundSkeleton;

	internal const string FullTip = "Backpack_OtherFull";

	internal const string PickupFullTip = "Backpack_Full";

	private Collider bagCollider;

	private ulong heldItemUID;

	private ulong wearerUID;

	private float elapsed;

	private static bool InsertIntoOtherBackpacksEnabled => false;

	public int Capacity
	{
		get
		{
			if (!(settings == null))
			{
				return Mathf.Max(1, settings.capacity);
			}
			return 0;
		}
	}

	private IReadOnlyList<Unit> Contents => MonoSingletonT<UnitManager>.Instance.GetMountedUnits(base.owner.UID);

	public int Count => Contents.Count;

	internal Unit LatestItem
	{
		get
		{
			if (Count != 0)
			{
				return Contents[Count - 1];
			}
			return null;
		}
	}

	internal float WornExtraReach
	{
		get
		{
			if (!(settings != null) || !IsWorn)
			{
				return 0f;
			}
			return Mathf.Max(0f, settings.wornExtraReach);
		}
	}

	internal bool IsWorn => base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingPoint == EUnitPartType.BackpackWear;

	public ulong GetItemUID(int index)
	{
		return Contents[index].UID;
	}

	internal static bool UsesQuickSlots(Unit player)
	{
		if (player != null && player.isPlayer && player.IsStudent)
		{
			return (player.LastArrivedFloor ?? (MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.currentFloor : 0)) == 15;
		}
		return false;
	}

	internal static bool IsSlotMouthItem(Unit item)
	{
		if (item == null)
		{
			return false;
		}
		return item.UnitSubType == EUnitSubType.Taser;
	}

	internal static bool CanOccupyQuickSlot(Unit item)
	{
		if (!IsSlotMouthItem(item) && item.UnitSubType != EUnitSubType.Food)
		{
			Item orDefault = Tables.TbItem.GetOrDefault(item.ID);
			if (orDefault == null)
			{
				return false;
			}
			return orDefault.CanStoreInBackpack == true;
		}
		return true;
	}

	internal static bool IsUsablePeel(Unit item)
	{
		if (item == null)
		{
			return false;
		}
		return item.GetComponent<ThrowablePeelFoodComponent>()?.State == PeelFoodState.HeldPeel;
	}

	private static bool IsFinishedCampusFood(Unit item)
	{
		int? num = item.GetData<RoleData>()?.NetData.FoodBitesTaken;
		if (!num.HasValue || num.GetValueOrDefault() <= 0 || CampusGateLayoutComponent.ActiveLayout == null)
		{
			return false;
		}
		ItemData data = item.GetData<ItemData>();
		if (data != null && data.CurrentDurability <= 0f)
		{
			return !IsUsablePeel(item);
		}
		return false;
	}

	private static bool IsQuickSlotItem(Unit item)
	{
		if (item != null && item.isActived && !item.IsDead && !item.backNextFrame)
		{
			return !IsFinishedCampusFood(item);
		}
		return false;
	}

	internal static bool CanStoreItem(Unit player, Unit item)
	{
		if (item != null && !IsFinishedCampusFood(item))
		{
			if (!UsesQuickSlots(player))
			{
				Item orDefault = Tables.TbItem.GetOrDefault(item.ID);
				if (orDefault == null)
				{
					return false;
				}
				return orDefault.CanStoreInBackpack == true;
			}
			return CanOccupyQuickSlot(item);
		}
		return false;
	}

	internal static Unit GetEquippedMouthSlot(Unit player)
	{
		if (!UsesQuickSlots(player))
		{
			return null;
		}
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(player.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			if (IsEquippedMouthSlot(mountedUnits[i]) && FindWorn(player) != null)
			{
				return mountedUnits[i];
			}
		}
		return null;
	}

	private static bool IsEquippedMouthSlot(Unit item)
	{
		if (!IsSlotMouthItem(item))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue)
		{
			return mountingPointNet.MountingPoint == EUnitPartType.Mouth;
		}
		return false;
	}

	internal Unit[] GetQuickSlots(Unit wearer, Unit[] buffer = null)
	{
		int capacity = Capacity;
		if (buffer == null || buffer.Length != capacity)
		{
			buffer = new Unit[capacity];
		}
		else
		{
			Array.Clear(buffer, 0, capacity);
		}
		return ComposeQuickSlots(buffer, MonoSingletonT<UnitManager>.Instance.GetMountedUnits(wearer.UID), Contents);
	}

	private static Unit[] ComposeQuickSlots(Unit[] slots, IReadOnlyList<Unit> mounted, IReadOnlyList<Unit> contents)
	{
		Unit unit = null;
		for (int i = 0; i < mounted.Count; i++)
		{
			Unit unit2 = mounted[i];
			if (IsQuickSlotItem(unit2))
			{
				MountingPointDataNet mountingPointNet = unit2.GetData<RoleData>().NetData.MountingPointNet;
				bool flag = IsEquippedMouthSlot(unit2);
				if (flag)
				{
					unit = unit2;
				}
				EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
				if (((mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.StudentSnake) | flag) && mountingPointNet.BackpackOrder != 0 && mountingPointNet.BackpackOrder <= slots.Length)
				{
					slots[mountingPointNet.BackpackOrder - 1] = unit2;
				}
			}
		}
		for (int j = 0; j < contents.Count; j++)
		{
			Unit unit3 = contents[j];
			if (IsQuickSlotItem(unit3))
			{
				uint backpackOrder = unit3.GetData<RoleData>().NetData.MountingPointNet.BackpackOrder;
				if (backpackOrder != 0 && backpackOrder <= slots.Length && slots[backpackOrder - 1] == null)
				{
					slots[backpackOrder - 1] = unit3;
				}
			}
		}
		for (int k = 0; k < contents.Count; k++)
		{
			Unit unit4 = contents[k];
			if (IsQuickSlotItem(unit4) && Array.IndexOf(slots, unit4) < 0)
			{
				int num = Array.IndexOf(slots, null);
				if (num < 0)
				{
					break;
				}
				slots[num] = unit4;
			}
		}
		if (unit != null && Array.IndexOf(slots, unit) < 0)
		{
			int num2 = Array.IndexOf(slots, null);
			if (num2 >= 0)
			{
				slots[num2] = unit;
			}
		}
		return slots;
	}

	private uint GetStorageOrder(Unit item)
	{
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
		if (UsesQuickSlots(unitByUID))
		{
			Unit[] quickSlots = GetQuickSlots(unitByUID);
			int num = Array.IndexOf(quickSlots, item);
			return (uint)(((num >= 0) ? num : Array.IndexOf(quickSlots, null)) + 1);
		}
		if (Count >= Capacity)
		{
			return 0u;
		}
		return (LatestItem?.GetData<RoleData>().NetData.MountingPointNet.BackpackOrder ?? 0) + 1;
	}

	internal static bool TryGetPickupOrder(Unit player, Unit item, out uint order)
	{
		order = 0u;
		if (UsesQuickSlots(player) && CanOccupyQuickSlot(item))
		{
			BackpackComponent backpackComponent = FindWorn(player);
			if (backpackComponent != null)
			{
				order = backpackComponent.GetStorageOrder(item);
				return order != 0;
			}
		}
		return true;
	}

	internal bool HasRoomFor(Unit item)
	{
		return GetStorageOrder(item) != 0;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		visuals = obj.GetComponent<BackpackConfig>();
		settings = visuals?.settings;
		campus = CampusGateLayoutComponent.ActiveLayout;
		campus?.FitBag(visuals);
		base.owner.ModelOrMountChanged += OnBagMountChanged;
		bagCollider = obj.GetComponent<Collider>();
		NotifyWearer();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.owner.ModelOrMountChanged -= OnBagMountChanged;
		SetSkinWearer(null);
		campus?.ReleaseBag(visuals);
		campus = null;
		visuals = null;
		StopInsert();
		settings = null;
		bagCollider = null;
		NotifyWearer();
	}

	private void NotifyWearer()
	{
		if (base.owner.isActived)
		{
			MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.MountingPoint == EUnitPartType.BackpackWear)
			{
				MonoSingletonT<UnitManager>.Instance.NotifyMountedItemChanged(mountingPointNet.MountingUID);
			}
		}
	}

	private void OnBagMountChanged(Unit bag)
	{
		MountingPointDataNet mountingPointNet = bag.GetData<RoleData>().NetData.MountingPointNet;
		SetSkinWearer((mountingPointNet.MountingPoint == EUnitPartType.BackpackWear) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID) : null);
	}

	private void SetSkinWearer(Unit wearer)
	{
		if (skinWearer != wearer)
		{
			if (skinWearer != null)
			{
				skinWearer.ModelOrMountChanged -= RefreshSkin;
				skinWearer.GetComponent<PlayerInvisibilityComponent>()?.SetBackpack(visuals, attached: false);
				skinWearer.SetLocalBodyAttachment(visuals?.wornModel, attached: false);
			}
			skinWearer = wearer;
			FlaslightComponent.OnBackpackWearerChanged(base.owner.model, wearer);
			if (wearer != null)
			{
				wearer.ModelOrMountChanged += RefreshSkin;
			}
		}
		RefreshSkin(wearer);
	}

	internal void RefreshVisualLayers()
	{
		if (!(visuals == null) && !(visuals.wornModel == null) && !(visuals.looseModel == null))
		{
			bool flag = skinWearer?.isLocalPlayer ?? false;
			int layer = (flag ? SelfVisualLayer : visuals.gameObject.layer);
			visuals.wornModel.gameObject.layer = layer;
			visuals.looseModel.gameObject.layer = layer;
			visuals.looseModel.shadowCastingMode = ((!flag) ? ShadowCastingMode.On : ShadowCastingMode.ShadowsOnly);
			skinWearer?.SetLocalBodyAttachment(visuals.wornModel, flag);
			skinWearer?.GetComponent<PlayerInvisibilityComponent>()?.SetBackpack(visuals, attached: true);
		}
	}

	private void RefreshSkin(Unit wearer)
	{
		if (visuals == null || visuals.wornModel == null || visuals.looseModel == null)
		{
			return;
		}
		RefreshVisualLayers();
		Transform transform = wearer?.GetPartRoot(EUnitPartType.BackpackWear);
		while (transform != null && transform.name != visuals.skeletonRoot)
		{
			transform = transform.parent;
		}
		if (transform == boundSkeleton && (transform != null || !visuals.wornModel.enabled))
		{
			return;
		}
		Transform[] array = Array.Empty<Transform>();
		if (transform != null)
		{
			array = new Transform[visuals.bonePaths.Length];
			for (int i = 0; i < array.Length; i++)
			{
				string text = visuals.bonePaths[i];
				array[i] = (string.IsNullOrEmpty(text) ? transform : transform.Find(text));
				if (!(array[i] != null))
				{
					transform = null;
					array = Array.Empty<Transform>();
					break;
				}
			}
		}
		boundSkeleton = transform;
		visuals.wornModel.bones = array;
		visuals.wornModel.enabled = transform != null;
		visuals.looseModel.enabled = transform == null;
	}

	public static BackpackComponent FindWorn(Unit player)
	{
		if (player == null)
		{
			return null;
		}
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(player.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			if (mountedUnits[i].UnitSubType == EUnitSubType.Backpack)
			{
				return mountedUnits[i].GetComponent<BackpackComponent>();
			}
		}
		return null;
	}

	private static bool CanAct(Unit player)
	{
		if (player != null && player.isActived && player.IsStudent && !player.IsDead && !player.IsStun && !player.BodyActionsBlocked)
		{
			return !player.BedBlocksItems;
		}
		return false;
	}

	internal bool CanEquip(Unit player)
	{
		if (!CanAct(player) || settings == null || base.owner.model == null || FindWorn(player) != null || (base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID != 0L && base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingPoint != EUnitPartType.CampusShopShelf) || !SeatInteractionUtility.CanInteract(player, base.owner))
		{
			return false;
		}
		return InReach(player);
	}

	private bool InReach(Unit player)
	{
		if (bagCollider == null || !bagCollider.enabled)
		{
			return false;
		}
		Vector3 vector5 = bagCollider.ClosestPoint(player.Position) - player.Position;
		LevelInteractionSetting levelInteractionSetting = ConfigManager.LevelInteractionSetting;
		float num = levelInteractionSetting.GetInteractionDistance(player) + base.owner.UnitTable.ExtraInterectDistance + CampusShelfComponent.ShelfExtraReach(base.owner) + WornExtraReach;
		if (TargetManager.UsesPlaygroundPickupReach(player) && TargetManager.IsLoosePickup(base.owner))
		{
			num += 0.8f;
		}
		if (Mathf.Abs(vector5.y) <= levelInteractionSetting.rayDistance)
		{
			return vector5.x * vector5.x + vector5.z * vector5.z <= num * num;
		}
		return false;
	}

	private MountingPointDataNet WearMount(Unit player)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			MountingUID = player.UID,
			MountingPoint = EUnitPartType.BackpackWear,
			IsKinematic = true,
			IsTrigger = true,
			IsInteraction = true,
			LayerName = "Interaction",
			UseLocalPose = true,
			LocalPosition = settings.wornPosition,
			LocalRotation = settings.wornRotation,
			LocalScale = Vector3.one
		};
	}

	private bool CheckWearCapacity(Unit player)
	{
		if (!UsesQuickSlots(player))
		{
			return true;
		}
		int num = Count;
		foreach (Unit mountedUnit in MonoSingletonT<UnitManager>.Instance.GetMountedUnits(player.UID))
		{
			if (!IsQuickSlotItem(mountedUnit))
			{
				continue;
			}
			MountingPointDataNet mountingPointNet = mountedUnit.GetData<RoleData>().NetData.MountingPointNet;
			if (!IsEquippedMouthSlot(mountedUnit))
			{
				EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
				if ((mountingPoint != EUnitPartType.HandPosition && mountingPoint != EUnitPartType.StudentSnake) || !CanOccupyQuickSlot(mountedUnit))
				{
					continue;
				}
			}
			num++;
		}
		if (num <= Capacity)
		{
			return true;
		}
		if (player.isLocalPlayer)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Backpack_Full");
		}
		else
		{
			MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(player, "Backpack_Full");
		}
		return false;
	}

	internal bool TryEquip(Unit student)
	{
		if (!CanEquip(student) || !CheckWearCapacity(student))
		{
			return false;
		}
		base.owner.SetMountingPoint(WearMount(student));
		ReserveCarriedItemSlot(student);
		if (student.isLocalPlayer && CampusAudioLoop.AtCampus(student))
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChagangBackpackPickup_sfx);
		}
		return true;
	}

	private void ReserveCarriedItemSlot(Unit player)
	{
		if (!UsesQuickSlots(player))
		{
			return;
		}
		Unit unit = player.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		Unit equippedMouthSlot = GetEquippedMouthSlot(player);
		if (equippedMouthSlot != null && unit != null && CanStore(player, equippedMouthSlot))
		{
			equippedMouthSlot.SetMountingPoint(StorageMount(equippedMouthSlot));
		}
		if (unit == null)
		{
			unit = equippedMouthSlot;
		}
		if (!CanReceiveItem(player, unit))
		{
			return;
		}
		MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != player.UID || mountingPointNet.BackpackOrder != 0)
		{
			return;
		}
		if (mountingPointNet.MountingPoint == EUnitPartType.Mouth)
		{
			if (TryGetMouthSlotMount(player, unit, out var mount))
			{
				unit.SetMountingPoint(mount);
			}
			return;
		}
		EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
		if (mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.StudentSnake)
		{
			mountingPointNet.BackpackOrder = GetStorageOrder(unit);
			if (mountingPointNet.BackpackOrder != 0)
			{
				unit.SetMountingPoint(mountingPointNet);
			}
		}
	}

	internal bool CanWearMount(Unit player, MountingPointDataNet mount)
	{
		if (CanEquip(player) && WearMount(player).Matches(mount))
		{
			return CheckWearCapacity(player);
		}
		return false;
	}

	internal bool TryDrop(Unit player)
	{
		if (!TryGetDropMount(player, out var dropMount, stowMouthSlot: true))
		{
			return false;
		}
		Unit equippedMouthSlot = GetEquippedMouthSlot(player);
		equippedMouthSlot?.SetMountingPoint(StorageMount(equippedMouthSlot));
		base.owner.SetMountingPoint(dropMount);
		if (player.isLocalPlayer && CampusAudioLoop.AtCampus(player))
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChagangBackpackDrop_sfx);
		}
		return true;
	}

	internal bool CanDrop(Unit player)
	{
		if (CanAct(player) && player.transform != null && IsWorn && base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID == player.UID && !HasOtherHeldItem(player, null) && bagCollider is BoxCollider)
		{
			Unit equippedMouthSlot = GetEquippedMouthSlot(player);
			if (equippedMouthSlot != null)
			{
				return CanStore(player, equippedMouthSlot);
			}
			return true;
		}
		return false;
	}

	internal bool TryGetDropMount(Unit player, out MountingPointDataNet dropMount, bool stowMouthSlot = false)
	{
		dropMount = default;
		if (!CanDrop(player) || (!stowMouthSlot && GetEquippedMouthSlot(player) != null))
		{
			return false;
		}
		return TryFindDropMount(player.Position, player.Rotation.y, (BoxCollider)bagCollider, out dropMount);
	}

	internal static void DropOnCampusLeave(Unit player)
	{
		if (!NetRuntime.IsServer || !player.IsStudent || !CampusAudioLoop.AtCampus(player))
		{
			return;
		}
		BackpackComponent backpackComponent = FindWorn(player);
		if (backpackComponent != null && backpackComponent.owner.isActived && !backpackComponent.owner.IsDead && !backpackComponent.owner.backNextFrame)
		{
			MountingPointDataNet mountingPointNet = backpackComponent.owner.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingPoint == EUnitPartType.BackpackWear && mountingPointNet.MountingUID == player.UID)
			{
				backpackComponent.owner.SetMountingPoint(backpackComponent.GetCampusLeaveMount(player));
			}
		}
	}

	private MountingPointDataNet GetCampusLeaveMount(Unit player)
	{
		BoxCollider boxCollider = bagCollider as BoxCollider;
		float y = player.Rotation.y;
		if (boxCollider != null && player.transform != null && TryFindDropMount(player.Position, y, boxCollider, out var dropMount))
		{
			return dropMount;
		}
		CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
		Transform transform = activeLayout?.ShopSpawn;
		if (boxCollider != null && transform != null)
		{
			if (activeLayout.TryGetShopFloorPoint(player, out var point) && TryFindDropMount(point, y, boxCollider, out dropMount))
			{
				return dropMount;
			}
			if (TryFindDropMount(transform.position, y, boxCollider, out dropMount))
			{
				return dropMount;
			}
		}
		Vector3 obj = ((transform != null) ? (transform.position + Vector3.up * 0.05f) : player.Position);
		float num = ((boxCollider != null) ? (boxCollider.size.y * 0.5f - boxCollider.center.y) : 0.2f);
		return GroundMount(obj + Vector3.up * (num + 0.02f), new Vector3(0f, y, 0f));
	}

	private static bool TryFindDropMount(Vector3 feet, float heading, BoxCollider box, out MountingPointDataNet dropMount)
	{
		dropMount = default;
		Vector3 vector5 = new Vector3(0f, heading, 0f);
		Quaternion quaternion = Quaternion.Euler(vector5);
		Vector3 halfExtents = box.size * 0.5f;
		Vector3 vector6 = feet + Vector3.up * 0.32f;
		Vector3[] dropOffsets = DropOffsets;
		foreach (Vector3 vector7 in dropOffsets)
		{
			Vector3 vector8 = quaternion * vector7;
			Vector3 vector9 = feet + vector8;
			if ((!(vector7 != Vector3.zero) || !Physics.Linecast(vector6, vector6 + vector8, DropBlockerMask, QueryTriggerInteraction.Ignore)) && Physics.Raycast(vector9 + Vector3.up * 0.55f, Vector3.down, out var hitInfo, 2f, DropSurfaceMask, QueryTriggerInteraction.Ignore) && !(hitInfo.normal.y <= 0.5f))
			{
				Vector3 vector10 = hitInfo.point + Vector3.up * (halfExtents.y + 0.02f);
				if (!Physics.CheckBox(vector10, halfExtents, quaternion, DropBlockerMask, QueryTriggerInteraction.Ignore))
				{
					dropMount = GroundMount(vector10 - quaternion * box.center, vector5);
					return true;
				}
			}
		}
		return false;
	}

	private static MountingPointDataNet GroundMount(Vector3 position, Vector3 yaw)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			MountingPoint = EUnitPartType.None,
			IsInteraction = true,
			IsKinematic = true,
			LayerName = "Interaction",
			UseLocalPose = true,
			LocalPosition = position,
			LocalRotation = yaw,
			LocalScale = Vector3.one
		};
	}

	internal bool CanStore(Unit player, Unit item)
	{
		if (CanReceive(player, item))
		{
			return HasRoomFor(item);
		}
		return false;
	}

	internal bool CanPickUpIntoBag(Unit player, Unit item)
	{
		if (!UsesQuickSlots(player) || !CanReceiveItem(player, item))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.MountingPoint == EUnitPartType.BackpackWear && mountingPointNet.MountingUID == player.UID)
		{
			if (IsSlotMouthItem(item))
			{
				TaserComponent component = item.GetComponent<TaserComponent>();
				if (component == null || !component.CanReturnToBackpack)
				{
					goto IL_007a;
				}
			}
			if (HasRoomFor(item))
			{
				return item.GetComponent<StudentItemComponent>()?.CanPickUpIntoBackpack(player) ?? false;
			}
		}
		goto IL_007a;
		IL_007a:
		return false;
	}

	private bool CanReceiveItem(Unit player, Unit item)
	{
		if (CanAct(player) && item != null && item.isActived && !item.IsDead && !item.backNextFrame && settings != null && CanStoreItem(player, item))
		{
			return base.owner.GetPartRoot(EUnitPartType.BackpackContents) != null;
		}
		return false;
	}

	private bool CanReceive(Unit player, Unit item)
	{
		if (!CanReceiveItem(player, item))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.MountingPoint != EUnitPartType.BackpackWear || mountingPointNet.MountingUID == 0L)
		{
			return false;
		}
		if (mountingPointNet.MountingUID != player.UID)
		{
			if (!InsertIntoOtherBackpacksEnabled)
			{
				return false;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
			if (unitByUID == null || !unitByUID.isActived || !unitByUID.IsStudent || unitByUID.IsDead || !InReach(player) || !SeatInteractionUtility.CanInteract(player, base.owner))
			{
				return false;
			}
		}
		MountingPointDataNet mountingPointNet2 = item.GetData<RoleData>().NetData.MountingPointNet;
		if (IsSlotMouthItem(item))
		{
			if (UsesQuickSlots(player) && mountingPointNet.MountingUID == player.UID && mountingPointNet2.MountingUID == player.UID && IsEquippedMouthSlot(item))
			{
				return item.GetComponent<TaserComponent>()?.CanReturnToBackpack ?? false;
			}
			return false;
		}
		if (mountingPointNet2.HaveValue && mountingPointNet2.MountingUID == player.UID)
		{
			EUnitPartType mountingPoint = mountingPointNet2.MountingPoint;
			if (mountingPoint != EUnitPartType.HandPosition && mountingPoint != EUnitPartType.StudentSnake)
			{
				if (item.UnitSubType == EUnitSubType.Pen)
				{
					return mountingPointNet2.MountingPoint == EUnitPartType.PlayerAnim_Pen;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal MountingPointDataNet StorageMount(Unit item)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			MountingUID = base.owner.UID,
			MountingPoint = EUnitPartType.BackpackContents,
			IsKinematic = true,
			IsTrigger = true,
			LayerName = "IngorePhysics",
			UseLocalPose = true,
			LocalScale = Vector3.one,
			BackpackOrder = GetStorageOrder(item),
			SourceDrawerUID = item.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID
		};
	}

	internal bool CanWithdraw(Unit player, Unit item)
	{
		if (!CanAct(player) || !IsWorn || base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID != player.UID || item == null || item.IsDead || item.backNextFrame || (!UsesQuickSlots(player) && (item != LatestItem || IsSlotMouthItem(item))) || !SeatInteractionUtility.CanInteract(player, item))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.MountingUID == base.owner.UID && mountingPointNet.MountingPoint == EUnitPartType.BackpackContents && !HasOtherHeldItem(player, item))
		{
			return GetEquippedMouthSlot(player) == null;
		}
		return false;
	}

	internal bool TryGetMouthSlotMount(Unit player, Unit item, out MountingPointDataNet mount)
	{
		mount = default;
		if (UsesQuickSlots(player) && IsSlotMouthItem(item) && !HasOtherHeldItem(player, item))
		{
			MouthItemUseComponent component = player.GetComponent<MouthItemUseComponent>();
			if (component != null && !component.BalloonAvailable)
			{
				MountingPointDataNet mountingPointNet = item.GetData<RoleData>().NetData.MountingPointNet;
				if ((!mountingPointNet.HaveValue || mountingPointNet.MountingUID != player.UID || mountingPointNet.MountingPoint != EUnitPartType.Mouth || !CanReceiveItem(player, item)) && !CanWithdraw(player, item) && !CanPickUpIntoBag(player, item))
				{
					return false;
				}
				uint storageOrder = GetStorageOrder(item);
				if (storageOrder != 0)
				{
					TaserComponent component2 = item.GetComponent<TaserComponent>();
					if (component2 != null && component2.CanReturnToBackpack)
					{
						mount = component.CreateMouthMount(item, storageOrder);
						return component2.CanChangeMount(player, mount);
					}
				}
				return false;
			}
		}
		return false;
	}

	internal static bool HasOtherHeldItem(Unit player, Unit item)
	{
		foreach (Unit mountedUnit in MonoSingletonT<UnitManager>.Instance.GetMountedUnits(player.UID))
		{
			if (mountedUnit != item && mountedUnit.GetComponent<StudentItemComponent>() != null)
			{
				EUnitPartType mountingPoint = mountedUnit.GetData<RoleData>().NetData.MountingPointNet.MountingPoint;
				if (mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.HandPosition_L || mountingPoint == EUnitPartType.StudentSnake || mountingPoint == EUnitPartType.PlayerAnim_Pen)
				{
					return true;
				}
			}
		}
		return false;
	}

	private Unit HeldForInsert(Unit player)
	{
		if (!InsertIntoOtherBackpacksEnabled)
		{
			return null;
		}
		if (!IsWorn || base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID == player?.UID)
		{
			return null;
		}
		StudentItemUseComponent studentItemUseComponent = player?.GetComponent<StudentItemUseComponent>();
		if (studentItemUseComponent == null || !studentItemUseComponent.CanStoreHeldItem || !CanReceive(player, studentItemUseComponent.currentHoldUnit))
		{
			return null;
		}
		return studentItemUseComponent.currentHoldUnit;
	}

	internal bool CanSelect(Unit player)
	{
		if (!IsWorn)
		{
			return CanEquip(player);
		}
		return HeldForInsert(player) != null;
	}

	public void GetInterectShow(ref List<InterectData> actions)
	{
		actions.Clear();
		if (HeldForInsert(MonoSingletonT<UnitManager>.Instance.localPlayer) != null)
		{
			actions.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Backpack_InsertOther")));
		}
		else if (CanEquip(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			actions.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Backpack_Equip")));
		}
	}

	public void Interect(eCmdType cmd, eClickType click, float holdTime)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (cmd != eCmdType.Interect1 || click != eClickType.Down)
		{
			return;
		}
		if (!IsWorn)
		{
			TryEquip(localPlayer);
			return;
		}
		Unit unit = HeldForInsert(localPlayer);
		if (unit != null)
		{
			if (!HasRoomFor(unit))
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Backpack_OtherFull");
				return;
			}
			heldItemUID = unit.UID;
			wearerUID = base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID;
			elapsed = 0f;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
		}
	}

	public override void OnUpdate(float dt)
	{
		if (heldItemUID == 0L)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		Unit unit = HeldForInsert(localPlayer);
		if (unit == null || unit.UID != heldItemUID || base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID != wearerUID || !MonoSingletonT<InputManager>.Instance.IsUseActionPressed(eCmdType.Interect1) || MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var _) != base.owner)
		{
			StopInsert();
			return;
		}
		if (!HasRoomFor(unit))
		{
			StopInsert();
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Backpack_OtherFull");
			return;
		}
		elapsed += dt;
		float num = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, settings.insertSeconds));
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, num);
		if (!(num < 1f))
		{
			StopInsert();
			unit.SetMountingPoint(StorageMount(unit));
			localPlayer.GetComponent<StudentItemUseComponent>().ClearHandItem(backItem: false);
		}
	}

	private void StopInsert()
	{
		if (heldItemUID != 0L)
		{
			heldItemUID = (wearerUID = 0uL);
			elapsed = 0f;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
		{
			Target = base.owner
		}).Forget();
	}

	public void OnDisSelect()
	{
		StopInsert();
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnActive()
	{
		MsgCenter.Register<ulong, bool>(2017, OnPlayerRemoved);
	}

	private void OnPlayerRemoved(ulong uid, bool student)
	{
		if (base.owner.GetData<RoleData>().NetData.MountingPointNet.MountingUID == uid)
		{
			base.owner.ClearMountingPos(resetScale: true, NetRuntime.IsServer);
		}
	}

	public override void OnPassive()
	{
		StopInsert();
		MsgCenter.UnRegister(2017, this);
		IReadOnlyList<Unit> contents = Contents;
		for (int num = contents.Count - 1; num >= 0; num--)
		{
			contents[num].ClearMountingPos(resetScale: true, NetRuntime.IsServer);
		}
		settings = null;
	}
}
