using Mirror;

public struct IceBoxState_S2C : NetworkMessage
{
	public ulong boxUID;

	public uint version;

	public bool isOpen;
}
