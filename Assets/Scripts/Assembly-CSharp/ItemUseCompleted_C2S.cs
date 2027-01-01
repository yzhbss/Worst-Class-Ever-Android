using Mirror;

public struct ItemUseCompleted_C2S : NetworkMessage
{
	public ulong itemUID;

	public ulong userUID;
}
