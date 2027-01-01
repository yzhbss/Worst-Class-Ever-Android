using Mirror;

public struct UseSkillMessageResponse_S2C : NetworkMessage
{
	public ulong userUID;

	public ulong targetUID;

	public int skillID;

	public int intParam1;
}
