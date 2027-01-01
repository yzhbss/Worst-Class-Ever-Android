using Mirror;

public struct ExamWriteRequest : NetworkMessage
{
	public uint Epoch;

	public ulong PaperUID;

	public uint RequestID;

	public ExamWriteOperation Operation;

	public int Question;

	public ulong PeekStudentUID;
}
