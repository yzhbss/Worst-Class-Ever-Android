using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class BroomStorageComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const int BroomUnitID = 6108;

	private bool spawnedInitialBroom;

	internal MountingPointDataNet StorageMount => new MountingPointDataNet
	{
		HaveValue = true,
		MountingUID = base.owner.UID,
		MountingPoint = EUnitPartType.Part1,
		IsKinematic = true,
		IsInteraction = true,
		LayerName = "Interaction",
		UseLocalPose = true,
		LocalScale = Vector3.one
	};

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ClassroomItem obj2 = ClassroomConfig.Active?.FindInterior(obj.transform.position);
		MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, obj2?.floorIndex ?? 0);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, 0);
		base.OnDisBindObj(obj);
	}

	internal bool TrySpawnInitialBroom()
	{
		if (!NetRuntime.IsServer || spawnedInitialBroom || !TryGetFreeSlot(out var position))
		{
			return false;
		}
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		UnitDataNet unitDataNet = instance.CreateUnitNetData(rot: base.owner.GetPartRoot(EUnitPartType.Part1).eulerAngles, id: 6108, pos: position, refAct: null, uid: 0uL, syncMsg: false);
		unitDataNet.MountingPointNet = StorageMount;
		if (instance.CreateCommonUnit(unitDataNet, isLocal: true) == null)
		{
			return false;
		}
		spawnedInitialBroom = true;
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new UnitBornMessageResponse_S2C
		{
			unitUID = unitDataNet.UID,
			netData = unitDataNet
		});
		return true;
	}

	private StudentItemComponent GetPickupItem()
	{
		Unit unit = BroomComponent.FindStoredBroom(base.owner.UID);
		if (!(unit?.model != null))
		{
			return null;
		}
		return unit.GetComponent<StudentItemComponent>();
	}

	internal bool TryGetFreeSlot(out Vector3 position)
	{
		position = default;
		if (!base.IsActive || base.owner == null || !base.owner.isActived || base.owner.IsDead)
		{
			return false;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.Part1);
		if (partRoot == null || BroomComponent.FindStoredBroom(base.owner.UID) != null)
		{
			return false;
		}
		position = partRoot.position;
		return true;
	}

	internal bool CanSelect(Unit student)
	{
		Unit unit = student?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (unit == null || unit.UnitSubType != EUnitSubType.Broom)
		{
			if (student != null && student.IsStudent && !BroomComponent.IsBlockedDuringBreak(student))
			{
				return GetPickupItem() != null;
			}
			return false;
		}
		return CanStore(student, unit);
	}

	internal bool CanStore(Unit student, Unit broom)
	{
		if (student == null || !student.isActived || student.IsDead || !student.IsStudent || student.IsStun || student.BodyActionsBlocked || student.BedBlocksItems || broom == null || broom.UnitSubType != EUnitSubType.Broom || !broom.isActived || broom.IsDead || !TryGetFreeSlot(out var _))
		{
			return false;
		}
		Collider component = base.owner.model.GetComponent<Collider>();
		if (component == null || !component.enabled)
		{
			return false;
		}
		Vector3 vector5 = component.ClosestPoint(student.Position) - student.Position;
		LevelInteractionSetting levelInteractionSetting = ConfigManager.LevelInteractionSetting;
		float num = levelInteractionSetting.GetInteractionDistance(student) + base.owner.UnitTable.ExtraInterectDistance;
		if (Mathf.Abs(vector5.y) > levelInteractionSetting.rayDistance || vector5.x * vector5.x + vector5.z * vector5.z > num * num)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = broom.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == student.UID)
		{
			return mountingPointNet.MountingPoint == EUnitPartType.StudentSnake;
		}
		return false;
	}

	internal bool TryStore(Unit student)
	{
		StudentItemUseComponent studentItemUseComponent = student?.GetComponent<StudentItemUseComponent>();
		Unit unit = studentItemUseComponent?.currentHoldUnit;
		if (!CanStore(student, unit))
		{
			return false;
		}
		unit.SetMountingPoint(StorageMount);
		studentItemUseComponent.ClearHandItem(backItem: false);
		unit.GetComponent<StudentItemComponent>().holder = null;
		return true;
	}

	public void GetInterectShow(ref List<InterectData> actions)
	{
		actions.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		Unit unit = localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		if (CanStore(localPlayer, unit))
		{
			actions.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Action_Name_ReturnItem")));
		}
		else if (unit == null || unit.UnitSubType != EUnitSubType.Broom)
		{
			GetPickupItem()?.GetInterectShow(ref actions);
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType == eCmdType.Interect1 && clickType == eClickType.Down)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && localPlayer.GetComponent<StudentItemUseComponent>()?.currentHoldUnit?.UnitSubType == EUnitSubType.Broom)
			{
				TryStore(localPlayer);
			}
			else
			{
				GetPickupItem()?.Interect(cmdType, clickType, holdTime, localPlayer);
			}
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
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
	}

	public void OnUse(bool use, bool result)
	{
	}

	public override void OnPassive()
	{
		Unit unit = BroomComponent.FindStoredBroom(base.owner.UID);
		spawnedInitialBroom = false;
		unit?.ClearMountingPos(resetScale: true, NetRuntime.IsServer);
		base.OnPassive();
	}
}
