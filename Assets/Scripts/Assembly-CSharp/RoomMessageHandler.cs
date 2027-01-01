using System;
using System.Collections.Generic;
using System.Globalization;
using Cinemachine;
using Cysharp.Threading.Tasks;
using Mirror;
using Steamworks;
using UnityEngine;
using WorstClassEver.Modding;

[NetMessageHandler(ENetMessageHandlerType.Room)]
public class RoomMessageHandler : INetMessageHandler
{
	private bool mWaitingClientCreatePlayers;

	private bool mClientCreatePlayersSyncReceived;

	private bool mClientCreatePlayersLocalReceived;

	private readonly HashSet<NetworkConnectionToClient> waitingForCampus = new HashSet<NetworkConnectionToClient>();

	private readonly HashSet<ulong> reportedSteamIds = new HashSet<ulong>();

	private readonly HashSet<ulong> pendingSteamIds = new HashSet<ulong>();

	private bool supportsSteamIdRecovery;

	private float nextSteamRosterCheck;

	private float nextSteamIdQuery;

	private int lastPendingSteamIds = -1;

	private bool waitingForSteam;

	internal bool IsLeavingRoom { get; private set; }

	public void RegisterClientMessageHandlers()
	{
		IsLeavingRoom = false;
		ResetSteamRoster();
		MsgCenter.Register<EClassroomState>(301, OnSteamRosterClassState);
		NetworkClient.RegisterHandler<RoomSteamId_S2C>(OnRoomSteamId);
		NetworkClient.RegisterHandler<JoinRoom_S2C>(OnJoinRoomResponse);
		NetworkClient.RegisterHandler<SyncRoomExitsUnits_S2C>(OnSyncRoomExitsUnitsResponse);
		NetworkClient.RegisterHandler<OtherPlayerComing_S2C>(OnOtherPlayerComingResponse);
		NetworkClient.RegisterHandler<LeaveRoom_S2C>(OnLeaveRoomResponse);
		NetworkClient.RegisterHandler<EnterLevelSceneResponse>(OnEnterLevelSceneResponse);
		NetworkClient.RegisterHandler<LeaveLevelSceneResponse>(OnLeaveLevelSceneResponse);
		NetworkClient.RegisterHandler<SetNameResponse_S2C>(OnSetNameResponse);
		NetworkClient.RegisterHandler<PlayerChangeIdentifyResponse_S2C>(OnPlayerChangeIdentifyResponse);
		NetworkClient.RegisterHandler<OtherPlayerChangeIdentifyResponse_S2C>(OnOtherPlayerChangeIdentifyResponse);
	}

	public void UnRegisterClientMessageHandlers()
	{
		MsgCenter.UnRegister(301, this);
		NetworkClient.UnregisterHandler<RoomSteamId_S2C>();
		ResetSteamRoster();
		NetworkClient.UnregisterHandler<JoinRoom_S2C>();
		NetworkClient.UnregisterHandler<SyncRoomExitsUnits_S2C>();
		NetworkClient.UnregisterHandler<OtherPlayerComing_S2C>();
		NetworkClient.UnregisterHandler<LeaveRoom_S2C>();
		NetworkClient.UnregisterHandler<EnterLevelSceneResponse>();
		NetworkClient.UnregisterHandler<LeaveLevelSceneResponse>();
		NetworkClient.UnregisterHandler<SetNameResponse_S2C>();
		NetworkClient.UnregisterHandler<PlayerChangeIdentifyResponse_S2C>();
		NetworkClient.UnregisterHandler<OtherPlayerChangeIdentifyResponse_S2C>();
	}

	public void SendEnterRoomRequest(RoomPlayerInfo playerInfo)
	{
		playerInfo.dissonanceUUID = MonoSingletonT<VoiceManager>.Instance.LocalPlayerId;
		playerInfo.NetData.SteamID = (SteamManager.Initialized ? SteamUser.GetSteamID().m_SteamID : 0);
		NetworkClient.Send(new JoinRoom_C2S
		{
			RoomPlayerInfo = playerInfo,
			PlayerID = PlayerIdentityManager.PlayerID
		});
	}

	public void LeaveRoomClient()
	{
		if (IsLeavingRoom)
		{
			return;
		}
		IsLeavingRoom = true;
		if (MonoSingletonT<NetManager>.IsSingletonActive())
		{
			MonoSingletonT<NetManager>.Instance.RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
		}
		try
		{
			if (NetworkClient.isConnected)
			{
				NetworkClient.Send(new LeaveRoom_C2S
				{
					UID = MonoSingletonT<UnitManager>.Instance.localPlayerUID
				});
			}
		}
		catch (Exception ex)
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogW("[Room]通知房主离房失败，继续本机退出：" + ex.Message);
			}
		}
		finally
		{
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
	}

	public void BeginClientCreatePlayersWait()
	{
		mWaitingClientCreatePlayers = true;
		mClientCreatePlayersSyncReceived = false;
		mClientCreatePlayersLocalReceived = false;
	}

	public void ResetClientCreatePlayersState()
	{
		mWaitingClientCreatePlayers = false;
		mClientCreatePlayersSyncReceived = false;
		mClientCreatePlayersLocalReceived = false;
	}

	private void OnJoinRoomResponse(JoinRoom_S2C response)
	{
		RoomPlayerInfo roomPlayerInfo = response.RoomPlayerInfo;
		if (MonoSingletonT<UnitManager>.Instance.localPlayer != null && roomPlayerInfo.JoinId != 0 && roomPlayerInfo.JoinId == MonoSingletonT<UnitManager>.Instance.UIDJoinId)
		{
			return;
		}
		if (roomPlayerInfo.JoinId == 0 || roomPlayerInfo.NetData.UID != UnitUID.Compose(roomPlayerInfo.JoinId, 1u) || !MonoSingletonT<UnitManager>.Instance.TryBeginUIDSession(roomPlayerInfo.JoinId))
		{
			DebugUtil.LogE("入房 UID 初始化失败，终止当前连接。");
			NetworkClient.Disconnect();
			return;
		}
		MonoSingletonT<UnitManager>.Instance.SetAutoSyncUID(roomPlayerInfo.AutoSyncUIDOffset);
		if (MonoSingletonT<UnitManager>.Instance.CreatePlayer(roomPlayerInfo.NetData, isLocal: true, !mWaitingClientCreatePlayers) == null)
		{
			NetworkClient.Disconnect();
			return;
		}
		mClientCreatePlayersLocalReceived = true;
		supportsSteamIdRecovery = response.SupportsSteamIdRecovery;
		MonoSingletonT<VoiceManager>.Instance.EnterRoom();
		TryCompleteClientCreatePlayers();
		MonoSingletonT<ClassroomManager>.Instance.currentFloor = response.RoomPlayerInfo.currentFloor;
	}

	private void OnSyncRoomExitsUnitsResponse(SyncRoomExitsUnits_S2C response)
	{
		List<RoomPlayerInfo> allPlayerInfos = response.AllPlayerInfos;
		List<UnitDataNet> otherUnits = response.OtherUnits;
		if (allPlayerInfos != null)
		{
			foreach (RoomPlayerInfo item in allPlayerInfos)
			{
				if (MonoSingletonT<UnitManager>.Instance.CreatePlayer(item.NetData, isLocal: false, !mWaitingClientCreatePlayers) == null)
				{
					NetworkClient.Disconnect();
					return;
				}
				RememberSteamPeer(item.NetData.SteamID);
			}
		}
		if (otherUnits != null)
		{
			foreach (UnitDataNet item2 in otherUnits)
			{
				MonoSingletonT<UnitManager>.Instance.CreateUnitAuto(item2);
			}
		}
		mClientCreatePlayersSyncReceived = true;
		TryCompleteClientCreatePlayers();
	}

	private void OnOtherPlayerComingResponse(OtherPlayerComing_S2C otherPlayerComingResponse)
	{
		RoomPlayerInfo roomPlayerInfo = otherPlayerComingResponse.RoomPlayerInfo;
		if (MonoSingletonT<UnitManager>.Instance.CreatePlayer(roomPlayerInfo.NetData, isLocal: false, !mWaitingClientCreatePlayers) == null)
		{
			NetworkClient.Disconnect();
			return;
		}
		TryCompleteClientCreatePlayers();
		RememberSteamPeer(roomPlayerInfo.NetData.SteamID);
	}

	public void TryCompleteClientCreatePlayers()
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() && mWaitingClientCreatePlayers && mClientCreatePlayersSyncReceived && mClientCreatePlayersLocalReceived)
		{
			MonoSingletonT<RoomManager>.Instance.CreatePlayersComplete = true;
			ScheduleSteamRosterCheck();
			ResetClientCreatePlayersState();
		}
	}

	public void OnLeaveRoomResponse(LeaveRoom_S2C response)
	{
		if (IsLeavingRoom)
		{
			return;
		}
		if (response.UID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			DebugUtil.LogI("本地玩家收到服务器离开房间的消息");
			if (MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
			}
			IsLeavingRoom = true;
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
		else if (response.IsHost)
		{
			DebugUtil.LogI("其他玩家监听到主机玩家离开房间");
			MonoSingletonT<NetManager>.Instance.ShowClientQuiteTip();
		}
		else
		{
			DebugUtil.LogI("其他玩家监听到非主机玩家离开房间");
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UID)?.Back();
		}
	}

	public void OnEnterLevelSceneResponse(EnterLevelSceneResponse response)
	{
		if (!IsLeavingRoom)
		{
			ApplyLevelPlayerInitData(response.PlayerInitData);
			MonoSingletonT<UnitManager>.Instance.ResetPlayerData(useGravity: false);
			MonoSingletonT<SceneManager>.Instance.ChangeScene(response.SceneID);
			SingletonT<UIManager>.Instance.CloseAllUIWithoutIgnore();
		}
	}

	public void OnLeaveLevelSceneResponse(LeaveLevelSceneResponse response)
	{
		if (!IsLeavingRoom)
		{
			ApplyRoomPlayerBackData(response.RoomPlayerBackData);
			MonoSingletonT<UnitManager>.Instance.ResetPlayerData();
			SingletonT<UIManager>.Instance.CloseAllUIWithoutIgnore();
			MonoSingletonT<SceneManager>.Instance.ChangeScene(2001);
		}
	}

	private void ApplyLevelPlayerInitData(List<LevelPlayerInitData> playerInitData)
	{
		if (playerInitData == null)
		{
			return;
		}
		foreach (LevelPlayerInitData playerInitDatum in playerInitData)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerInitDatum.UID);
			if (unitByUID != null)
			{
				unitByUID.SetPosition(playerInitDatum.Position);
				unitByUID.SetRotation(playerInitDatum.Rotation);
				if (unitByUID.isLocalPlayer && unitByUID.GetComponent<ForceComponent>() != null && unitByUID.GetComponent<ForceComponent>().rigidBody != null)
				{
					unitByUID.GetComponent<ForceComponent>().rigidBody.useGravity = false;
				}
			}
		}
	}

	private void ApplyRoomPlayerBackData(List<RoomPlayerBackData> roomPlayerBackData)
	{
		if (roomPlayerBackData == null)
		{
			return;
		}
		foreach (RoomPlayerBackData roomPlayerBackDatum in roomPlayerBackData)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(roomPlayerBackDatum.UID)?.SetPosition(roomPlayerBackDatum.Position);
		}
	}

	private void OnSetNameResponse(SetNameResponse_S2C response)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UID);
		if (unitByUID != null)
		{
			RoleData data = unitByUID.GetData<RoleData>();
			if (data != null)
			{
				data.NetData.Name = response.Name;
			}
			unitByUID.GetComponent<NameLabelComponent>()?.SetName(response.Name, sync: false);
		}
		MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
	}

	private async void OnPlayerChangeIdentifyResponse(PlayerChangeIdentifyResponse_S2C response)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() && MonoSingletonT<UnitManager>.Instance.CreatePlayer(response.netData, isLocal: true) == null)
		{
			NetworkClient.Disconnect();
			return;
		}
		await UniTask.WaitUntil(() => MonoSingletonT<UnitManager>.Instance.localPlayer.model != null);
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		CinemachineVirtualCamera virtualCamera = MonoSingletonT<SceneManager>.Instance.VirtualCamera;
		MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<CameraComponent>()?.ReBindCamera(mainCamera, virtualCamera);
		MsgCenter.Broadcast(MsgID.PlayerIdentifyChanged);
		MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"切换身份  Client创建新UID：：：{response.netData.UID}");
		}
	}

	private void OnOtherPlayerChangeIdentifyResponse(OtherPlayerChangeIdentifyResponse_S2C response)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() && MonoSingletonT<UnitManager>.Instance.CreatePlayer(response.netData, isLocal: false) == null)
		{
			NetworkClient.Disconnect();
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
		}
	}

	public void RegisterServerMessageHandlers()
	{
		NetworkServer.RegisterHandler<JoinRoom_C2S>(OnJoinRoomRequest);
		NetworkServer.RegisterHandler<RoomSteamIdQuery_C2S>(OnRoomSteamIdQuery);
		NetworkServer.RegisterHandler<LeaveRoom_C2S>(OnLeaveRoomRequest);
		NetworkServer.RegisterHandler<SetNameRequest_C2S>(OnSetNameRequest);
		NetworkServer.RegisterHandler<PlayerChangeIdentifyRequest_C2S>(OnPlayerChangeIdentifyRequest);
	}

	public void UnRegisterServerMessageHandlers()
	{
		waitingForCampus.Clear();
		NetworkServer.UnregisterHandler<JoinRoom_C2S>();
		NetworkServer.UnregisterHandler<RoomSteamIdQuery_C2S>();
		NetworkServer.UnregisterHandler<LeaveRoom_C2S>();
		NetworkServer.UnregisterHandler<SetNameRequest_C2S>();
		NetworkServer.UnregisterHandler<PlayerChangeIdentifyRequest_C2S>();
	}

	private void OnJoinRoomRequest(NetworkConnectionToClient connectionToClient, JoinRoom_C2S request)
	{
		if (connectionToClient == null)
		{
			return;
		}
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (currentRoom != null && currentRoom.GetPlayerUIDByConnection(connectionToClient) != 0L)
		{
			return;
		}
		LoginMessageHandler loginMessageHandler = MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler();
		if (loginMessageHandler == null)
		{
			connectionToClient.Disconnect();
		}
		else
		{
			if (!loginMessageHandler.TryAuthorizeRoomJoin(connectionToClient, out var playerID))
			{
				return;
			}
			if (currentRoom == null)
			{
				connectionToClient.Disconnect();
			}
			else
			{
				if (waitingForCampus.Contains(connectionToClient))
				{
					return;
				}
				ClassroomConfig active = ClassroomConfig.Active;
				if ((object)active != null && active.TryWaitForCampusArrival(out var arrival))
				{
					waitingForCampus.Add(connectionToClient);
					ResumeCampusJoin(currentRoom, connectionToClient, request, arrival).Forget();
					return;
				}
				int availableSeatIndex = currentRoom.GetAvailableSeatIndex();
				if (availableSeatIndex < 0)
				{
					loginMessageHandler.ForgetPlayerID(connectionToClient);
					connectionToClient.Disconnect();
					return;
				}
				if (!currentRoom.TryAllocatePlayerUID(availableSeatIndex, out var playerUID) || MonoSingletonT<UnitManager>.Instance.ExitUnit(playerUID))
				{
					DebugUtil.LogE("入房实体 UID 分配失败，拒绝继续登记玩家。");
					currentRoom.RemoveCacheConnection(connectionToClient);
					loginMessageHandler.ForgetPlayerID(connectionToClient);
					connectionToClient.Disconnect();
					return;
				}
				RoomPlayerInfo roomPlayerInfo = request.RoomPlayerInfo;
				(Vector3, Vector3) playerRoomInitPosition = MonoSingletonT<RoomManager>.Instance.GetPlayerRoomInitPosition(availableSeatIndex, MonoSingletonT<ClassroomManager>.Instance.currentFloor);
				Unit unit = MonoSingletonT<UnitManager>.Instance.CreatePlayerDirectly(2001, playerRoomInitPosition.Item1, isLocal: false, OnRefAction, playerRoomInitPosition.Item2, playerUID);
				if (unit == null)
				{
					currentRoom.RemoveCacheConnection(connectionToClient);
					loginMessageHandler.ForgetPlayerID(connectionToClient);
					connectionToClient.Disconnect();
					return;
				}
				unit.RecordElevatorArrival(MonoSingletonT<ClassroomManager>.Instance.currentFloor);
				unit.GetData<RoleData>().PlayerID = playerID;
				ulong steamID = request.RoomPlayerInfo.NetData.SteamID;
				unit.GetData<RoleData>().NetData.SteamID = (IsIndividualSteamId(steamID) ? steamID : ResolveMissingSteamId(connectionToClient, steamID));
				roomPlayerInfo.NetData = unit.GetData<RoleData>().NetData;
				if (!currentRoom.AddPlayer(unit, connectionToClient, availableSeatIndex))
				{
					unit.Back();
					currentRoom.RemoveCacheConnection(connectionToClient);
					loginMessageHandler.ForgetPlayerID(connectionToClient);
					connectionToClient.Disconnect();
					return;
				}
				MonoSingletonT<NetManager>.Instance.CompleteServerRoomJoin(connectionToClient);
				SyncRoomExitsUnits_S2C message = default;
				Dictionary<ulong, Unit> players = currentRoom.GetPlayers();
				List<RoomPlayerInfo> list = new List<RoomPlayerInfo>();
				foreach (KeyValuePair<ulong, Unit> item2 in players)
				{
					if (item2.Value != null && item2.Key != playerUID)
					{
						Unit value = item2.Value;
						RoomPlayerInfo item = default;
						UnitDataNet netData = value.GetData<RoleData>().NetData;
						item.NetData = netData;
						item.JoinId = currentRoom.GetJoinIdBySeatIndex(item.SeatIndex = currentRoom.GetPlayerSeatIndex(value.UID));
						item.AutoSyncUIDOffset = UnitManager.UNIT_UID_INSTANCE_AUTOSYNC;
						list.Add(item);
					}
				}
				List<UnitDataNet> list2 = new List<UnitDataNet>();
				if (MonoSingletonT<UnitManager>.Instance.unitsDict != null)
				{
					foreach (KeyValuePair<ulong, Unit> item3 in MonoSingletonT<UnitManager>.Instance.unitsDict)
					{
						Unit value2 = item3.Value;
						if (value2 == null || value2.isPlayer || value2.ignoreJoinRoomInit || value2.backNextFrame)
						{
							continue;
						}
						RoleData data = value2.GetData<RoleData>();
						if (data == null)
						{
							continue;
						}
						UnitDataNet netData2 = data.NetData;
						MountingPointDataNet mountingPointNet = netData2.MountingPointNet;
						bool flag = value2.UnitSubType == EUnitSubType.HotPotPlate && !netData2.HotPotPlate.Consumed && netData2.HotPotPlate.Flight.ThrowerUID == 0L && netData2.HotPotPlate.Mount.UseLocalPose;
						if (((value2.UnitSubType == EUnitSubType.Broom) | flag) && mountingPointNet.MountingUID == 0L && mountingPointNet.UseLocalPose && value2.transform != null)
						{
							netData2.MountingPointNet.LocalPosition = value2.Position;
							netData2.MountingPointNet.LocalRotation = value2.Rotation;
							if (flag)
							{
								netData2.HotPotPlate.Mount = netData2.MountingPointNet;
							}
						}
						list2.Add(netData2);
					}
				}
				message.AllPlayerInfos = list;
				message.OtherUnits = list2;
				roomPlayerInfo.SeatIndex = availableSeatIndex;
				roomPlayerInfo.JoinId = currentRoom.GetJoinIdBySeatIndex(availableSeatIndex);
				roomPlayerInfo.AutoSyncUIDOffset = UnitManager.UNIT_UID_INSTANCE_AUTOSYNC;
				roomPlayerInfo.currentFloor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
				OtherPlayerComing_S2C message2 = new OtherPlayerComing_S2C
				{
					RoomPlayerInfo = roomPlayerInfo
				};
				currentRoom.NotifyOtherPlayersOfJoin(message2, connectionToClient);
				JoinRoom_S2C message3 = new JoinRoom_S2C
				{
					RoomPlayerInfo = roomPlayerInfo,
					SupportsSteamIdRecovery = true
				};
				connectionToClient.Send(message3);
				connectionToClient.Send(message);
				SendRoomExpressionStates(connectionToClient, players);
				MonoSingletonT<RoomManager>.Instance.RegisterRoomVoice(availableSeatIndex, request.RoomPlayerInfo.dissonanceUUID, connectionToClient);
				RoomRuleSettings_S2C roomRuleSettings_S2C = new RoomRuleSettings_S2C
				{
					IsCustomRules = (SingletonT<RoomRuleDataManager>.Instance.CurrentTab == ERoomRuleTab.Custom),
					RuleValues = SingletonT<RoomRuleDataManager>.Instance.GetRuleValuesSnapshot()
				};
				if (connectionToClient != NetworkServer.localConnection)
				{
					try
					{
						roomRuleSettings_S2C.NetworkModManifest = NetworkModManifest.CreatePayload(roomRuleSettings_S2C);
					}
					catch (Exception ex)
					{
						Debug.LogWarning("[Mods] 未能生成房间提示清单：" + ex.Message);
					}
				}
				connectionToClient.Send(roomRuleSettings_S2C);
				LocalConnectionToClient localConnection = NetworkServer.localConnection;
				if (localConnection != null && localConnection != connectionToClient)
				{
					RememberSteamPeer(roomPlayerInfo.NetData.SteamID);
				}
			}
		}
	}

	private async UniTask ResumeCampusJoin(Room room, NetworkConnectionToClient connection, JoinRoom_C2S request, UniTask<bool> arrival)
	{
		bool completed = await arrival;
		await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
		if (waitingForCampus.Remove(connection) && completed && NetworkServer.active && room == MonoSingletonT<RoomManager>.Instance.CurrentRoom && NetworkServer.connections.TryGetValue(connection.connectionId, out var value) && value == connection)
		{
			OnJoinRoomRequest(connection, request);
		}
	}

	private static void SendRoomExpressionStates(NetworkConnectionToClient connection, Dictionary<ulong, Unit> players)
	{
		foreach (KeyValuePair<ulong, Unit> player in players)
		{
			Unit value = player.Value;
			StudentExpressionComponent studentExpressionComponent = value?.GetComponent<StudentExpressionComponent>();
			if (value != null && value.isActived && value.IsStudent && studentExpressionComponent != null && studentExpressionComponent.IsActive)
			{
				connection.Send(studentExpressionComponent.CreateExpressionState());
			}
		}
	}

	private void OnRefAction(ref UnitDataNet arg)
	{
		arg.BodyMeshIndex = UnityEngine.Random.Range(1, 5);
	}

	private void OnLeaveRoomRequest(NetworkConnectionToClient connectionToClient, LeaveRoom_C2S requset)
	{
		if (!MonoSingletonT<UnitManager>.Instance.unitsDict.ContainsKey(requset.UID))
		{
			DebugUtil.LogE($"改Unit不存在，UnitUID={requset.UID}");
			return;
		}
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
		if (playerUIDByConnection != 0L && playerUIDByConnection == requset.UID)
		{
			MonoSingletonT<RoomManager>.Instance.RemoverPlayer(playerUIDByConnection);
		}
	}

	public void OnSetNameRequest(NetworkConnectionToClient connectionToClient, SetNameRequest_C2S request)
	{
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
		if (playerUIDByConnection != 0L && playerUIDByConnection != request.UID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UID);
		if (unitByUID != null)
		{
			RoleData data = unitByUID.GetData<RoleData>();
			if (data != null)
			{
				data.NetData.Name = request.Name;
			}
		}
		SetNameResponse_S2C message = new SetNameResponse_S2C
		{
			UID = request.UID,
			Name = request.Name
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connectionToClient);
		MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
	}

	public void OnPlayerChangeIdentifyRequest(NetworkConnectionToClient connectionToClient, PlayerChangeIdentifyRequest_C2S request)
	{
		if (NetRuntime.IsServer && request.UID != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UID);
			int targetID = (request.isTeacher ? request.teacherID : 2001);
			if (MonoSingletonT<ClassroomManager>.Instance.CanRequestChangeIdentify(unitByUID, targetID) && connectionToClient != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(request.UID) == connectionToClient)
			{
				ChangePlayerIdentifyOnServer(unitByUID, request.isTeacher, request.overridePos, request.teacherID);
			}
		}
	}

	public Unit ChangePlayerIdentifyOnServer(Unit unit, bool isTeacher, Vector3 overridePos = default(Vector3), int teacherID = 1001, bool waitForTeacherPlacement = false)
	{
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (!NetRuntime.IsServer || unit == null || !unit.isPlayer || !unit.isActived || currentRoom == null || !currentRoom.GetPlayers().ContainsKey(unit.UID))
		{
			return null;
		}
		NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(unit.UID);
		int num = ((!isTeacher) ? 2001 : ((teacherID == 1002) ? 1002 : 1001));
		if ((isTeacher && unit.IsTeacher && unit.ID == num) || (!isTeacher && unit.IsStudent))
		{
			return unit;
		}
		UnitDataNet oldNetData = unit.GetData<RoleData>().NetData;
		string playerID = unit.GetData<RoleData>().PlayerID;
		string playerName = unit.GetPlayerUnitName();
		TransformData data = unit.GetData<TransformData>();
		Vector3 vector = ((unit.transform != null) ? unit.Position : (data?.Position ?? oldNetData.Position));
		Vector3 rot = ((unit.transform != null) ? unit.Rotation : (data?.Rotation ?? oldNetData.Rotation));
		Unit unit2 = MonoSingletonT<UnitManager>.Instance.CreatePlayerDirectly(num, (overridePos == Vector3.zero) ? vector : overridePos, unit.isLocal, delegate(ref UnitDataNet reference)
		{
			OnRefAction(ref reference);
			reference.LastArrivedFloor = oldNetData.LastArrivedFloor;
			reference.HasArrivedFloor = oldNetData.HasArrivedFloor;
			reference.SteamID = oldNetData.SteamID;
			reference.Name = playerName;
			reference.WaitingForTeacherPlacement = waitForTeacherPlacement;
		}, rot, 0uL);
		if (unit2 == null)
		{
			return null;
		}
		unit2.GetData<RoleData>().PlayerID = playerID;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"切换身份 isTeacher={isTeacher}：：：UID {unit.UID}==>{unit2.UID}");
		}
		MonoSingletonT<RoomManager>.Instance.CurrentRoom.ChangeLinkedPlayerUnit(connectByPlayerUID, unit, unit2);
		unit.SyncBack();
		PlayerChangeIdentifyResponse_S2C playerChangeIdentifyResponse_S2C = new PlayerChangeIdentifyResponse_S2C
		{
			netData = unit2.GetData<RoleData>().NetData,
			isTeacher = isTeacher
		};
		if (connectByPlayerUID != null)
		{
			connectByPlayerUID.Send(playerChangeIdentifyResponse_S2C);
		}
		else
		{
			OnPlayerChangeIdentifyResponse(playerChangeIdentifyResponse_S2C);
		}
		OtherPlayerChangeIdentifyResponse_S2C message = new OtherPlayerChangeIdentifyResponse_S2C
		{
			netData = unit2.GetData<RoleData>().NetData,
			isTeacher = isTeacher
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connectByPlayerUID);
		MonoSingletonT<RoomManager>.Instance.PublishRoomSettings();
		return unit2;
	}

	private void ResetSteamRoster()
	{
		reportedSteamIds.Clear();
		pendingSteamIds.Clear();
		supportsSteamIdRecovery = false;
		nextSteamRosterCheck = (nextSteamIdQuery = 0f);
		lastPendingSteamIds = -1;
		waitingForSteam = false;
	}

	private void ScheduleSteamRosterCheck()
	{
		nextSteamRosterCheck = 0f;
	}

	private void RememberSteamPeer(ulong id)
	{
		if (IsIndividualSteamId(id) && !reportedSteamIds.Contains(id))
		{
			pendingSteamIds.Add(id);
		}
		ScheduleSteamRosterCheck();
	}

	private void OnSteamRosterClassState(EClassroomState state)
	{
		if (state == EClassroomState.Classing)
		{
			ScheduleSteamRosterCheck();
		}
	}

	internal void TickSteamRoster()
	{
		float unscaledTime = Time.unscaledTime;
		if (IsLeavingRoom || unscaledTime < nextSteamRosterCheck)
		{
			return;
		}
		nextSteamRosterCheck = unscaledTime + 3f;
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		Unit localPlayer = instance.localPlayer;
		if (localPlayer == null || localPlayer.backNextFrame)
		{
			return;
		}
		try
		{
			ulong num = ((SteamManager.CallbackPumpActive && SteamUser.BLoggedOn()) ? SteamUser.GetSteamID().m_SteamID : 0);
			if (!IsIndividualSteamId(num))
			{
				if (!waitingForSteam && DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI("[Room] Steam 同玩记录等待本机 Steam 登录，已入房名单将在就绪后核对。");
				}
				waitingForSteam = true;
				return;
			}
			waitingForSteam = false;
			if (NetworkServer.active && localPlayer.GetData<RoleData>().NetData.SteamID == 0L)
			{
				localPlayer.GetData<RoleData>().NetData.SteamID = num;
			}
			bool flag = supportsSteamIdRecovery && !NetworkServer.active && unscaledTime >= nextSteamIdQuery;
			int num2 = ReconcileSteamRoster(instance.playerList, localPlayer, num, SteamFriends.SetPlayedWith, flag ? new Action<ulong, ulong>(QueryRoomSteamId) : null);
			if (flag && num2 > 0)
			{
				nextSteamIdQuery = unscaledTime + 15f;
			}
			if (num2 != lastPendingSteamIds && DebugUtil.IsLogEnabled && (num2 > 0 || lastPendingSteamIds > 0))
			{
				DebugUtil.LogI($"[Room] Steam 同玩名单中等待账号 ID 的房员数：{num2}");
			}
			lastPendingSteamIds = num2;
		}
		catch (Exception ex)
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogW("[Room] Steam 同玩记录将在下一次核对时重试：" + ex.Message);
			}
		}
	}

	private int ReconcileSteamRoster(List<Unit> players, Unit local, ulong localId, Action<CSteamID> record, Action<ulong, ulong> query)
	{
		int num = 0;
		foreach (Unit player in players)
		{
			if (player != null && player.isActived && !player.backNextFrame && player.isPlayer)
			{
				ulong steamID = player.GetData<RoleData>().NetData.SteamID;
				if (!IsIndividualSteamId(steamID))
				{
					num++;
					query?.Invoke(player.UID, localId);
				}
				else if (player != local && !reportedSteamIds.Contains(steamID))
				{
					pendingSteamIds.Add(steamID);
				}
			}
		}
		if (pendingSteamIds.Count > 0)
		{
			pendingSteamIds.RemoveWhere((ulong id) =>
			{
				if (id == localId)
				{
					return true;
				}
				try
				{
					record(new CSteamID(id));
					reportedSteamIds.Add(id);
					if (DebugUtil.IsLogEnabled)
					{
						DebugUtil.LogI("[Room] 已为同房玩家调用 Steam SetPlayedWith。");
					}
					return true;
				}
				catch (Exception ex)
				{
					if (DebugUtil.IsLogEnabled)
					{
						DebugUtil.LogW("[Room] 同玩账号下次重试：" + ex.Message);
					}
					return false;
				}
			});
		}
		return num;
	}

	private static bool IsIndividualSteamId(ulong id)
	{
		CSteamID cSteamID = new CSteamID(id);
		if (cSteamID.IsValid())
		{
			return cSteamID.BIndividualAccount();
		}
		return false;
	}

	private static void QueryRoomSteamId(ulong target, ulong localId)
	{
		NetworkClient.Send(new RoomSteamIdQuery_C2S
		{
			PlayerUID = target,
			LocalSteamID = localId
		});
	}

	private void OnRoomSteamIdQuery(NetworkConnectionToClient connection, RoomSteamIdQuery_C2S request)
	{
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (connection == null || currentRoom == null)
		{
			return;
		}
		Dictionary<ulong, Unit> players = currentRoom.GetPlayers();
		if (players.TryGetValue(currentRoom.GetPlayerUIDByConnection(connection), out var value) && players.TryGetValue(request.PlayerUID, out var value2))
		{
			RoleData data = value.GetData<RoleData>();
			if (!IsIndividualSteamId(data.NetData.SteamID))
			{
				data.NetData.SteamID = ResolveMissingSteamId(connection, request.LocalSteamID);
			}
			ulong steamID = value2.GetData<RoleData>().NetData.SteamID;
			if (IsIndividualSteamId(steamID))
			{
				connection.Send(new RoomSteamId_S2C
				{
					PlayerUID = value2.UID,
					SteamID = steamID
				});
			}
		}
	}

	private static ulong ResolveMissingSteamId(NetworkConnectionToClient connection, ulong claimed)
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Local)
		{
			if (!IsIndividualSteamId(claimed))
			{
				return 0uL;
			}
			return claimed;
		}
		string text = MonoSingletonT<RoomManager>.Instance.GetLoginMessageHandler().GetKickIdentity(connection);
		if (text != null && text.StartsWith("steam:", StringComparison.Ordinal))
		{
			text = text.Substring(6);
		}
		if (!ulong.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || !IsIndividualSteamId(result))
		{
			return 0uL;
		}
		return result;
	}

	private void OnRoomSteamId(RoomSteamId_S2C response)
	{
		if (IsLeavingRoom || !supportsSteamIdRecovery || !IsIndividualSteamId(response.SteamID))
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.PlayerUID);
		if (unitByUID != null && unitByUID.isPlayer && !unitByUID.backNextFrame)
		{
			RoleData data = unitByUID.GetData<RoleData>();
			if (!IsIndividualSteamId(data.NetData.SteamID))
			{
				data.NetData.SteamID = response.SteamID;
				RememberSteamPeer(response.SteamID);
			}
		}
	}
}
