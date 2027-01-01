using Mirror;

public struct ExamPaperSnapshot : NetworkMessage
{
	public uint Epoch;

	public ulong PaperUID;

	public ulong StudentUID;

	public uint Revision;

	public int[] Completed;
}
