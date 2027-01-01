using Mirror;

public struct CampusDetectorAlarm : NetworkMessage
{
	public ulong deviceUID;

	public bool active;
}
