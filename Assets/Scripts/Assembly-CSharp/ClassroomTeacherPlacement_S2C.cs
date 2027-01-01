using Mirror;

public struct ClassroomTeacherPlacement_S2C : NetworkMessage
{
	public uint round;

	public bool cancelled;

	public UnitTeleportPositionMessageResponse_S2C teleport;
}
