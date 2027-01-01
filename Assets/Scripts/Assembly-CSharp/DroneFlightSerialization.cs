using Mirror;

public static class DroneFlightSerialization
{
	public static void WriteDroneFlight(this NetworkWriter writer, DroneFlightNet flight)
	{
		writer.WriteBool(flight.token != 0);
		if (flight.token != 0L)
		{
			writer.WriteULong(flight.token);
			writer.WriteULong(flight.airframeUID);
			writer.WriteVector3(flight.origin);
			writer.WriteVector3(flight.position);
			writer.WriteFloat(flight.yaw);
			writer.WriteFloat(flight.range);
			writer.WriteDouble(flight.endsAt);
		}
	}

	public static DroneFlightNet ReadDroneFlight(this NetworkReader reader)
	{
		if (!reader.ReadBool())
		{
			return default;
		}
		return new DroneFlightNet
		{
			token = reader.ReadULong(),
			airframeUID = reader.ReadULong(),
			origin = reader.ReadVector3(),
			position = reader.ReadVector3(),
			yaw = reader.ReadFloat(),
			range = reader.ReadFloat(),
			endsAt = reader.ReadDouble()
		};
	}
}
