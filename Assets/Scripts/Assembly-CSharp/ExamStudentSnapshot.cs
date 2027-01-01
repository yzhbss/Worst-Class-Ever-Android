using Mirror;

public struct ExamStudentSnapshot : NetworkMessage
{
	public uint Epoch;

	public ulong UserUID;

	public uint Revision;

	public uint LastRequestID;

	public int[] Completed;

	public ExamInspirationNet[] Inspirations;
}
