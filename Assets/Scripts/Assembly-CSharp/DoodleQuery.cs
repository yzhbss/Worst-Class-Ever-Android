using Mirror;

public struct DoodleQuery : NetworkMessage
{
	public ulong boardUID;

	public ulong[] otherBoards;
}
