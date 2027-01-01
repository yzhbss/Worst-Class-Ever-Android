using System;
using System.Collections.Generic;
using System.Reflection;
using Cysharp.Threading.Tasks;
using Mirror;
using Steamworks;
using Unity.Sync.Relay.Transport.Mirror;
using UnityEngine;

public class RoomManager : MonoSingletonT<RoomManager>
{
	private sealed class RoomSettingsUpdate
	{
		public string RoomName { get; set; }

		public int PlayerLimit { get; set; }

		public bool IsPrivate { get; set; }

		public int Revision { get; set; }

		public int InFlightPlayerLimit { get; set; }

		public UniTaskCompletionSource<(bool Saved, Exception Error)> Completion { get; } = new UniTaskCompletionSource<(bool, Exception)>();
	}

	private readonly Dictionary<ENetMessageHandlerType, INetMessageHandler> mNetMessageHandlers = new Dictionary<ENetMessageHandlerType, INetMessageHandler>();

	public const int DEFAULT_ROOM_PLAYERS = 8;

	public const int MAX_ROOM_PLAYERS = 8;

	private NetworkConnection mConnect;

	private Room mCurrentRoom;

	private RoomSettingsUpdate mSettingsUpdate;

	private readonly HashSet<string> mKickedPlayerIDs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<NetworkConnectionToClient> mPendingKickConnections = new HashSet<NetworkConnectionToClient>();

	private readonly Dictionary<int, RoomVoiceState> mRoomVoiceStates = new Dictionary<int, RoomVoiceState>();

	private readonly Dictionary<NetworkConnection, string> mConnectionVoiceIDs = new Dictionary<NetworkConnection, string>();

	private readonly HashSet<string> mMutedRoomVoiceIds = new HashSet<string>(StringComparer.Ordinal);

	private int mSettingsSession;

	private int mPendingPlayerLimit = 8;

	public bool CreatePlayersComplete { get; set; }

	public int PlayerLimit { get; private set; } = 8;

	public Room CurrentRoom => mCurrentRoom;

	public bool IsReadyForJoin
	{
		get
		{
			if (!NetworkServer.active || mCurrentRoom == null || !CreatePlayersComplete || MonoSingletonT<SceneManager>.Instance.IsChangingScene || !SceneHelper.CurSceneIsRoom() || NetworkServer.localConnection == null)
			{
				return false;
			}
			ulong playerUIDByConnection = mCurrentRoom.GetPlayerUIDByConnection(NetworkServer.localConnection);
			if (playerUIDByConnection != 0L && mCurrentRoom.GetPlayers().TryGetValue(playerUIDByConnection, out var value) && value != null)
			{
				return value.isPlayer;
			}
			return false;
		}
	}

	public bool IsUpdatingSettings => mSettingsUpdate != null;

	public string PendingRoomName => mSettingsUpdate?.RoomName ?? MonoSingletonT<NetManager>.Instance.RoomName;

	public int PendingPlayerLimit => mSettingsUpdate?.PlayerLimit ?? PlayerLimit;

	public bool PendingIsPrivate => mSettingsUpdate?.IsPrivate ?? MonoSingletonT<NetManager>.Instance.IsPrivateRoom;

	public bool ClassBellHostOnly { get; private set; }

	internal int SettingsSession => mSettingsSession;

	public event Action RoomSettingsChanged;

	public void InitClient()
	{
		RegisterClientMessageHandlers();
	}

	public void UnInitClient()
	{
		ResetRoomSettings();
		UnRegisterClientMessageHandlers();
		CreatePlayersComplete = false;
		GetRoomMessageHandler().ResetClientCreatePlayersState();
	}

	private void RegisterClientMessageHandlers()
	{
		RegisterClientNetMessageHandlers();
	}

	private void UnRegisterClientMessageHandlers()
	{
		UnRegisterClientNetMessageHandlers();
	}

	public void SendToServer<T>(T message, int channelId = 0) where T : struct, NetworkMessage
	{
		NetworkClient.Send(message, channelId);
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (CreatePlayersComplete && NetworkClient.isConnected)
		{
			GetRoomMessageHandler()?.TickSteamRoster();
		}
	}

	public void CreateRoomPlayers()
	{
		CreatePlayersComplete = false;
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			int num = 2;
			MonoSingletonT<ClassroomManager>.Instance.currentFloor = num;
			Unit unit = null;
			(Vector3, Vector3) playerRoomInitPosition = GetPlayerRoomInitPosition(0, num);
			ulong uid = UnitUID.Compose(mCurrentRoom.GetJoinIdBySeatIndex(0), 1u);
			unit = MonoSingletonT<UnitManager>.Instance.CreatePlayerDirectly(2001, playerRoomInitPosition.Item1, isLocal: true, OnRefAction, playerRoomInitPosition.Item2, uid, loadModelImmediately: false);
			if (unit == null || !mCurrentRoom.AddPlayer(unit, NetworkServer.localConnection, 0))
			{
				throw new InvalidOperationException("房主玩家实体初始化失败，UID 冲突或入房编号无效。");
			}
			unit.RecordElevatorArrival(num);
			unit.SetRotation(playerRoomInitPosition.Item2);
			RegisterRoomVoice(0, MonoSingletonT<VoiceManager>.Instance.LocalPlayerId);
			CreatePlayersComplete = true;
			MonoSingletonT<VoiceManager>.Instance.EnterRoom();
		}
		else
		{
			GetRoomMessageHandler().BeginClientCreatePlayersWait();
			GetRoomMessageHandler().SendEnterRoomRequest(default);
		}
	}

	private void OnRefAction(ref UnitDataNet arg)
	{
		arg.BodyMeshIndex = UnityEngine.Random.Range(1, 5);
		arg.SteamID = (SteamManager.Initialized ? SteamUser.GetSteamID().m_SteamID : 0);
	}

	public void LeaveRoom()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<NetManager>.Instance.RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
			LeaveRoomHost();
		}
		else
		{
			GetRoomMessageHandler().LeaveRoomClient();
		}
	}

	public void EnterLevelScene(int sceneID)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			DebugUtil.LogE("主机玩家才能进入关卡");
			return;
		}
		EnterLevelSceneResponse enterLevelSceneResponse = new EnterLevelSceneResponse
		{
			SceneID = sceneID
		};
		List<LevelPlayerInitData> list = new List<LevelPlayerInitData>();
		foreach (Unit value in mCurrentRoom.GetPlayers().Values)
		{
			if (value != null)
			{
				LevelPlayerInitData item = default;
				(Vector3, Vector3) playerLevelInitPosition = GetPlayerLevelInitPosition(mCurrentRoom.GetPlayerSeatIndex(value.UID), sceneID);
				item.UID = value.UID;
				(item.Position, item.Rotation) = playerLevelInitPosition;
				list.Add(item);
			}
		}
		enterLevelSceneResponse.PlayerInitData = list;
		GetRoomMessageHandler().OnEnterLevelSceneResponse(enterLevelSceneResponse);
		BroadcastToAllExceptHost(enterLevelSceneResponse);
	}

	public void LeaveLevelScene()
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			DebugUtil.LogE("主机玩家才能离开room");
			return;
		}
		LeaveLevelSceneResponse leaveLevelSceneResponse = default;
		List<RoomPlayerBackData> list = new List<RoomPlayerBackData>();
		foreach (Unit value in mCurrentRoom.GetPlayers().Values)
		{
			if (value != null)
			{
				list.Add(new RoomPlayerBackData
				{
					UID = value.UID,
					Position = value.BornPosition
				});
			}
		}
		leaveLevelSceneResponse.RoomPlayerBackData = list;
		GetRoomMessageHandler().OnLeaveLevelSceneResponse(leaveLevelSceneResponse);
		BroadcastToAllExceptHost(leaveLevelSceneResponse);
	}

	public void ChangeIdentify(bool isTeacher, int teacherID = 1001, Vector3 overridePos = default(Vector3))
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		int targetID = (isTeacher ? teacherID : 2001);
		if (MonoSingletonT<ClassroomManager>.Instance.CanRequestChangeIdentify(localPlayer, targetID))
		{
			PlayerChangeIdentifyRequest_C2S playerChangeIdentifyRequest_C2S = new PlayerChangeIdentifyRequest_C2S
			{
				UID = localPlayer.UID,
				isTeacher = isTeacher,
				teacherID = teacherID,
				overridePos = overridePos
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				GetRoomMessageHandler().OnPlayerChangeIdentifyRequest(NetworkServer.localConnection, playerChangeIdentifyRequest_C2S);
			}
			else
			{
				NetworkClient.Send(playerChangeIdentifyRequest_C2S);
			}
		}
	}

	public LoginMessageHandler GetLoginMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Login) as LoginMessageHandler;
	}

	public RoomMessageHandler GetRoomMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Room) as RoomMessageHandler;
	}

	public UnitMessageHandler GetUnitMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Unit) as UnitMessageHandler;
	}

	public AnimationMessageHandler GetAnimationMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Animation) as AnimationMessageHandler;
	}

	public AudioMessageHandler GetAudioMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Audio) as AudioMessageHandler;
	}

	public SkillMessageHandler GetSkillMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Skill) as SkillMessageHandler;
	}

	public ClassroomMessageHandler GetClassroomMessageHandler()
	{
		return mNetMessageHandlers.GetValueOrDefault(ENetMessageHandlerType.Classroom) as ClassroomMessageHandler;
	}

	private void RegisterClientNetMessageHandlers()
	{
		foreach (INetMessageHandler value in mNetMessageHandlers.Values)
		{
			value.RegisterClientMessageHandlers();
		}
	}

	private void UnRegisterClientNetMessageHandlers()
	{
		foreach (INetMessageHandler value in mNetMessageHandlers.Values)
		{
			value.UnRegisterClientMessageHandlers();
		}
	}

	private void RegisterServerNetMessageHandlers()
	{
		foreach (INetMessageHandler value in mNetMessageHandlers.Values)
		{
			value.RegisterServerMessageHandlers();
		}
	}

	private void UnRegisterServerNetMessageHandlers()
	{
		foreach (INetMessageHandler value in mNetMessageHandlers.Values)
		{
			value.UnRegisterServerMessageHandlers();
		}
	}

	private void CollectNetMessageHandlers()
	{
		if (mNetMessageHandlers.Count > 0)
		{
			return;
		}
		Assembly[] assemblies = GameRoot.Inst.Assemblies;
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type[] assemblyTypes = GetAssemblyTypes(assemblies[i]);
			foreach (Type type in assemblyTypes)
			{
				if (type.IsAbstract || type.IsInterface || !(Attribute.GetCustomAttribute(type, typeof(NetMessageHandlerAttribute)) is NetMessageHandlerAttribute netMessageHandlerAttribute))
				{
					continue;
				}
				if (!typeof(INetMessageHandler).IsAssignableFrom(type))
				{
					DebugUtil.LogE("[RoomManager] " + type.Name + " has NetMessageHandlerAttribute but does not implement INetMessageHandler");
					continue;
				}
				if (netMessageHandlerAttribute.HandlerType == ENetMessageHandlerType.None)
				{
					DebugUtil.LogE("[RoomManager] " + type.Name + " has invalid NetMessageHandler type");
					continue;
				}
				INetMessageHandler netMessageHandler = GetNetMessageHandler(type);
				if (netMessageHandler != null)
				{
					if (mNetMessageHandlers.ContainsKey(netMessageHandlerAttribute.HandlerType))
					{
						DebugUtil.LogE($"[RoomManager] duplicate NetMessageHandler type:{netMessageHandlerAttribute.HandlerType}, handler:{type.Name}");
					}
					else
					{
						mNetMessageHandlers.Add(netMessageHandlerAttribute.HandlerType, netMessageHandler);
					}
				}
			}
		}
	}

	private static Type[] GetAssemblyTypes(Assembly assembly)
	{
		try
		{
			return assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			return Array.FindAll(ex.Types, (Type type) => type != null);
		}
	}

	private static INetMessageHandler GetNetMessageHandler(Type handlerType)
	{
		PropertyInfo property = handlerType.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.FlattenHierarchy);
		if (property != null)
		{
			return property.GetValue(null) as INetMessageHandler;
		}
		return Activator.CreateInstance(handlerType) as INetMessageHandler;
	}

	protected override void OnInit()
	{
		base.OnInit();
		CollectNetMessageHandlers();
	}

	public void InitServer()
	{
		InitServerRoom();
	}

	public void UnInitServer()
	{
		ResetRoomSettings();
		UnRegisterServerMessageHandlers();
		mCurrentRoom?.Clear();
		mCurrentRoom = null;
		CreatePlayersComplete = false;
	}

	private void RegisterServerMessageHandlers()
	{
		RegisterServerNetMessageHandlers();
	}

	private void UnRegisterServerMessageHandlers()
	{
		UnRegisterServerNetMessageHandlers();
	}

	private void InitServerRoom()
	{
		CreatePlayersComplete = false;
		ResetRoomSettings();
		RegisterServerMessageHandlers();
		mCurrentRoom = new Room(10001, 8, PlayerLimit);
		if (!mCurrentRoom.TryAllocatePlayerUID(0, out var _) || !MonoSingletonT<UnitManager>.Instance.TryBeginUIDSession(mCurrentRoom.GetJoinIdBySeatIndex(0)))
		{
			throw new InvalidOperationException("无法初始化房主实体 UID。");
		}
		MsgCenter.Broadcast(MsgID.OnLoadGameWorldData);
	}

	public bool RoomIsFull()
	{
		if (mCurrentRoom != null)
		{
			return mCurrentRoom.PlayerCount >= Mathf.Min(mCurrentRoom.PlayerLimit, mPendingPlayerLimit);
		}
		return true;
	}

	public ulong GetPlayerUIDByConnection(NetworkConnectionToClient connectionToClient)
	{
		return mCurrentRoom?.GetPlayerUIDByConnection(connectionToClient) ?? 0;
	}

	public NetworkConnectionToClient GetConnectByPlayerUID(ulong playerUID)
	{
		return mCurrentRoom.GetConnectByPlayerUID(playerUID);
	}

	public void BroadcastToAll<T>(T message) where T : struct, NetworkMessage
	{
		if (mCurrentRoom != null)
		{
			mCurrentRoom.BroadcastToAll(message);
		}
	}

	public void BroadcastToAllExcept<T>(T message, NetworkConnectionToClient connection, bool includeHost = true, int channelId = 0) where T : struct, NetworkMessage
	{
		if (mCurrentRoom != null)
		{
			mCurrentRoom.BroadcastAllExcept(message, connection, includeHost, channelId);
		}
	}

	public void BroadcastToAllExceptHost<T>(T message, int channelId = 0) where T : struct, NetworkMessage
	{
		if (mCurrentRoom != null)
		{
			mCurrentRoom.BroadcastToAllExceptHost(message, channelId);
		}
	}

	public void SendToClientByUID<T>(ulong uid, T message, int channelId = 0) where T : struct, NetworkMessage
	{
		NetworkConnectionToClient connectByPlayerUID = mCurrentRoom.GetConnectByPlayerUID(uid);
		if (connectByPlayerUID == null)
		{
			DebugUtil.LogE($"[SendToClientByUID] fail,uid:{uid}找不到对应的连接");
		}
		else
		{
			connectByPlayerUID.Send(message, channelId);
		}
	}

	public void SendToClient<T>(NetworkConnectionToClient client, T message, int channelId = 0) where T : struct, NetworkMessage
	{
		client.Send(message, channelId);
	}

	private void LeaveRoomHost()
	{
		DebugUtil.LogI("客户端房间的请求");
		RemoverPlayer(MonoSingletonT<UnitManager>.Instance.localPlayer.UID);
	}

	public void RemoverPlayer(ulong playerUID)
	{
		mCurrentRoom.RemovePlayer(playerUID);
	}

	public void RemoverPlayer(NetworkConnectionToClient connectionToClient)
	{
		mCurrentRoom.RemovePlayer(connectionToClient);
	}

	public bool IsSingleRoom()
	{
		if (mCurrentRoom == null)
		{
			return false;
		}
		return mCurrentRoom.PlayerCount == 1;
	}

	public (Vector3, Vector3) GetPlayerRoomInitPosition(int seatIndex, int floor = 2)
	{
		ClassroomConfig classroomConfig = UnityEngine.Object.FindFirstObjectByType<ClassroomConfig>();
		ClassroomItem classroomItem = ((classroomConfig != null) ? classroomConfig.GetClassroomByFloor(floor) : null);
		if (classroomItem == null || classroomItem.studentPos == null)
		{
			Debug.LogError($"未配置第 {floor} 层的学生出生点。");
			return (Vector3.zero, Vector3.zero);
		}
		int num = ((seatIndex >= 0 && seatIndex <= 7) ? seatIndex : 0);
		int num2 = ((classroomItem.floorIndex == 2) ? (-(num % 2)) : (num % 2));
		Vector3 vector = new Vector3(num2, 0f, num / 2);
		return (classroomItem.studentPos.position + vector, Vector3.zero);
	}

	private (Vector3, Vector3) GetPlayerLevelInitPosition(int seatIndex, int sceneID)
	{
		return seatIndex switch
		{
			0 => (new Vector3(-6f, 0.2f, 0f), Vector3.zero), 
			1 => (new Vector3(-7f, 0.2f, 0f), Vector3.zero), 
			2 => (new Vector3(-6f, 0.2f, 1f), Vector3.zero), 
			3 => (new Vector3(-7f, 0.2f, 1f), Vector3.zero), 
			4 => (new Vector3(-6f, 0.2f, 2f), Vector3.zero), 
			5 => (new Vector3(-7f, 0.2f, 2f), Vector3.zero), 
			6 => (new Vector3(-6f, 0.2f, 3f), Vector3.zero), 
			7 => (new Vector3(-7f, 0.2f, 3f), Vector3.zero), 
			_ => (Vector3.zero, Vector3.zero), 
		};
	}

	protected override void OnSingletonDestroy()
	{
		ResetRoomSettings();
		base.OnSingletonDestroy();
	}

	public void RegisterRoomVoiceConnection(NetworkConnection connection, string voiceID)
	{
		if (!NetworkServer.active || connection == null || string.IsNullOrEmpty(voiceID) || VoiceManager.UsesIndependentVoice || Transport.active is RelayTransportMirror)
		{
			return;
		}
		if (GameRoot.Inst != null && GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			if (connection == NetworkClient.connection)
			{
				connection = NetworkServer.localConnection;
			}
			if (!MonoSingletonT<NetManager>.IsSingletonActive() || !MonoSingletonT<NetManager>.Instance.CanUseEdgegapVoice(connection))
			{
				return;
			}
		}
		mConnectionVoiceIDs[connection] = voiceID;
		if (mCurrentRoom != null && connection is NetworkConnectionToClient networkConnectionToClient)
		{
			int playerSeatIndex = mCurrentRoom.GetPlayerSeatIndex(mCurrentRoom.GetPlayerUIDByConnection(networkConnectionToClient));
			if (playerSeatIndex >= 0)
			{
				RegisterRoomVoice(playerSeatIndex, voiceID, networkConnectionToClient);
			}
		}
	}

	public void ForgetRoomVoiceConnection(NetworkConnection connection)
	{
		if (connection != null)
		{
			mConnectionVoiceIDs.Remove(connection);
		}
		if (connection is NetworkConnectionToClient item)
		{
			mPendingKickConnections.Remove(item);
		}
	}

	public void NotifyRoomSettingsChanged()
	{
		RoomSettingsChanged?.Invoke();
	}

	public bool TrySetClassBellHostOnly(bool hostOnly)
	{
		if (!NetRuntime.IsServer || !MonoSingletonT<NetManager>.Instance.IsHost() || mCurrentRoom == null || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.BeforeClass)
		{
			return false;
		}
		if (ClassBellHostOnly == hostOnly)
		{
			return true;
		}
		ClassBellHostOnly = hostOnly;
		PublishRoomSettings();
		return true;
	}

	public async UniTask<bool> UpdateRoomSettingsAsync(string roomName = null, int? playerLimit = null, bool? isPrivate = null)
	{
		return (await SubmitRoomSettingsAsync(roomName, playerLimit, isPrivate)).Item1;
	}

	internal UniTask<(bool Saved, Exception Error)> SubmitRoomSettingsAsync(string roomName, int? playerLimit, bool? isPrivate)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || mCurrentRoom == null)
		{
			return UniTask.FromResult<(bool, Exception)>((false, null));
		}
		string text = ((roomName == null) ? PendingRoomName : roomName.Trim());
		if (string.IsNullOrEmpty(text))
		{
			return UniTask.FromResult<(bool, Exception)>((false, null));
		}
		int num = Math.Min(mCurrentRoom.MaxPlayers, Math.Max(1, playerLimit ?? PendingPlayerLimit));
		bool flag = isPrivate ?? PendingIsPrivate;
		if (text == PendingRoomName && num == PendingPlayerLimit && flag == PendingIsPrivate)
		{
			if (mSettingsUpdate == null)
			{
				return UniTask.FromResult<(bool, Exception)>((true, null));
			}
			return mSettingsUpdate.Completion.Task;
		}
		bool num2 = mSettingsUpdate == null;
		RoomSettingsUpdate roomSettingsUpdate = mSettingsUpdate ?? new RoomSettingsUpdate
		{
			InFlightPlayerLimit = PlayerLimit
		};
		roomSettingsUpdate.RoomName = text;
		roomSettingsUpdate.PlayerLimit = num;
		roomSettingsUpdate.IsPrivate = flag;
		roomSettingsUpdate.Revision++;
		mSettingsUpdate = roomSettingsUpdate;
		mPendingPlayerLimit = Math.Min(roomSettingsUpdate.InFlightPlayerLimit, roomSettingsUpdate.PlayerLimit);
		Room room = mCurrentRoom;
		int session = mSettingsSession;
		NotifyRoomSettingsChanged();
		if (num2)
		{
			ProcessRoomSettingsUpdatesAsync(roomSettingsUpdate, room, session).Forget();
		}
		return roomSettingsUpdate.Completion.Task;
	}

	private async UniTask ProcessRoomSettingsUpdatesAsync(RoomSettingsUpdate update, Room room, int session)
	{
		(bool Saved, Exception Error) result = default;
		try
		{
			while (session == mSettingsSession && room == mCurrentRoom && MonoSingletonT<NetManager>.Instance.IsHost())
			{
				string roomName = update.RoomName;
				int playerLimit = Math.Min(room.MaxPlayers, Math.Max(1, update.PlayerLimit));
				bool isPrivate = update.IsPrivate;
				int revision = update.Revision;
				update.PlayerLimit = playerLimit;
				update.InFlightPlayerLimit = playerLimit;
				mPendingPlayerLimit = playerLimit;
				if (roomName == MonoSingletonT<NetManager>.Instance.RoomName && playerLimit == PlayerLimit && isPrivate == MonoSingletonT<NetManager>.Instance.IsPrivateRoom)
				{
					result = (Saved: true, Error: null);
					break;
				}
				(bool, Exception) tuple = await MonoSingletonT<NetManager>.Instance.SaveRoomSettingsAsync(roomName, playerLimit, isPrivate);
				if (session != mSettingsSession || room != mCurrentRoom || !MonoSingletonT<NetManager>.Instance.IsHost())
				{
					break;
				}
				if (tuple.Item1)
				{
					room.SetPlayerLimit(playerLimit);
					PlayerLimit = room.PlayerLimit;
					MonoSingletonT<NetManager>.Instance.SetRoomName(roomName);
					MonoSingletonT<NetManager>.Instance.SetPrivateRoom(isPrivate);
					PublishRoomSettings();
				}
				if (revision == update.Revision)
				{
					result = tuple;
					break;
				}
			}
		}
		catch (Exception ex)
		{
			DebugUtil.LogE("[RoomSettings] 连续更新房间设置失败：" + ex.Message);
		}
		finally
		{
			bool num = session == mSettingsSession && mSettingsUpdate == update;
			if (num)
			{
				mSettingsUpdate = null;
				mPendingPlayerLimit = PlayerLimit;
			}
			update.Completion.TrySetResult(result);
			if (num)
			{
				NotifyRoomSettingsChanged();
			}
		}
	}

	public void RegisterRoomVoice(int seatIndex, string voiceID, NetworkConnection connection = null)
	{
		if (NetworkServer.active && seatIndex >= 0)
		{
			string value;
			if (VoiceManager.UsesIndependentVoice || Transport.active is RelayTransportMirror)
			{
				voiceID = (TryGetUOSRoomVoiceId(seatIndex, connection, out var voiceId) ? voiceId : string.Empty);
			}
			else if (connection != null && mConnectionVoiceIDs.TryGetValue(connection, out value))
			{
				voiceID = value;
			}
			mRoomVoiceStates.TryGetValue(seatIndex, out var value2);
			value2.SeatIndex = seatIndex;
			value2.VoiceID = voiceID ?? string.Empty;
			mRoomVoiceStates[seatIndex] = value2;
			PublishRoomSettings();
		}
	}

	private bool TryGetUOSRoomVoiceId(int seatIndex, NetworkConnection connection, out string voiceId)
	{
		voiceId = string.Empty;
		if (mCurrentRoom == null || !(Transport.active is RelayTransportMirror { Room: not null } relayTransportMirror))
		{
			return false;
		}
		NetworkConnectionToClient networkConnectionToClient = connection as NetworkConnectionToClient;
		if (networkConnectionToClient == null)
		{
			if (connection != null || seatIndex != 0)
			{
				return false;
			}
			networkConnectionToClient = NetworkServer.localConnection;
		}
		if (networkConnectionToClient == null)
		{
			return false;
		}
		bool flag = networkConnectionToClient == NetworkServer.localConnection;
		if (flag != (seatIndex == 0))
		{
			return false;
		}
		if (!flag && (!NetworkServer.connections.TryGetValue(networkConnectionToClient.connectionId, out var value) || value != networkConnectionToClient))
		{
			return false;
		}
		ulong playerUIDByConnection = mCurrentRoom.GetPlayerUIDByConnection(networkConnectionToClient);
		if (playerUIDByConnection == 0L || mCurrentRoom.GetPlayerSeatIndex(playerUIDByConnection) != seatIndex)
		{
			return false;
		}
		uint transportId;
		if (flag)
		{
			if (relayTransportMirror.Player == null || relayTransportMirror.Player.TransportId == 0 || relayTransportMirror.Room.MasterClientID != relayTransportMirror.Player.TransportId)
			{
				return false;
			}
			transportId = relayTransportMirror.Player.TransportId;
		}
		else
		{
			if (networkConnectionToClient.connectionId == 0)
			{
				return false;
			}
			transportId = (uint)networkConnectionToClient.connectionId;
		}
		if (!UOSRoomVoiceIdentity.TryResolve(relayTransportMirror.Room, MonoSingletonT<NetManager>.Instance.UOSRoomUUID, transportId, out voiceId))
		{
			return false;
		}
		if (flag && !string.Equals(voiceId, relayTransportMirror.Player.ID, StringComparison.Ordinal))
		{
			voiceId = string.Empty;
			return false;
		}
		return true;
	}

	public void RemoveRoomVoice(int seatIndex)
	{
		if (mRoomVoiceStates.Remove(seatIndex))
		{
			RefreshVoiceOverrides();
			PublishRoomSettings();
		}
	}

	public void TogglePlayerVoiceMute(ulong playerUID)
	{
		if (CanMuteRoomPlayer(playerUID))
		{
			string roomPlayerVoiceId = GetRoomPlayerVoiceId(playerUID);
			if (!mMutedRoomVoiceIds.Remove(roomPlayerVoiceId))
			{
				mMutedRoomVoiceIds.Add(roomPlayerVoiceId);
			}
			RefreshVoiceOverrides();
			NotifyRoomSettingsChanged();
		}
	}

	public bool CanMuteRoomPlayer(ulong playerUID)
	{
		if (playerUID != 0L && playerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			return !string.IsNullOrEmpty(GetRoomPlayerVoiceId(playerUID));
		}
		return false;
	}

	private string GetRoomPlayerVoiceId(ulong playerUID)
	{
		foreach (RoomVoiceState value in mRoomVoiceStates.Values)
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost() ? (mCurrentRoom?.GetPlayerSeatIndex(playerUID) == value.SeatIndex) : (value.PlayerUID == playerUID))
			{
				return value.VoiceID;
			}
		}
		return null;
	}

	public bool IsPlayerVoiceMuted(ulong playerUID)
	{
		string roomPlayerVoiceId = GetRoomPlayerVoiceId(playerUID);
		if (!string.IsNullOrEmpty(roomPlayerVoiceId))
		{
			return mMutedRoomVoiceIds.Contains(roomPlayerVoiceId);
		}
		return false;
	}

	public Unit FindVoicePlayer(string voiceId)
	{
		foreach (RoomVoiceState value in mRoomVoiceStates.Values)
		{
			if (value.VoiceID != voiceId)
			{
				continue;
			}
			foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
			{
				if (player != null && player.isActived && (MonoSingletonT<NetManager>.Instance.IsHost() ? (mCurrentRoom?.GetPlayerSeatIndex(player.UID) == value.SeatIndex) : (player.UID == value.PlayerUID)))
				{
					return player;
				}
			}
		}
		return null;
	}

	public bool IsRoomHostPlayer(ulong playerUID)
	{
		if (playerUID == 0L)
		{
			return false;
		}
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return playerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		}
		if (mRoomVoiceStates.TryGetValue(0, out var value))
		{
			return value.PlayerUID == playerUID;
		}
		return false;
	}

	public bool CanManageRoomPlayer(ulong playerUID)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || mCurrentRoom == null || playerUID == 0L)
		{
			return false;
		}
		NetworkConnectionToClient connectByPlayerUID = mCurrentRoom.GetConnectByPlayerUID(playerUID);
		if (connectByPlayerUID != null && connectByPlayerUID != NetworkServer.localConnection)
		{
			return playerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		}
		return false;
	}

	public void KickRoomPlayer(ulong playerUID)
	{
		if (!CanManageRoomPlayer(playerUID))
		{
			return;
		}
		NetworkConnectionToClient connectByPlayerUID = mCurrentRoom.GetConnectByPlayerUID(playerUID);
		string kickIdentity = GetLoginMessageHandler().GetKickIdentity(connectByPlayerUID);
		if (string.IsNullOrEmpty(kickIdentity))
		{
			DebugUtil.LogE("[RoomSettings] 无法取得玩家登录身份，取消踢出。");
			return;
		}
		mKickedPlayerIDs.Add(kickIdentity);
		NotifyRoomKick(connectByPlayerUID, isRejoin: false);
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			MonoSingletonT<NetManager>.Instance.KickEdgegapConnection(connectByPlayerUID);
		}
	}

	public bool IsPlayerKicked(string playerID)
	{
		if (!string.IsNullOrEmpty(playerID))
		{
			return mKickedPlayerIDs.Contains(playerID);
		}
		return false;
	}

	public void NotifyRoomKick(NetworkConnectionToClient connection, bool isRejoin)
	{
		if (ScheduleRoomKickDisconnect(connection))
		{
			connection.Send(new RoomKicked_S2C
			{
				IsRejoin = isRejoin
			});
		}
	}

	public bool ScheduleRoomKickDisconnect(NetworkConnectionToClient connection)
	{
		if (!NetworkServer.active || connection == null || connection == NetworkServer.localConnection || !mPendingKickConnections.Add(connection))
		{
			return false;
		}
		DisconnectPendingRoomKickAsync(connection, mSettingsSession).Forget();
		return true;
	}

	private void CompleteRoomKick(NetworkConnectionToClient connection)
	{
		if (connection != null && mPendingKickConnections.Remove(connection) && NetworkServer.active && NetworkServer.connections.TryGetValue(connection.connectionId, out var value) && value == connection)
		{
			connection.Disconnect();
		}
	}

	private async UniTask DisconnectPendingRoomKickAsync(NetworkConnectionToClient connection, int session)
	{
		await UniTask.Delay(TimeSpan.FromSeconds(3.0), DelayType.Realtime);
		if (session == mSettingsSession)
		{
			CompleteRoomKick(connection);
		}
	}

	public void PublishRoomSettings()
	{
		if (!NetworkServer.active || mCurrentRoom == null)
		{
			return;
		}
		List<RoomVoiceState> list = new List<RoomVoiceState>(mRoomVoiceStates.Count);
		PlayerLimit = mCurrentRoom.PlayerLimit;
		foreach (KeyValuePair<ulong, Unit> player in mCurrentRoom.GetPlayers())
		{
			int playerSeatIndex = mCurrentRoom.GetPlayerSeatIndex(player.Key);
			if (mRoomVoiceStates.TryGetValue(playerSeatIndex, out var value))
			{
				value.PlayerUID = player.Key;
				list.Add(value);
			}
		}
		RoomSettings_S2C message = new RoomSettings_S2C
		{
			RoomName = MonoSingletonT<NetManager>.Instance.RoomName,
			IsPrivate = MonoSingletonT<NetManager>.Instance.IsPrivateRoom,
			PlayerLimit = mCurrentRoom.PlayerLimit,
			Players = list,
			ClassBellHostOnly = ClassBellHostOnly
		};
		RefreshVoiceOverrides();
		BroadcastToAllExceptHost(message);
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
		{
			BroadcastToAllExceptHost(new UOSInviteCredentials_S2C
			{
				RoomUuid = MonoSingletonT<NetManager>.Instance.UOSRoomUUID,
				RoomCode = MonoSingletonT<NetManager>.Instance.UOSRoomCode,
				JoinCode = MonoSingletonT<NetManager>.Instance.UOSJoinCode
			});
		}
		NotifyRoomSettingsChanged();
	}

	public void ApplyRoomSettings(RoomSettings_S2C snapshot)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		MonoSingletonT<NetManager>.Instance.SetRoomName(snapshot.RoomName);
		MonoSingletonT<NetManager>.Instance.SetPrivateRoom(snapshot.IsPrivate);
		PlayerLimit = snapshot.PlayerLimit;
		ClassBellHostOnly = snapshot.ClassBellHostOnly;
		mRoomVoiceStates.Clear();
		if (snapshot.Players != null)
		{
			foreach (RoomVoiceState player in snapshot.Players)
			{
				mRoomVoiceStates[player.SeatIndex] = player;
			}
		}
		RefreshVoiceOverrides();
		NotifyRoomSettingsChanged();
	}

	private void RefreshVoiceOverrides()
	{
		MonoSingletonT<VoiceManager>.Instance.ApplyRoomMutes(mMutedRoomVoiceIds);
	}

	private void ReleaseVoiceOverrides()
	{
		mMutedRoomVoiceIds.Clear();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.ClearRoomMutes();
		}
	}

	private void ResetRoomSettings()
	{
		mSettingsSession++;
		RoomSettingsUpdate roomSettingsUpdate = mSettingsUpdate;
		mSettingsUpdate = null;
		mPendingPlayerLimit = 8;
		PlayerLimit = 8;
		ClassBellHostOnly = false;
		mKickedPlayerIDs.Clear();
		mPendingKickConnections.Clear();
		ReleaseVoiceOverrides();
		mRoomVoiceStates.Clear();
		mConnectionVoiceIDs.Clear();
		roomSettingsUpdate?.Completion.TrySetResult(default);
		NotifyRoomSettingsChanged();
	}
}
