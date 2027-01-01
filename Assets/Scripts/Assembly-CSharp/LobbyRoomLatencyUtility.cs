using System.Globalization;
using Unity.Sync.Relay.Lobby;

public static class LobbyRoomLatencyUtility
{
	public const string SteamPingMsProperty = "steamPingMs";

	public static int GetSteamPingMs(LobbyRoom room)
	{
		if (!UOSRoomUtility.IsSteamRoom(room) || room.CustomProperties == null || !room.CustomProperties.TryGetValue("steamPingMs", out var value) || !int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < 0)
		{
			return -1;
		}
		return result;
	}

	public static string GetSteamPingText(LobbyRoom room)
	{
		int steamPingMs = GetSteamPingMs(room);
		if (steamPingMs < 0)
		{
			return "--";
		}
		return $"{steamPingMs} ms";
	}
}
