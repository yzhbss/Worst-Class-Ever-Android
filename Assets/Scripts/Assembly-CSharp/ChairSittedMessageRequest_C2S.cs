using Mirror;

public struct ChairSittedMessageRequest_C2S : NetworkMessage
{
	public ulong playerUID;

	public ulong chairUID;

	public bool isSit;
}
