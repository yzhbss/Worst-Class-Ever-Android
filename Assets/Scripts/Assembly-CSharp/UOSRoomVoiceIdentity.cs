using System;
using System.Collections.Generic;
using Unity.Sync.Relay.Model;

internal static class UOSRoomVoiceIdentity
{
	internal static bool TryResolve(RelayRoom room, string expectedRoomId, uint transportId, out string voiceId)
	{
		voiceId = string.Empty;
		if (room == null || string.IsNullOrWhiteSpace(expectedRoomId) || transportId == 0 || !string.Equals(room.ID, expectedRoomId, StringComparison.Ordinal) || room.Players == null || !room.Players.TryGetValue(transportId, out var value) || value == null || value.TransportId != transportId || string.IsNullOrWhiteSpace(value.ID))
		{
			return false;
		}
		foreach (KeyValuePair<uint, RelayPlayer> player in room.Players)
		{
			if (player.Key != transportId && player.Value != null && string.Equals(player.Value.ID, value.ID, StringComparison.Ordinal))
			{
				return false;
			}
		}
		voiceId = value.ID;
		return true;
	}
}
