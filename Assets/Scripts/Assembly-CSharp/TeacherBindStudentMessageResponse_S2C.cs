using Mirror;

public struct TeacherBindStudentMessageResponse_S2C : NetworkMessage
{
	public ulong teacherUID;

	public ulong studentUID;

	public ulong pillarUID;

	public int recoveredEnergy;

	public uint pillarBindingVersion;
}
