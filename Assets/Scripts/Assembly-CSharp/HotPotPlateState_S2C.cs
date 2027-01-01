using Mirror;

public struct HotPotPlateState_S2C : NetworkMessage
{
	public ulong ItemUID;

	public HotPotPlateNet State;

	public bool RejectedThrow;
}
