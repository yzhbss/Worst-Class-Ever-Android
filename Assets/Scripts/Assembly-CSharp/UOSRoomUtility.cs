using System;
using System.Collections.Generic;
using Steamworks;
using Unity.Sync.Relay.Lobby;

public static class UOSRoomUtility
{
	public const string RoomNameProperty = "roomName";

	public const string PlayerLimitProperty = "playerLimit";

	public const string HostSteamIdProperty = "hostSteamId";

	public const string HostCountryProperty = "hostCountry";

	public const string RegionIdProperty = "regionId";

	public const string DefaultRegionId = "Shanghai";

	public const string NetworkProviderProperty = "networkProvider";

	internal const string EdgegapUnjoinableProperty = "edgegapUnjoinable";

	internal const string EdgegapAvailableSlotsProperty = "edgegapAvailableSlots";

	public static bool IsActivePublicRoom(LobbyRoom room)
	{
		if (room != null && room.Visibility == LobbyRoomVisibility.Public && (room.Status == LobbyRoomStatus.Ready || room.Status == LobbyRoomStatus.Running))
		{
			return !string.IsNullOrWhiteSpace(room.RoomUuid);
		}
		return false;
	}

	public static bool IsVisibleInRoomList(LobbyRoom room)
	{
		return IsActivePublicRoom(room);
	}

	public static bool IsSteamRoom(LobbyRoom room)
	{
		if (room != null && !string.IsNullOrWhiteSpace(room.JoinCode))
		{
			return room.JoinCode.StartsWith("ST_", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static string GetDisplayName(LobbyRoom room)
	{
		if (room == null)
		{
			return string.Empty;
		}
		if (room.CustomProperties != null && room.CustomProperties.TryGetValue("roomName", out var value) && !string.IsNullOrWhiteSpace(value))
		{
			return value;
		}
		if (!string.IsNullOrWhiteSpace(room.Name))
		{
			return room.Name;
		}
		if (!string.IsNullOrWhiteSpace(room.RoomCode))
		{
			return room.RoomCode;
		}
		return room.RoomUuid ?? string.Empty;
	}

	public static uint GetPlayerLimit(LobbyRoom room)
	{
		if (room != null)
		{
			return GetPlayerLimit(room.CustomProperties, room.MaxPlayers);
		}
		return 0u;
	}

	public static uint GetPlayerLimit(Dictionary<string, string> properties, uint fallback)
	{
		if (properties != null && properties.TryGetValue("playerLimit", out var value) && uint.TryParse(value, out var result) && result != 0 && result <= 8)
		{
			return result;
		}
		return fallback;
	}

	public static bool IsFull(LobbyRoom room)
	{
		uint playerLimit = GetPlayerLimit(room);
		if (room != null)
		{
			if (playerLimit == 0 || GetOccupiedSeats(room) < playerLimit)
			{
				if (IsEdgegapRoom(room) && room.Status == LobbyRoomStatus.Ready)
				{
					return room.CustomProperties.ContainsKey("edgegapUnjoinable");
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public static string GetRegionId(LobbyRoom room)
	{
		if (room?.CustomProperties != null && room.CustomProperties.TryGetValue("regionId", out var value) && !string.IsNullOrWhiteSpace(value))
		{
			return value;
		}
		return "Shanghai";
	}

	public static string NormalizeCountryCode(string countryCode)
	{
		if (string.IsNullOrWhiteSpace(countryCode))
		{
			return string.Empty;
		}
		string text = countryCode.Trim().ToUpperInvariant();
		if (text.Length != 2 || text[0] < 'A' || text[0] > 'Z' || text[1] < 'A' || text[1] > 'Z')
		{
			return string.Empty;
		}
		return text;
	}

	public static string GetSteamCountryCode(LobbyRoom room)
	{
		if (!IsSteamRoom(room) || room.CustomProperties == null || !room.CustomProperties.TryGetValue("hostCountry", out var value) || string.IsNullOrEmpty(value))
		{
			return "--";
		}
		return value;
	}

	public static string GetSteamCountryDisplayName(LobbyRoom room)
	{
		return GetSteamCountryCode(room);
	}

	public static string GetHostSteamDisplayName()
	{
		if (SteamManager.Initialized)
		{
			string personaName = SteamFriends.GetPersonaName();
			if (!string.IsNullOrWhiteSpace(personaName))
			{
				return personaName.Trim();
			}
			return SteamUser.GetSteamID().m_SteamID.ToString();
		}
		return "Player";
	}

	public static uint GetOccupiedSeats(LobbyRoom room)
	{
		if (IsEdgegapRoom(room) && room.CustomProperties.TryGetValue("edgegapAvailableSlots", out var value) && uint.TryParse(value, out var result) && result <= room.MaxPlayers)
		{
			return Math.Max(room.PlayerCount, room.MaxPlayers - result);
		}
		return room?.PlayerCount ?? 0;
	}

	public static bool IsEdgegapRoom(LobbyRoom room)
	{
		if (room?.CustomProperties != null && room.CustomProperties.TryGetValue("networkProvider", out var value))
		{
			return string.Equals(value, "edgegap", StringComparison.Ordinal);
		}
		return false;
	}

	public static ENetworkType GetNetworkType(LobbyRoom room)
	{
		if (room == null)
		{
			return ENetworkType.None;
		}
		if (IsLocalRoom(room))
		{
			return ENetworkType.Local;
		}
		if (IsEdgegapRoom(room))
		{
			return ENetworkType.Edgegap;
		}
		if (!IsSteamRoom(room))
		{
			return ENetworkType.UOS;
		}
		return ENetworkType.Steam;
	}

	public static bool IsLocalRoom(LobbyRoom room)
	{
		if (room == null)
		{
			return false;
		}
		if (room.CustomProperties != null && room.CustomProperties.TryGetValue("networkProvider", out var value) && string.Equals(value, "local", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (!string.IsNullOrWhiteSpace(room.JoinCode) && room.JoinCode.StartsWith("LC_", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		return false;
	}
}
