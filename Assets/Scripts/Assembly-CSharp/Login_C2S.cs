using Mirror;

public struct Login_C2S : NetworkMessage
{
	public uint UID;

	public string PlayerID;

	public int VersionIndex;

	public uint UIDProtocolVersion;

	public uint RoomAuthVersion { get; set; }

	public string SteamTicket { get; set; }

	public string ClaimedSteamId { get; set; }

	public ulong SteamLobbyId { get; set; }

	public string SteamInviteSecret { get; set; }
}
