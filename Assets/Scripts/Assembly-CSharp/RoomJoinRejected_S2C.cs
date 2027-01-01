using Mirror;

public struct RoomJoinRejected_S2C : NetworkMessage
{
	public ELoginErrorCode ErrorCode;
}
