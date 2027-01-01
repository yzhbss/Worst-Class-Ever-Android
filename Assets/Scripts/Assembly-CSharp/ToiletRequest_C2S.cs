using Mirror;

public struct ToiletRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public ulong userUID;

	public ulong itemUID;

	public ToiletOperation operation;
}
