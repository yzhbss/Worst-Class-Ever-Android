using Mirror;

public static class ClassroomUnitSpawnSerialization
{
	public static void WriteClassroomUnitSpawn(this NetworkWriter writer, ClassroomUnitSpawn entry)
	{
		writer.WriteVarULong(entry.unitUID);
		writer.WriteBool(entry.useToiletFoodLogic);
	}

	public static ClassroomUnitSpawn ReadClassroomUnitSpawn(this NetworkReader reader)
	{
		return new ClassroomUnitSpawn
		{
			unitUID = reader.ReadVarULong(),
			useToiletFoodLogic = reader.ReadBool()
		};
	}
}
