using Mirror;

public struct TeacherSlashDroneHit_C2S : NetworkMessage
{
	public uint sequence;

	public ulong pilotUID;

	public ulong token;
}
