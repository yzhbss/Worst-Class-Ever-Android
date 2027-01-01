using Mirror;

public struct DrawerStateMessageResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public bool openState;

	public ulong rejectedRequestID;
}
