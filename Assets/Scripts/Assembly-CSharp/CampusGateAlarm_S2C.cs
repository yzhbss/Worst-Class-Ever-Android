using Mirror;

public struct CampusGateAlarm_S2C : NetworkMessage
{
	public ulong scannerUID;

	public ulong[] carrierUIDs;
}
