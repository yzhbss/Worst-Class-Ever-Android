using Mirror;

public static class StudentNpcBornSerialization
{
	public static void WriteStudentNpcBorn(this NetworkWriter writer, StudentNpcBorn_S2C message)
	{
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVector3(message.Position);
		writer.WriteVector3(message.Rotation);
		writer.WriteVarInt(message.BodyMeshIndex);
	}

	public static StudentNpcBorn_S2C ReadStudentNpcBorn(this NetworkReader reader)
	{
		return new StudentNpcBorn_S2C
		{
			UnitUID = reader.ReadVarULong(),
			Position = reader.ReadVector3(),
			Rotation = reader.ReadVector3(),
			BodyMeshIndex = reader.ReadVarInt()
		};
	}
}
