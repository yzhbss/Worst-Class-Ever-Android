using Mirror;

public struct PhoneLightStateResponse_S2C : NetworkMessage
{
	public ulong UnitUID;

	public ulong HolderUID;

	public ulong RequesterUID;

	public uint RequestID;

	public bool Active;
}
