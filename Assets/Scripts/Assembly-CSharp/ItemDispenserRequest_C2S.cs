using Mirror;

public struct ItemDispenserRequest_C2S : NetworkMessage
{
	public ulong dispenserUID;

	public ulong playerUID;

	public uint requestID;
}
