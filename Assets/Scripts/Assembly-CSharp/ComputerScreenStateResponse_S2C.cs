using Mirror;

public struct ComputerScreenStateResponse_S2C : NetworkMessage
{
	public ulong computerUID;

	public int foregroundAppID;

	public int pageID;
}
