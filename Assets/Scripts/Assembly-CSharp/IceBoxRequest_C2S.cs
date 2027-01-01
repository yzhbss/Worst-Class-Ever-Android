using Mirror;

public struct IceBoxRequest_C2S : NetworkMessage
{
	public ulong boxUID;

	public ulong playerUID;

	public uint version;
}
