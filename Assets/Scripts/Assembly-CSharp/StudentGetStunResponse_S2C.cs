using Mirror;

public struct StudentGetStunResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public bool isStun;

	public EStunType stunType;

	public float horizontalSlashStunReduction;
}
