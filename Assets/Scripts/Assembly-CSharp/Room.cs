using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using UnityEngine.Pool;

public class Room
{
	private Dictionary<ulong, Unit> mPlayers = new Dictionary<ulong, Unit>();

	private Dictionary<ulong, NetworkConnectionToClient> mPlayerConnections = new Dictionary<ulong, NetworkConnectionToClient>();

	private readonly Dictionary<NetworkConnectionToClient, ulong> mPlayerUIDByConnection = new Dictionary<NetworkConnectionToClient, ulong>();

	private Dictionary<ulong, int> mPlayerSeats = new Dictionary<ulong, int>();

	private readonly Dictionary<int, uint> mSeatJoinIds = new Dictionary<int, uint>();

	private uint mLastJoinId;

	private List<NetworkConnectionToClient> mCacheConnecntion = new List<NetworkConnectionToClient>();

	private ulong mHostPlayerId;

	public int RoomID { get; private set; }

	public int MaxPlayers { get; private set; }

	public int PlayerLimit { get; private set; }

	public int PlayerCount => mPlayers.Count;

	public Room(int roomId, int maxPlayers, int playerLimit)
	{
		RoomID = roomId;
		MaxPlayers = maxPlayers;
		SetPlayerLimit(playerLimit);
	}

	public bool TryAllocatePlayerUID(int seatIndex, out ulong playerUID)
	{
		playerUID = 0uL;
		if (RoomID < 0 || seatIndex < 0 || seatIndex >= MaxPlayers || mPlayerSeats.ContainsValue(seatIndex) || (seatIndex == 0 && mSeatJoinIds.ContainsKey(0)) || !UnitUID.TryNextJoinId(ref mLastJoinId, out var joinId))
		{
			return false;
		}
		mSeatJoinIds[seatIndex] = joinId;
		playerUID = UnitUID.Compose(joinId, 1u);
		return true;
	}

	public uint GetJoinIdBySeatIndex(int seatIndex)
	{
		return mSeatJoinIds.GetValueOrDefault(seatIndex);
	}

	public uint GetPlayerJoinId(ulong playerUID)
	{
		return GetJoinIdBySeatIndex(GetPlayerSeatIndex(playerUID));
	}

	public bool AddPlayer(Unit player, NetworkConnectionToClient connectionToClient, int seatIndex = -1)
	{
		if (player == null || !player.isPlayer || (connectionToClient != null && mPlayerUIDByConnection.ContainsKey(connectionToClient)))
		{
			return false;
		}
		if (mPlayers.ContainsKey(player.UID))
		{
			DebugUtil.LogE($"[Server]UID冲突检测到，UID:{player.UID} 已存在，拒绝添加玩家");
			return false;
		}
		if (seatIndex < 0 || seatIndex >= MaxPlayers || mPlayerSeats.ContainsValue(seatIndex))
		{
			seatIndex = AllocateSeatIndex();
		}
		if (seatIndex < 0)
		{
			return false;
		}
		bool flag = connectionToClient != null && connectionToClient == NetworkServer.localConnection;
		uint joinIdBySeatIndex = GetJoinIdBySeatIndex(seatIndex);
		if (flag != (seatIndex == 0) || joinIdBySeatIndex == 0 || player.UID != UnitUID.Compose(joinIdBySeatIndex, 1u))
		{
			return false;
		}
		if (flag)
		{
			mHostPlayerId = player.UID;
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[Server]设置主机玩家UID，uid:{player.UID}", DebugUtil.Green);
			}
		}
		mPlayers.Add(player.UID, player);
		mPlayerSeats[player.UID] = seatIndex;
		if (connectionToClient != null)
		{
			connectionToClient.SetSeatIndex(seatIndex);
			mPlayerConnections.Add(player.UID, connectionToClient);
			mPlayerUIDByConnection.Add(connectionToClient, player.UID);
			mCacheConnecntion.Remove(connectionToClient);
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[Server]添加玩家(包括主机玩家)，uid:{player.UID}", DebugUtil.Green);
		}
		return true;
	}

	public void AddCacheConnection(NetworkConnectionToClient connectionToClient)
	{
		mCacheConnecntion.TryAdd(connectionToClient);
	}

	public void RemoveCacheConnection(NetworkConnectionToClient connectionToClient)
	{
		mCacheConnecntion.Remove(connectionToClient);
	}

	public void BroadcastToAll<T>(T message) where T : struct, NetworkMessage
	{
		foreach (NetworkConnectionToClient item in mCacheConnecntion)
		{
			if (item == null)
			{
				continue;
			}
			if (item != null && item.isReady)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"cacheConnection{item.connectionId} 广播消息：{typeof(T)}", DebugUtil.Green);
				}
				item.Send(message);
			}
			else
			{
				DebugUtil.LogE($"{item} isReady is false");
			}
		}
		foreach (KeyValuePair<ulong, NetworkConnectionToClient> allConnectionToClient in GetAllConnectionToClients())
		{
			if (allConnectionToClient.Value == null || mCacheConnecntion.Contains(allConnectionToClient.Value))
			{
				continue;
			}
			NetworkConnectionToClient value = allConnectionToClient.Value;
			if (value != null && value.isReady)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"{allConnectionToClient.Key} 广播消息：{typeof(T)}", DebugUtil.Green);
				}
				allConnectionToClient.Value.Send(message);
			}
			else
			{
				DebugUtil.LogE($"{allConnectionToClient.Value} isReady is false");
			}
		}
	}

	public void BroadcastToAllExceptHost<T>(T message, int channelId = 0) where T : struct, NetworkMessage
	{
		BroadcastAllExcept(message, NetworkServer.localConnection, includeHost: true, channelId);
	}

	internal void NotifyOtherPlayersOfJoin(OtherPlayerComing_S2C message, NetworkConnectionToClient joiningConnection)
	{
		foreach (NetworkConnectionToClient value in mPlayerConnections.Values)
		{
			if (value != null && value.isReady && value != joiningConnection && value != NetworkServer.localConnection)
			{
				value.Send(message);
			}
		}
	}

	internal void BroadcastNpcPose(SyncTransformComponet sync, Vector3 position, NetworkConnectionToClient source, bool critical, SyncTransform_S2C? body = null, SyncHeadTransform_S2C? head = null)
	{
		foreach (NetworkConnectionToClient item in mCacheConnecntion)
		{
			Send(item, null);
		}
		foreach (var (key, networkConnectionToClient2) in mPlayerConnections)
		{
			if (!mCacheConnecntion.Contains(networkConnectionToClient2))
			{
				Send(networkConnectionToClient2, mPlayers.GetValueOrDefault(key));
			}
		}
		void Send(NetworkConnectionToClient connection, Unit viewer)
		{
			if (connection != null && connection.isReady && connection != source && connection != NetworkServer.localConnection)
			{
				bool near = viewer?.transform == null || SyncTransformComponet.IsNpcPoseNear(position, viewer.Position);
				if (body.HasValue)
				{
					sync.SendNpcBodyTo(connection, body.Value, near, critical);
				}
				else if (head.HasValue)
				{
					sync.SendNpcHeadTo(connection, head.Value, near, critical);
				}
			}
		}
	}

	public void BroadcastAllExcept<T>(T message, NetworkConnectionToClient connectionToClient, bool includeHost = true, int channelId = 0) where T : struct, NetworkMessage
	{
		DispatchBroadcast(message, connectionToClient, includeHost, channelId, null);
	}

	internal void BroadcastPlayerPose<T>(T message, NetworkConnectionToClient sender, int channelId) where T : struct, NetworkMessage
	{
		List<NetworkConnectionToClient> value;
		using (CollectionPool<List<NetworkConnectionToClient>, NetworkConnectionToClient>.Get(out value))
		{
			DispatchBroadcast(message, sender, includeHost: false, channelId, value);
			NetworkConnection.SendToMany(value, message, channelId);
		}
	}

	private void DispatchBroadcast<T>(T message, NetworkConnectionToClient connectionToClient, bool includeHost, int channelId, List<NetworkConnectionToClient> recipients) where T : struct, NetworkMessage
	{
		foreach (NetworkConnectionToClient item in mCacheConnecntion)
		{
			if (item == null || item == connectionToClient || (!includeHost && item == NetworkServer.localConnection))
			{
				continue;
			}
			if (item != null && item.isReady)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"cacheConnection{item.connectionId} 广播消息：{typeof(T)}", DebugUtil.Green);
				}
				if (recipients == null)
				{
					item.Send(message, channelId);
				}
				else
				{
					recipients.Add(item);
				}
			}
			else
			{
				DebugUtil.LogE($"{item} isReady is false");
			}
		}
		foreach (KeyValuePair<ulong, NetworkConnectionToClient> allConnectionToClient in GetAllConnectionToClients())
		{
			if (allConnectionToClient.Value == null || allConnectionToClient.Value == connectionToClient || (!includeHost && allConnectionToClient.Value == NetworkServer.localConnection) || mCacheConnecntion.Contains(allConnectionToClient.Value))
			{
				continue;
			}
			NetworkConnectionToClient value = allConnectionToClient.Value;
			if (value != null && value.isReady)
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"{allConnectionToClient.Key} 广播消息：{typeof(T)}", DebugUtil.Green);
				}
				if (recipients == null)
				{
					allConnectionToClient.Value.Send(message, channelId);
				}
				else
				{
					recipients.Add(allConnectionToClient.Value);
				}
			}
		}
	}

	public void RemovePlayer(ulong playerUID)
	{
		if (!mPlayers.ContainsKey(playerUID))
		{
			return;
		}
		ExamAuthority.PreparePlayerRemoval(playerUID);
		int playerSeatIndex = GetPlayerSeatIndex(playerUID);
		bool flag = IsHost(playerUID);
		LeaveRoom_S2C leaveRoom_S2C = new LeaveRoom_S2C
		{
			UID = playerUID,
			IsHost = flag
		};
		if (flag)
		{
			BroadcastToAllExceptHost(leaveRoom_S2C);
			MonoSingletonT<RoomManager>.Instance.GetRoomMessageHandler().OnLeaveRoomResponse(leaveRoom_S2C);
			Clear();
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"主机玩家playerId：{playerUID} 离开房间");
			}
			return;
		}
		if (mPlayers.TryGetValue(playerUID, out var value))
		{
			BackpackComponent.DropOnCampusLeave(value);
			value.Back();
		}
		BroadcastToAllExceptHost(leaveRoom_S2C);
		mPlayers.Remove(playerUID);
		UnlinkPlayerConnection(playerUID);
		mPlayerSeats.Remove(playerUID);
		mSeatJoinIds.Remove(playerSeatIndex);
		MonoSingletonT<RoomManager>.Instance.RemoveRoomVoice(playerSeatIndex);
		MonoSingletonT<RoomManager>.Instance.NotifyRoomSettingsChanged();
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"玩家playerId：{playerUID} 离开房间");
		}
	}

	public void RemovePlayer(NetworkConnectionToClient connectionToClient)
	{
		ulong playerUIDByConnection = GetPlayerUIDByConnection(connectionToClient);
		mCacheConnecntion.Remove(connectionToClient);
		RemovePlayer(playerUIDByConnection);
	}

	public bool IsFull()
	{
		return mPlayers.Count >= PlayerLimit;
	}

	public void SetPlayerLimit(int limit)
	{
		PlayerLimit = Mathf.Clamp(limit, 1, MaxPlayers);
	}

	public Dictionary<ulong, Unit> GetPlayers()
	{
		return mPlayers;
	}

	public void Clear()
	{
		mPlayers.Clear();
		mPlayerConnections.Clear();
		mPlayerUIDByConnection.Clear();
		mPlayerSeats.Clear();
		mSeatJoinIds.Clear();
		mCacheConnecntion.Clear();
		RoomID = -1;
	}

	private bool IsHost(ulong playerId)
	{
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(NetworkServer.localConnection);
		return playerId == playerUIDByConnection;
	}

	public ulong GetPlayerUIDByConnection(NetworkConnectionToClient connectionToClient)
	{
		if (connectionToClient != null)
		{
			return mPlayerUIDByConnection.GetValueOrDefault(connectionToClient);
		}
		return 0uL;
	}

	private void UnlinkPlayerConnection(ulong playerUID)
	{
		if (mPlayerConnections.Remove(playerUID, out var value) && value != null)
		{
			mPlayerUIDByConnection.Remove(value);
		}
	}

	public NetworkConnectionToClient GetConnectByPlayerUID(ulong playerUID)
	{
		if (mPlayerConnections.TryGetValue(playerUID, out var value))
		{
			return value;
		}
		return null;
	}

	private Dictionary<ulong, NetworkConnectionToClient> GetAllConnectionToClients()
	{
		return mPlayerConnections;
	}

	public int GetPlayerSeatIndex(ulong playerUID)
	{
		return mPlayerSeats.GetValueOrDefault(playerUID, -1);
	}

	public int GetAvailableSeatIndex()
	{
		return AllocateSeatIndex();
	}

	private int AllocateSeatIndex()
	{
		for (int i = 1; i < MaxPlayers; i++)
		{
			if (!mPlayerSeats.ContainsValue(i))
			{
				return i;
			}
		}
		DebugUtil.LogE("[Room]AllocateSeatIndex fail, room is full");
		return -1;
	}

	public void ChangeLinkedPlayerUnit(NetworkConnectionToClient connectionToClient, Unit oldPlayer, Unit newPlayer)
	{
		if (connectionToClient != null && mPlayerUIDByConnection.TryGetValue(connectionToClient, out var value) && value != oldPlayer.UID)
		{
			throw new InvalidOperationException("该连接已绑定其他玩家，无法更换身份实体。");
		}
		int playerSeatIndex = GetPlayerSeatIndex(oldPlayer.UID);
		mPlayerSeats.Remove(oldPlayer.UID);
		mPlayerSeats[newPlayer.UID] = playerSeatIndex;
		mPlayers.Remove(oldPlayer.UID);
		mPlayers.Add(newPlayer.UID, newPlayer);
		UnlinkPlayerConnection(oldPlayer.UID);
		if (connectionToClient != null)
		{
			mPlayerConnections.Add(newPlayer.UID, connectionToClient);
			mPlayerUIDByConnection.Add(connectionToClient, newPlayer.UID);
		}
		if (connectionToClient == NetworkServer.localConnection)
		{
			mHostPlayerId = newPlayer.UID;
		}
	}
}
