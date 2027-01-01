using Mirror;

public struct DrawerStateMessageRequest_C2S : NetworkMessage
{
	public ulong requestID;

	public ulong unitUID;

	public bool openState;
}
