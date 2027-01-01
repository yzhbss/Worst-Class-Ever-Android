using Mirror;

public struct DoodleRequest : NetworkMessage
{
	public ulong boardUID;

	public uint revision;

	public uint edit;

	public bool prankPage;

	public float fill;
}
