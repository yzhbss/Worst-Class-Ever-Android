using UnityEngine;

public static class SeatInteractionUtility
{
	private const float PenPositionTolerance = 0.15f;

	public static PenComponent GetUsablePen(Unit player, TableConfig table)
	{
		if (player == null || table == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return null;
		}
		if (player.UnitSubType == EUnitSubType.Student_NPC && !table.IsExamDesk)
		{
			PenComponent penComponent = ((table.penObject == null) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(table.penObject.UID)?.GetComponent<PenComponent>());
			if (penComponent == null || (!penComponent.IsHeldBy(player) && !penComponent.CanBeHeldBy(player)))
			{
				return null;
			}
			return penComponent;
		}
		if (!table.TryGetPenPosition(out var position))
		{
			return null;
		}
		PenComponent result = null;
		float num = 0.0225f;
		foreach (Unit pen in MonoSingletonT<UnitManager>.Instance.Pens)
		{
			if (pen == null || !pen.isActived || pen.IsDead || pen.transform == null || pen.UnitSubType != EUnitSubType.Pen)
			{
				continue;
			}
			PenComponent component = pen.GetComponent<PenComponent>();
			if (component != null)
			{
				if (component.IsHeldBy(player))
				{
					return component;
				}
				float sqrMagnitude = (pen.Position - position).sqrMagnitude;
				if (sqrMagnitude <= num && component.CanBeHeldBy(player))
				{
					num = sqrMagnitude;
					result = component;
				}
			}
		}
		return result;
	}

	public static string GetBlockedTip(Unit player, Unit target)
	{
		if (player == null || target == null)
		{
			return null;
		}
		RoleData data = target.GetData<RoleData>();
		if (data != null && IsGroundLeftoverPickupBlocked(target, in data.NetData))
		{
			return null;
		}
		DrawerComponent component = target.GetComponent<DrawerComponent>();
		if (player.IsStudent)
		{
			EUnitType unitType = target.UnitType;
			bool flag = unitType == EUnitType.StudentStudyItem || unitType == EUnitType.StudentTrickItem;
			if ((player.IsFullyLying && ((component != null) | flag)) || (component != null && component.IsBedDrawer && !player.IsHalfLying))
			{
				return "Tips_SitUpRequired";
			}
			if (!player.IsSitting)
			{
				if (component == null || component.IsBedDrawer || component.CanPlayerInteract(player))
				{
					EUnitSubType unitSubType = target.UnitSubType;
					if (unitSubType != EUnitSubType.Book && unitSubType != EUnitSubType.Pen)
					{
						goto IL_00b5;
					}
				}
				return "Tips_SitDownRequired";
			}
			goto IL_00b5;
		}
		goto IL_022d;
		IL_022d:
		if (player.IsTeacher && player.CurrentCatchUnit != null && (target.GetComponent<BlackBoardComponent>() != null || target.GetComponent<TeachingPlanComponent>() != null))
		{
			return "Tips_PutStudentDown";
		}
		return null;
		IL_00b5:
		if (!player.IsSitting && data != null && data.NetData.SourceConveyorUID != 0L)
		{
			MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == 0L && mountingPointNet.IsKinematic)
			{
				return "Tips_SitDownRequired";
			}
		}
		HotPotIngredientComponent component2 = target.GetComponent<HotPotIngredientComponent>();
		if (component2 != null && component2.State.InPot && !component2.IsCooked)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component2.State.PotUID);
			if (unitByUID != null && unitByUID.GetComponent<HotPotComponent>()?.CanUse(player) == true)
			{
				return "Unit_HotPot_NotCooked";
			}
		}
		StudentItemComponent component3 = target.GetComponent<StudentItemComponent>();
		if (component3 != null && component3.IsHandPickupBlocked(player))
		{
			return "Tips_PutItemDown";
		}
		ChairComponent component4 = target.GetComponent<ChairComponent>();
		ToiletComponent component5 = target.GetComponent<ToiletComponent>();
		Unit unit = player.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
		bool num = component5 == null || unit == null || unit.GetComponent<PlungerComponent>() != null;
		BedComponent component6 = target.GetComponent<BedComponent>();
		SportsEquipmentComponent component7 = target.GetComponent<SportsEquipmentComponent>();
		if ((num && component4 != null && component4.isSitted && component4.sitter != player) || (component6 != null && component6.OccupantUID != 0L && component6.OccupantUID != player.UID) || (component7 != null && component7.OccupantUID != 0L && component7.OccupantUID != player.UID))
		{
			return "Tips_PositionOccupied";
		}
		goto IL_022d;
	}

	internal static bool IsLockedGroundLeftover(in UnitDataNet data)
	{
		MountingPointDataNet mountingPointNet = data.MountingPointNet;
		if (data.ToiletFoodLeftovers && !data.IsInteraction && mountingPointNet.HaveValue && mountingPointNet.IsKinematic && mountingPointNet.MountingUID == 0L)
		{
			return mountingPointNet.MountingPoint == EUnitPartType.None;
		}
		return false;
	}

	private static bool IsGroundLeftoverPickupBlocked(Unit target, in UnitDataNet data)
	{
		if (!data.ToiletFoodLeftovers || data.MountingPointNet.MountingUID != 0L)
		{
			return false;
		}
		if (IsLockedGroundLeftover(in data))
		{
			return true;
		}
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return false;
		}
		ClassroomItem classroomItem = ClassroomConfig.Active?.GetClassroomByFloor(12);
		Vector3 position = ((target.transform != null) ? target.Position : data.Position);
		if (classroomItem != null)
		{
			return classroomItem.ContainsCleaningFloor(position);
		}
		return false;
	}

	public static bool CanInteract(Unit player, Unit target)
	{
		if (player == null || target == null)
		{
			return false;
		}
		if (player.BedBlocksItems || player.IsControllingRemoteDevice)
		{
			return false;
		}
		RoleData data = target.GetData<RoleData>();
		if (data != null)
		{
			MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
			if (target.ID == 6124 && mountingPointNet.MountingPoint == EUnitPartType.HandPosition && mountingPointNet.MountingUID != player.UID)
			{
				return false;
			}
			if (target.UnitSubType == EUnitSubType.Broom && BroomComponent.IsBlockedDuringBreak(player))
			{
				return false;
			}
			if (IsGroundLeftoverPickupBlocked(target, in data.NetData))
			{
				return false;
			}
			if (target.UnitSubType == EUnitSubType.Broom && mountingPointNet.MountingUID != 0L && mountingPointNet.MountingUID != player.UID)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
				if (unitByUID != null && unitByUID.IsStudent)
				{
					return false;
				}
			}
			if (target.GetComponent<IServerConsumedItem>() != null)
			{
				if (!player.IsStudent || player.BodyActionsBlocked)
				{
					goto IL_0118;
				}
				if (mountingPointNet.MountingUID != 0L && mountingPointNet.MountingUID != player.UID)
				{
					Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
					if (unitByUID2 != null && unitByUID2.isPlayer)
					{
						goto IL_0118;
					}
				}
			}
			Unit unit = ((mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID) : null);
			DrawerComponent drawerComponent = unit?.GetComponent<DrawerComponent>();
			if (drawerComponent != null && !drawerComponent.openState)
			{
				return false;
			}
			IceBoxComponent iceBoxComponent = unit?.GetComponent<IceBoxComponent>();
			if (iceBoxComponent != null && !iceBoxComponent.CanPlayerTakeItems(player))
			{
				return false;
			}
		}
		if (!player.IsSitting && data != null && data.NetData.SourceConveyorUID != 0L)
		{
			MountingPointDataNet mountingPointNet2 = data.NetData.MountingPointNet;
			if (mountingPointNet2.HaveValue && mountingPointNet2.MountingUID == 0L && mountingPointNet2.IsKinematic)
			{
				return false;
			}
		}
		ExamAnswerItemComponent component = target.GetComponent<ExamAnswerItemComponent>();
		if (component != null && !component.CanPickUp(player))
		{
			return false;
		}
		ExamPaperComponent component2 = target.GetComponent<ExamPaperComponent>();
		if (component2 != null && !component2.CanBeUsedBy(player) && !component2.CanPeek(player))
		{
			return false;
		}
		DrawerComponent component3 = target.GetComponent<DrawerComponent>();
		if (component3 != null && component3.IsBedDrawer && !component3.CanPlayerInteract(player))
		{
			return false;
		}
		ToiletConfig toiletConfig = component3?.StallConfig;
		if ((object)toiletConfig != null && (!player.IsSitting || player.currentSitUnit != toiletConfig.GetToiletUnit()))
		{
			return false;
		}
		HotPotIngredientComponent component4 = target.GetComponent<HotPotIngredientComponent>();
		if (component4 != null && !component4.CanPickUp(player))
		{
			return false;
		}
		HotPotPlateComponent component5 = target.GetComponent<HotPotPlateComponent>();
		if (component5 != null && !component5.CanPickUp(player))
		{
			return false;
		}
		if (!player.IsSitting)
		{
			EUnitSubType unitSubType = target.UnitSubType;
			if (unitSubType == EUnitSubType.Book || unitSubType == EUnitSubType.Pen)
			{
				return false;
			}
		}
		BookComponent component6 = target.GetComponent<BookComponent>();
		if (component6 != null && !component6.CanBeHeldBy(player))
		{
			return false;
		}
		PenComponent component7 = target.GetComponent<PenComponent>();
		if (component7 == null)
		{
			return true;
		}
		return !component7.IsInUseByOther(player);
		IL_0118:
		return false;
	}
}
