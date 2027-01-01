using Mirror;

public struct JoinRoom_S2C : NetworkMessage
{
	public RoomPlayerInfo RoomPlayerInfo;

	public bool SupportsSteamIdRecovery;
}
