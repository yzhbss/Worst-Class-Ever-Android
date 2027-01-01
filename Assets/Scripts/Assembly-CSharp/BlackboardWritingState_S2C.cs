using Mirror;

public struct BlackboardWritingState_S2C : NetworkMessage
{
	public ulong unitUID;

	public ulong writerUID;

	public uint revision;

	public uint sequence;

	public float progress;

	public double fadeStartedAt;

	public bool progressOnly;
}
