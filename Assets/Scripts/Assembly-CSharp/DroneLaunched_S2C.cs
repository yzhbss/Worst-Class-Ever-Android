using Mirror;

public struct DroneLaunched_S2C : NetworkMessage
{
	public ulong pilot;

	public DroneFlightNet flight;
}
