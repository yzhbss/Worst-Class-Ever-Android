using Mirror;

public struct TeacherBindStudentMessageRequest_C2S : NetworkMessage
{
	public ulong teacherUID;

	public ulong studentUID;

	public ulong pillarUID;
}
