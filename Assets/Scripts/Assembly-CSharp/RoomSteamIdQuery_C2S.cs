using Mirror;

public struct RoomSteamIdQuery_C2S : NetworkMessage
{
	public ulong PlayerUID;

	public ulong LocalSteamID;
}
