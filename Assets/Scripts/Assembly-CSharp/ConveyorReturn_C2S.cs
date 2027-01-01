using Mirror;

public struct ConveyorReturn_C2S : NetworkMessage
{
	public ulong requestID;

	public bool queryOnly;

	public ulong takeOutUID;

	public ulong playerUID;

	public ulong itemUID;
}
