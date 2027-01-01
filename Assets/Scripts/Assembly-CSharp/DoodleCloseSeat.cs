using Mirror;

public struct DoodleCloseSeat : NetworkMessage
{
	public ulong boardUID;

	public ulong studentUID;

	public uint revision;
}
