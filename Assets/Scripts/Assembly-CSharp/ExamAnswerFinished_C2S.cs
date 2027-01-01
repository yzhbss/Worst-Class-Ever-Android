using Mirror;

public struct ExamAnswerFinished_C2S : NetworkMessage
{
	public uint Epoch;

	public ulong StudentUID;

	public ulong PaperUID;

	public int Question;

	public uint RequestID;
}
