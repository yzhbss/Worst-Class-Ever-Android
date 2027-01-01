using Mirror;

public struct ExamInspirationDelta : NetworkMessage
{
	public uint Epoch;

	public ulong UserUID;

	public uint Revision;

	public ExamInspirationNet Inspiration;

	public ExamInspirationNet[] Additional;
}
