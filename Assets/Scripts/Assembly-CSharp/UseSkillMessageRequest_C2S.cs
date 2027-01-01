using Mirror;

public struct UseSkillMessageRequest_C2S : NetworkMessage
{
	public ulong userUID;

	public ulong targetUID;

	public int skillID;
}
