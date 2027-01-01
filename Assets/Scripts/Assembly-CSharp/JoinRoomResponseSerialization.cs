using Mirror;

public static class JoinRoomResponseSerialization
{
	public static void WriteJoinRoomResponse(this NetworkWriter writer, JoinRoom_S2C message)
	{
		writer.Write(message.RoomPlayerInfo);
		if (message.SupportsSteamIdRecovery)
		{
			writer.WriteBool(value: true);
		}
	}

	public static JoinRoom_S2C ReadJoinRoomResponse(this NetworkReader reader)
	{
		return new JoinRoom_S2C
		{
			RoomPlayerInfo = reader.Read<RoomPlayerInfo>(),
			SupportsSteamIdRecovery = (reader.Remaining > 0 && reader.ReadBool())
		};
	}
}
