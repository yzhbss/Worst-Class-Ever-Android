using Mirror;

public struct ExamSyncRequest : NetworkMessage
{
	public ulong PaperUID;

	public ulong ItemUID;

	public ulong[] OtherPaperUIDs;
}
