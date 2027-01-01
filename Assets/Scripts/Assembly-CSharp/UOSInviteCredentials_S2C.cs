using Mirror;

public struct UOSInviteCredentials_S2C : NetworkMessage
{
	public string RoomUuid { get; set; }

	public string RoomCode { get; set; }

	public string JoinCode { get; set; }
}
