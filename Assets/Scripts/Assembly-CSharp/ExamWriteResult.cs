using Mirror;

public struct ExamWriteResult : NetworkMessage
{
	public uint Epoch;

	public ulong UserUID;

	public ulong PaperUID;

	public uint RequestID;

	public ExamWriteStatus Status;

	public bool CompletionBonusAwarded;

	public int Question;

	public uint Revision;
}
