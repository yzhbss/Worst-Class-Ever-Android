using Mirror;

public struct ItemDispenserResult_S2C : NetworkMessage
{
	public ulong dispenserUID;

	public ulong playerUID;

	public bool success;
}
