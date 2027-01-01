using Mirror;

public struct DrawerAddItemResponse_S2C : NetworkMessage
{
	public ulong drawerUID;

	public uint requestID;

	public ulong itemUID;
}
