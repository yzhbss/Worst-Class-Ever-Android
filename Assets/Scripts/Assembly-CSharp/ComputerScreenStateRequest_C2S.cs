using Mirror;

public struct ComputerScreenStateRequest_C2S : NetworkMessage
{
	public ulong computerUID;

	public ulong playerUID;

	public int foregroundAppID;

	public int pageID;
}
