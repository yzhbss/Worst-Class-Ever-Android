using Mirror;

public struct DrawerAddItemRequest_C2S : NetworkMessage
{
	public ulong drawerUID;

	public uint requestID;

	public int itemID;
}
