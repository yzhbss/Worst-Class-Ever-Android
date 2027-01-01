using Mirror;

public struct ExamPaperAnswerDelta : NetworkMessage
{
	public uint Epoch;

	public ulong PaperUID;

	public ulong StudentUID;

	public uint Revision;

	public int InternalQuestion;
}
