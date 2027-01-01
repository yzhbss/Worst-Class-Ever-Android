using Mirror;

public struct ExamItemResult : NetworkMessage
{
	public uint RequestID;

	public uint Epoch;

	public bool Unavailable;

	public ulong ItemUID;

	public ulong UserUID;

	public ExamItemNet State;

	public bool Memorized;

	public bool AlreadyAnswered;

	public int QuestionNumber;

	public float Duration;
}
