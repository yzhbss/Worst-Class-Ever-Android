using UnityEngine;

internal static class DroneInteractionTarget
{
	internal static bool TryDescribe(Unit target, Unit actor, Vector3 origin, float rescuePenalty, out DroneInteractionOption option)
	{
		option = default;
		if (target == null || target == actor || !target.isActived || target.IsDead || target.model == null || target.transform == null)
		{
			return false;
		}
		option.target = target.UID;
		if (target.IsStudent)
		{
			ulong uID = target.GetData<RoleData>()?.NetData.MountingPointNet.MountingUID ?? 0;
			PunishPillarComponent punishPillarComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID)?.GetComponent<PunishPillarComponent>();
			if (punishPillarComponent == null || !punishPillarComponent.TryGetRescuePoint(target, origin, out var _))
			{
				return false;
			}
			option.kind = DroneInteractionKind.Rescue;
			option.related = punishPillarComponent.owner.UID;
			option.revision = punishPillarComponent.BindingVersion;
			option.duration = PunishPillarComponent.GetRescueDuration(rescuePenalty);
			option.textKey = "Unit_Interact_Release";
			return true;
		}
		ClassroomBackDoorComponent component = target.GetComponent<ClassroomBackDoorComponent>();
		if (component != null)
		{
			if (MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing || !component.CanSelect(actor))
			{
				return false;
			}
			option.kind = DroneInteractionKind.Door;
			option.value = !component.IsOpen;
			option.revision = (component.IsOpen ? 1u : 0u);
			option.duration = component.HoldDuration;
		}
		else
		{
			ToiletDoorComponent component2 = target.GetComponent<ToiletDoorComponent>();
			if (component2 == null)
			{
				LightSwitchComponent component3 = target.GetComponent<LightSwitchComponent>();
				if (component3 != null)
				{
					if (!component3.CanSelect(actor))
					{
						return false;
					}
					option.kind = DroneInteractionKind.Light;
					option.related = component3.Group.owner.UID;
					option.value = !component3.IsOn;
					option.revision = component3.Version;
					option.duration = Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.lightSwitchHoldDuration);
					option.textKey = (option.value ? "Unit_Light_On" : "Unit_Light_Off");
					return true;
				}
				PlaygroundBroadcastComponent component4 = target.GetComponent<PlaygroundBroadcastComponent>();
				if (component4 != null)
				{
					if (!component4.CanInteractFrom(actor, origin))
					{
						return false;
					}
					option.kind = DroneInteractionKind.Music;
					option.revision = component4.Version;
					option.duration = Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.broadcastHoldDuration);
					option.textKey = component4.GetSwitchMusicInteractionKey(actor);
					return true;
				}
				return false;
			}
			if (!component2.Ready)
			{
				return false;
			}
			option.kind = DroneInteractionKind.ToiletDoor;
			option.value = !component2.IsOpen;
			option.revision = (component2.IsOpen ? 1u : 0u);
		}
		option.textKey = (option.value ? "Unit_Interact_Open" : "Unit_Interact_Close");
		return true;
	}

	internal static void Commit(Unit actor, DroneInteract_C2S result)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.target);
		if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead)
		{
			return;
		}
		switch (result.kind)
		{
		case DroneInteractionKind.Rescue:
		{
			PunishPillarComponent punishPillarComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.related)?.GetComponent<PunishPillarComponent>();
			if (punishPillarComponent != null && punishPillarComponent.owner.isActived && !punishPillarComponent.owner.IsDead && (result.revision == 0 || punishPillarComponent.BindingVersion == result.revision) && SphereSweep.IsFinite(result.releasePosition))
			{
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseStudentOnServer(actor.UID, new StudentReleaseMessageRequest_C2S
				{
					studentUID = result.target,
					pillarUID = result.related
				}, notifyIfBlocked: true, result.releasePosition);
			}
			break;
		}
		case DroneInteractionKind.Door:
			unitByUID.GetComponent<ClassroomBackDoorComponent>()?.CommitDroneOpen(actor, result.value);
			break;
		case DroneInteractionKind.ToiletDoor:
		{
			ToiletDoorComponent component = unitByUID.GetComponent<ToiletDoorComponent>();
			if (component != null && component.Ready && component.IsOpen != result.value)
			{
				component.SetOpenOnServer(result.value);
			}
			break;
		}
		case DroneInteractionKind.Light:
			unitByUID.GetComponent<LightSwitchComponent>()?.CommitDroneState(actor, result.related, result.revision, result.value);
			break;
		case DroneInteractionKind.Music:
			unitByUID.GetComponent<PlaygroundBroadcastComponent>()?.CommitDroneSwitch(actor, result.revision);
			break;
		}
	}
}
