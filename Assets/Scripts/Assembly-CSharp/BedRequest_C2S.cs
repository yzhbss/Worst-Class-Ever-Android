using Mirror;

public struct BedRequest_C2S : NetworkMessage
{
	public ulong bedUID;

	public ulong playerUID;

	public uint expectedVersion;

	public BedAction action;
}
