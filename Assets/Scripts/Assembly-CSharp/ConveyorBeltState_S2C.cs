using Mirror;

public struct ConveyorBeltState_S2C : NetworkMessage
{
	public ConveyorBeltPhase_S2C phase;

	public float slotSpacing;

	public ulong[] slots;
}
