using Mirror;

public struct JoinRoom_C2S : NetworkMessage
{
	public RoomPlayerInfo RoomPlayerInfo;

	public string PlayerID;
}
