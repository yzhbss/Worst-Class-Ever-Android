using Mirror;

public struct ConveyorReturn_S2C : NetworkMessage
{
	public ulong requestID;

	public bool isSnapshot;

	public bool itemExists;

	public MountingPointDataNet heldMount;

	public ulong takeOutUID;

	public ulong playerUID;

	public ulong itemUID;

	public bool success;

	public MountingPointDataNet mount;
}
