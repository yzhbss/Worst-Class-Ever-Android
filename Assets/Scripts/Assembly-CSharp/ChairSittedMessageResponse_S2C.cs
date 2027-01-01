using Mirror;

public struct ChairSittedMessageResponse_S2C : NetworkMessage
{
	public ulong playerUID;

	public ulong chairUID;

	public bool isSit;
}
