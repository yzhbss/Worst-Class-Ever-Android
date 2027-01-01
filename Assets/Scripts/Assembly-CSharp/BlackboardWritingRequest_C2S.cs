using Mirror;

public struct BlackboardWritingRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public uint session;

	public uint sequence;

	public float progress;

	public bool writing;

	public bool progressOnly;
}
