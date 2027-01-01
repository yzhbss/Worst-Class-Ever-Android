using UnityEngine;

public class CorridorReturnComponent : UnitComponent
{
	public void RequestReturn()
	{
		if (!base.owner.isLocalPlayer)
		{
			return;
		}
		string blockedTip = GetBlockedTip();
		if (blockedTip != null)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(blockedTip);
			return;
		}
		CorridorReturn_C2S corridorReturn_C2S = new CorridorReturn_C2S
		{
			playerUID = base.owner.UID
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnCorridorReturn(null, corridorReturn_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(corridorReturn_C2S);
		}
	}

	public CorridorReturn_S2C GetReturnResult()
	{
		CorridorReturn_S2C result = new CorridorReturn_S2C
		{
			playerUID = base.owner.UID
		};
		result.tip = GetBlockedTip();
		if (result.tip != null)
		{
			return result;
		}
		if (!base.owner.isActived || base.owner.IsDead || base.owner.transform == null)
		{
			result.tip = "Unit_CorridorReturn_Unavailable";
			return result;
		}
		Transform returnPoint = GetReturnPoint();
		if (returnPoint == null)
		{
			result.tip = "Unit_CorridorReturn_MissingReturnPoint";
			return result;
		}
		result.success = true;
		result.position = returnPoint.position;
		result.rotation = new Vector3(0f, returnPoint.eulerAngles.y, 0f);
		return result;
	}

	private string GetBlockedTip()
	{
		if (base.owner.transform == null)
		{
			return "Unit_CorridorReturn_Unavailable";
		}
		EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
		if ((curState == EClassroomState.Prepare || curState == EClassroomState.Classing) && (PlaygroundBroadcastComponent.IsBusClassroom || !IsPlayerAtAbnormalHeight()))
		{
			return "Unit_CorridorReturn_AfterClassOnly";
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value.isActived)
			{
				ElevatorComponent component = value.GetComponent<ElevatorComponent>();
				if (!(component?.Config == null) && component.Config.ContainsPlayer(base.owner.Position) && (component.State == ElevatorState.Closing || component.State == ElevatorState.Traveling || component.State == ElevatorState.Processing || component.State == ElevatorState.Opening))
				{
					return "Unit_CorridorReturn_ElevatorMoving";
				}
			}
		}
		return null;
	}

	private bool IsPlayerAtAbnormalHeight()
	{
		if (!base.owner.isPlayer || (!base.owner.IsStudent && !base.owner.IsTeacher) || !base.owner.isActived || base.owner.IsDead)
		{
			return false;
		}
		Transform returnPoint = GetReturnPoint();
		if (returnPoint == null)
		{
			return false;
		}
		float num = base.owner.Position.y - returnPoint.position.y;
		if (base.owner.LastArrivedFloor != 15)
		{
			return Mathf.Abs(num) > 1f;
		}
		return num < -1f;
	}

	private Transform GetReturnPoint()
	{
		int num = base.owner.LastArrivedFloor ?? 2;
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		TableSettingComponent currentSetting = instance.currentSetting;
		if (num == 11 && currentSetting?.owner != null && currentSetting.owner.isActived && currentSetting.owner.UnitTable?.SubType == instance.GetTableSetSubtype(11))
		{
			if (!currentSetting.loadFinished || currentSetting.owner.model == null)
			{
				return null;
			}
			BusBoardingArea componentInChildren = currentSetting.owner.model.GetComponentInChildren<BusBoardingArea>();
			if (!(componentInChildren != null))
			{
				return null;
			}
			return componentInChildren.studentBoardingPoint;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.isActived)
			{
				ElevatorConfig elevatorConfig = value.GetComponent<ElevatorComponent>()?.Config;
				if (elevatorConfig != null && elevatorConfig.floorNumber == num && elevatorConfig.corridorReturnPoint != null)
				{
					return elevatorConfig.corridorReturnPoint;
				}
			}
		}
		return null;
	}

	public static void ApplyReturn(CorridorReturn_S2C result)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.playerUID);
		if (unitByUID == null || !unitByUID.isActived || unitByUID.transform == null)
		{
			return;
		}
		if (!result.success)
		{
			if (unitByUID.isLocalPlayer)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(result.tip);
			}
			return;
		}
		if (unitByUID.isLocalPlayer)
		{
			unitByUID.GetComponent<StudentItemUseComponent>()?.StopUseItem();
			unitByUID.GetComponent<StudentItemUseComponent>()?.ReturnItem();
			if (unitByUID.IsSitting)
			{
				unitByUID.ExitSitState();
			}
		}
		Vector3 positionDelta = result.position - unitByUID.Position;
		unitByUID.GetComponent<StudentCrawlComponent>()?.ApplyCrawling(crawling: false);
		float yawDelta = Mathf.DeltaAngle(unitByUID.transform.eulerAngles.y, result.rotation.y);
		unitByUID.GetComponent<InputComponent>()?.ResetAfterTeleport();
		unitByUID.GetComponent<ForceComponent>()?.SetVelocity(Vector3.zero);
		SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
		component?.ApplyTransformImmediately(result.position, result.rotation);
		unitByUID.SetPosition(result.position);
		unitByUID.SetRotation(result.rotation);
		Rigidbody rigidbody = unitByUID.GetComponent<ForceComponent>()?.rigidBody;
		if (rigidbody != null)
		{
			if (!rigidbody.isKinematic)
			{
				rigidbody.velocity = Vector3.zero;
				rigidbody.angularVelocity = Vector3.zero;
				rigidbody.WakeUp();
			}
			rigidbody.position = result.position;
			rigidbody.rotation = Quaternion.Euler(result.rotation);
		}
		if (unitByUID.isLocalPlayer)
		{
			unitByUID.GetComponent<CameraComponent>()?.RefreshCameraPos();
			unitByUID.GetComponent<CameraComponent>()?.ApplyElevatorTransfer(positionDelta, yawDelta);
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Menu);
		}
		component?.ForceSendTransformSync();
	}
}
