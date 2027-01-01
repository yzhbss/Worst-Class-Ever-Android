using Mirror;

public struct ConveyorBeltPhase_S2C : NetworkMessage
{
	public ulong beltUID;

	public uint sequence;

	public double serverTime;

	public float distance;

	public float speed;
}
