using System;
using Unity.Sync.Relay.Lobby;

internal static class UOSRoomSettingsRecovery
{
	internal static bool TryRead(QueryRoomResponse response, string roomUuid, string ownerId, out bool isPrivate, out string joinCode)
	{
		isPrivate = false;
		joinCode = string.Empty;
		if (response == null || response.Code != 0 || string.IsNullOrEmpty(ownerId) || !string.Equals(response.RoomUuid, roomUuid, StringComparison.OrdinalIgnoreCase) || response.OwnerId != ownerId || (response.Status != LobbyRoomStatus.Ready && response.Status != LobbyRoomStatus.Running))
		{
			return false;
		}
		if (response.Visibility == LobbyRoomVisibility.Public)
		{
			return true;
		}
		if (response.Visibility != LobbyRoomVisibility.Private)
		{
			return false;
		}
		isPrivate = true;
		joinCode = (UOSRoomInvite.IsValidJoinCode(response.JoinCode) ? response.JoinCode : null);
		return true;
	}
}
