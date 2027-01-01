using Mirror;

public static class UOSInviteCredentialsSerialization
{
	public static void WriteUOSInviteCredentials(this NetworkWriter writer, UOSInviteCredentials_S2C message)
	{
		writer.WriteString(message.RoomUuid);
		writer.WriteString(message.RoomCode);
		writer.WriteString(message.JoinCode);
	}

	public static UOSInviteCredentials_S2C ReadUOSInviteCredentials(this NetworkReader reader)
	{
		return new UOSInviteCredentials_S2C
		{
			RoomUuid = reader.ReadString(),
			RoomCode = reader.ReadString(),
			JoinCode = reader.ReadString()
		};
	}
}
