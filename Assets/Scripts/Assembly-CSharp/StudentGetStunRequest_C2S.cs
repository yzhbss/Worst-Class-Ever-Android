using Mirror;

public struct StudentGetStunRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public bool isStun;

	public EStunType stunType;
}
