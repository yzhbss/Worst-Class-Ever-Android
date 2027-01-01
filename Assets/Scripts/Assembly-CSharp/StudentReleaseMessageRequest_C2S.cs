using Mirror;

public struct StudentReleaseMessageRequest_C2S : NetworkMessage
{
	public bool teacherRequestedDrop;

	public ulong teacherUID;

	public ulong studentUID;

	public ulong pillarUID;

	public ulong pliersUID;

	public uint pillarBindingVersion;
}
