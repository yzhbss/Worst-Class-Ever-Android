using Mirror;

public static class ClassroomDrawerItemBornSerialization
{
	public static void WriteClassroomDrawerItemBorn(this NetworkWriter writer, ClassroomDrawerItemBorn_S2C message)
	{
		writer.WriteVarULong(message.drawerUID);
		writer.WriteVarULong(message.unitUID);
		writer.WriteVarInt(message.itemID);
		writer.WriteByte(message.slot);
		writer.WriteBool(message.useToiletFoodLogic);
		if (message.slot == byte.MaxValue)
		{
			writer.WriteVarInt(message.gridID);
			writer.WriteVector3(message.localPosition);
			writer.WriteVector3(message.localRotation);
		}
	}

	public static ClassroomDrawerItemBorn_S2C ReadClassroomDrawerItemBorn(this NetworkReader reader)
	{
		ClassroomDrawerItemBorn_S2C result = new ClassroomDrawerItemBorn_S2C
		{
			drawerUID = reader.ReadVarULong(),
			unitUID = reader.ReadVarULong(),
			itemID = reader.ReadVarInt(),
			slot = reader.ReadByte(),
			useToiletFoodLogic = reader.ReadBool()
		};
		if (result.slot != byte.MaxValue)
		{
			return result;
		}
		result.gridID = reader.ReadVarInt();
		result.localPosition = reader.ReadVector3();
		result.localRotation = reader.ReadVector3();
		return result;
	}
}
