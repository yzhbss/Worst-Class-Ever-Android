using Mirror;

public struct NpcShieldRequest_C2S : NetworkMessage
{
	public ulong carrierUID;

	public ulong npcUID;

	public bool release;

	public bool takeByTeacher;
}
