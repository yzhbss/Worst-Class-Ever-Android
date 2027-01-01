using Mirror;

public struct SteamRoomInvite_S2C : NetworkMessage
{
	public ulong LobbyId { get; set; }

	public bool IsPrivate { get; set; }

	public string Secret { get; set; }
}
