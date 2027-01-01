using Mirror;

public struct ExamItemSnapshot : NetworkMessage
{
	public uint Epoch;

	public ulong ItemUID;

	public ExamItemNet State;
}
