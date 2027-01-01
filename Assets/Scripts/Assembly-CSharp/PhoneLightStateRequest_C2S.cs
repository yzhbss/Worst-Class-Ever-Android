using Mirror;

public struct PhoneLightStateRequest_C2S : NetworkMessage
{
	public ulong UnitUID;

	public ulong HolderUID;

	public uint RequestID;

	public bool Active;
}
