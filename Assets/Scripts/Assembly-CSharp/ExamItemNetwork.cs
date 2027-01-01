using Mirror;

public static class ExamItemNetwork
{
	public static void Request(ExamItemRequest request)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			OnRequest(null, request);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(request);
		}
	}

	public static void OnRequest(NetworkConnectionToClient connection, ExamItemRequest request)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		ulong num = ((connection == null) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		if (num != request.UserUID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID);
		ExamAnswerItemComponent examAnswerItemComponent = unitByUID2?.GetComponent<ExamAnswerItemComponent>();
		if (unitByUID == null)
		{
			return;
		}
		if (examAnswerItemComponent == null || !unitByUID2.isActived)
		{
			ExamItemResult examItemResult = new ExamItemResult
			{
				RequestID = request.RequestID,
				Epoch = ExamAuthority.Epoch,
				ItemUID = request.ItemUID,
				UserUID = num,
				Unavailable = true
			};
			if (connection == null)
			{
				OnResult(examItemResult);
			}
			else
			{
				connection.Send(examItemResult);
			}
		}
		else
		{
			examAnswerItemComponent.HandleServer(unitByUID, request);
		}
	}

	public static void Publish(ExamItemResult result)
	{
		OnResult(result);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(result);
	}

	public static void OnResult(ExamItemResult result)
	{
		if (!ExamAuthority.Accept(result.Epoch))
		{
			return;
		}
		ExamAnswerItemComponent examAnswerItemComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.ItemUID)?.GetComponent<ExamAnswerItemComponent>();
		if (result.State.Initialized)
		{
			ExamAuthority.OnItemSnapshot(new ExamItemSnapshot
			{
				Epoch = result.Epoch,
				ItemUID = result.ItemUID,
				State = result.State
			});
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.UserUID);
		if (result.Memorized && examAnswerItemComponent != null && examAnswerItemComponent.owner?.UnitSubType == EUnitSubType.ExamCheatSheet && unitByUID != null)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && localPlayer.IsTeacher && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10)
			{
				MsgCenter.Broadcast(2014, unitByUID.UID, unitByUID.Position);
			}
		}
		if (unitByUID == null || !unitByUID.isLocalPlayer || examAnswerItemComponent == null || !examAnswerItemComponent.AcceptResult(result))
		{
			return;
		}
		if (result.AlreadyAnswered)
		{
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Exam_QuestionAlreadyDone");
		}
		else if (result.Memorized)
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_painGetItem_sfx);
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Exam_InspirationGained", result.QuestionNumber);
		}
		examAnswerItemComponent.ClearPendingRequest();
		StudentItemUseComponent component = unitByUID.GetComponent<StudentItemUseComponent>();
		if (component?.currentHoldUnit?.UID == result.ItemUID)
		{
			component.StopUseItem(infiniteDura: false, stopUseAction: false);
			component.currentHoldUnit.GetComponent<ExamAnswerItemComponent>()?.StopReadingAnimation(unitByUID);
			if (result.Unavailable || ((result.Memorized || result.AlreadyAnswered) && result.State.RemainingUses <= 0))
			{
				component.ClearHandItem(backItem: false);
			}
		}
	}
}
