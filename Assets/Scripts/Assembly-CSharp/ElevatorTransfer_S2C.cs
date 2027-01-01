using Mirror;

public struct ElevatorTransfer_S2C : NetworkMessage
{
	public int arrivedFloor;

	public ElevatorPassengerPose[] passengers;
}
