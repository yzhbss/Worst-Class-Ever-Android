using Mirror;

[NetMessageHandler(ENetMessageHandlerType.Animation)]
public class AnimationMessageHandler : INetMessageHandler
{
	public void RegisterClientMessageHandlers()
	{
		NetworkClient.RegisterHandler<ExpressionState_S2C>(OnExpressionState);
		NetworkClient.RegisterHandler<ChangeAnimationResponse_S2C>(OnChangeAnimationResponse);
		NetworkClient.RegisterHandler<ChangeAnimCrossFadeMessageResponse_S2C>(OnChangeAnimCrossFadeMessageResponse);
		NetworkClient.RegisterHandler<ChangeAnimSpeedMessageResponse_S2C>(OnChangeAnimSpeedMessageResponse);
	}

	public void UnRegisterClientMessageHandlers()
	{
		NetworkClient.UnregisterHandler<ExpressionState_S2C>();
		NetworkClient.UnregisterHandler<ChangeAnimationResponse_S2C>();
		NetworkClient.UnregisterHandler<ChangeAnimCrossFadeMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<ChangeAnimSpeedMessageResponse_S2C>();
	}

	private void OnChangeAnimationResponse(ChangeAnimationResponse_S2C response)
	{
		if (response.UnitUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UnitUID);
			if (unitByUID != null && !unitByUID.isLocal)
			{
				unitByUID.GetComponent<AnimationComponent>()?.ApplyNetworkAnimation(response.ParamHash, response.ParamType, response.IntValue, response.FloatValue, response.BoolValue, response.ClearBeforeAct);
			}
		}
	}

	private void OnChangeAnimCrossFadeMessageResponse(ChangeAnimCrossFadeMessageResponse_S2C response)
	{
		if (response.unitUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
			if (unitByUID != null && !unitByUID.isLocal)
			{
				unitByUID.GetComponent<AnimationComponent>()?.PlayCrossFade(response.stateID, response.duration);
			}
		}
	}

	private void OnChangeAnimSpeedMessageResponse(ChangeAnimSpeedMessageResponse_S2C response)
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<AnimationComponent>()?.SetAnimSpeed(response.animSpeed);
	}

	private void OnExpressionRequest(NetworkConnectionToClient connection, ExpressionRequest_C2S request)
	{
		if (NetworkServer.active && connection != null)
		{
			ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUIDByConnection);
			StudentExpressionComponent studentExpressionComponent = unitByUID?.GetComponent<StudentExpressionComponent>();
			if (unitByUID != null && unitByUID.isActived && unitByUID.IsStudent && studentExpressionComponent != null && !studentExpressionComponent.HandleExpressionRequest(request))
			{
				connection.Send(studentExpressionComponent.CreateExpressionState(request.RequestId, request.Command == EExpressionCommand.Query));
			}
		}
	}

	private void OnExpressionState(ExpressionState_S2C state)
	{
		if (!NetworkServer.active)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.UnitUID)?.GetComponent<StudentExpressionComponent>()?.ApplyExpressionState(state);
		}
	}

	public void RegisterServerMessageHandlers()
	{
		NetworkServer.RegisterHandler<ExpressionRequest_C2S>(OnExpressionRequest);
		NetworkServer.RegisterHandler<ChangeAnimationRequest_C2S>(OnChangeAnimationRequest);
		NetworkServer.RegisterHandler<ChangeAnimCrossFadeMessageRequest_C2S>(OnChangeAnimCrossFadeMessageRequest);
		NetworkServer.RegisterHandler<ChangeAnimSpeedMessageRequest_C2S>(OnChangeAnimSpeedMessageRequest);
	}

	public void UnRegisterServerMessageHandlers()
	{
		NetworkServer.UnregisterHandler<ExpressionRequest_C2S>();
		NetworkServer.UnregisterHandler<ChangeAnimationRequest_C2S>();
		NetworkServer.UnregisterHandler<ChangeAnimCrossFadeMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<ChangeAnimSpeedMessageRequest_C2S>();
	}

	public void OnChangeAnimationRequest(NetworkConnectionToClient connection, ChangeAnimationRequest_C2S request)
	{
		if (request.ParamHash != AnimationComponent.ArtDrawSpeedHash || (request.ParamType == ESyncAnimType.Float && request.FloatValue >= 0f && request.FloatValue <= 2f && request.UnitUID == MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection)))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
			if (unitByUID != null && !unitByUID.isLocal && !BroomComponent.IsAnimationBlockedDuringBreak(unitByUID, request.ParamHash, request.ParamType, request.BoolValue))
			{
				unitByUID.GetComponent<AnimationComponent>()?.PlayAnim(request.ParamHash, request.ParamType, request.IntValue, request.FloatValue, request.BoolValue, autoExit: false, request.ClearBeforeAct);
				ChangeAnimationResponse_S2C message = new ChangeAnimationResponse_S2C
				{
					UnitUID = request.UnitUID,
					ParamHash = request.ParamHash,
					ParamType = request.ParamType,
					IntValue = request.IntValue,
					FloatValue = request.FloatValue,
					BoolValue = request.BoolValue,
					ClearBeforeAct = request.ClearBeforeAct
				};
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connection, includeHost: false);
			}
		}
	}

	public void OnChangeAnimCrossFadeMessageRequest(NetworkConnectionToClient connection, ChangeAnimCrossFadeMessageRequest_C2S request)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
		if (unitByUID != null && !unitByUID.isLocal)
		{
			unitByUID.GetComponent<AnimationComponent>()?.PlayCrossFade(request.stateID, request.duration);
			ChangeAnimCrossFadeMessageResponse_S2C message = new ChangeAnimCrossFadeMessageResponse_S2C
			{
				unitUID = request.unitUID,
				stateID = request.stateID,
				duration = request.duration
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connection, includeHost: false);
		}
	}

	public void OnChangeAnimSpeedMessageRequest(NetworkConnectionToClient connectionToClient, ChangeAnimSpeedMessageRequest_C2S request)
	{
		ChangeAnimSpeedMessageResponse_S2C message = new ChangeAnimSpeedMessageResponse_S2C
		{
			unitUID = request.unitUID,
			animSpeed = request.animSpeed
		};
		if (connectionToClient == null || connectionToClient == NetworkServer.localConnection)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connectionToClient);
		}
	}
}
