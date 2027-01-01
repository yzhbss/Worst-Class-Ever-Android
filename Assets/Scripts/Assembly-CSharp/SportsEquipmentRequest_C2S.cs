using Mirror;

public struct SportsEquipmentRequest_C2S : NetworkMessage
{
	public ulong equipmentUID;

	public ulong playerUID;

	public uint expectedVersion;

	public bool enter;
}
