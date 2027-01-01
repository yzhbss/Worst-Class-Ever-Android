using Mirror;

public static class MarkedUnitSpawnSerialization
{
	private const byte RandomUnit = 1;

	private const byte ToiletFood = 2;

	public static void WriteMarkedUnitSpawn(this NetworkWriter writer, MarkedUnitSpawn entry)
	{
		if (entry.MarkUID == 0 || entry.RandomUnitID.HasValue || entry.UseToiletFoodLogic)
		{
			byte b = 0;
			if (entry.RandomUnitID.HasValue)
			{
				b |= 1;
			}
			if (entry.UseToiletFoodLogic)
			{
				b |= 2;
			}
			writer.WriteVarUInt(0u);
			writer.WriteByte(b);
			if (entry.RandomUnitID.HasValue)
			{
				writer.WriteVarInt(entry.RandomUnitID.Value);
			}
		}
		writer.WriteVarUInt(entry.MarkUID);
		writer.WriteVarULong(entry.UnitUID);
	}

	public static MarkedUnitSpawn ReadMarkedUnitSpawn(this NetworkReader reader)
	{
		uint num = reader.ReadVarUInt();
		byte b = 0;
		int? randomUnitID = null;
		if (num == 0)
		{
			b = reader.ReadByte();
			if ((b & 1) != 0)
			{
				randomUnitID = reader.ReadVarInt();
			}
			num = reader.ReadVarUInt();
		}
		return new MarkedUnitSpawn
		{
			MarkUID = num,
			UnitUID = reader.ReadVarULong(),
			RandomUnitID = randomUnitID,
			UseToiletFoodLogic = ((b & 2) != 0)
		};
	}
}
