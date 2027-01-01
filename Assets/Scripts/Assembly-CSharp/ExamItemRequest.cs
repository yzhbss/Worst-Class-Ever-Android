using Mirror;

public struct ExamItemRequest : NetworkMessage
{
	public uint RequestID;

	public uint Epoch;

	public ulong ItemUID;

	public ulong UserUID;

	public ExamItemOperation Operation;

	public uint Revision;
}
