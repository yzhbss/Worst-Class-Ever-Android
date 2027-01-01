using Mirror;

public static class UnitStateMessageSerialization
{
	private const int mGeneratedProtocolGuard = 2;

	public const int GeneratedUnitStateRequestSchemaVersion = 1;

	public const int GeneratedUnitStateResponseSchemaVersion = 1;

	public static void WriteUnitStateRequest(this NetworkWriter writer, UnitStateMessageRequest_C2S message)
	{
		byte b = 0;
		if (message.ParamUIntVal1 != 0L)
		{
			b |= 1;
		}
		if (message.ParamIntVal1 != 0)
		{
			b |= 2;
		}
		if (message.ParamPositionX != 0f || message.ParamPositionY != 0f || message.ParamPositionZ != 0f)
		{
			b |= 4;
		}
		writer.WriteVarULong(message.UnitUID);
		writer.WriteByte(message.StateIDValue);
		writer.WriteByte(message.Flags);
		writer.WriteByte(b);
		if ((b & 1) != 0)
		{
			writer.WriteVarULong(message.ParamUIntVal1);
		}
		if ((b & 2) != 0)
		{
			writer.WriteVarInt(message.ParamIntVal1);
		}
		if ((b & 4) != 0)
		{
			writer.WriteFloat(message.ParamPositionX);
			writer.WriteFloat(message.ParamPositionY);
			writer.WriteFloat(message.ParamPositionZ);
		}
	}

	public static UnitStateMessageRequest_C2S ReadUnitStateRequest(this NetworkReader reader)
	{
		UnitStateMessageRequest_C2S result = new UnitStateMessageRequest_C2S
		{
			UnitUID = reader.ReadVarULong(),
			StateIDValue = reader.ReadByte(),
			Flags = reader.ReadByte()
		};
		byte num = reader.ReadByte();
		if ((num & 1) != 0)
		{
			result.ParamUIntVal1 = reader.ReadVarULong();
		}
		if ((num & 2) != 0)
		{
			result.ParamIntVal1 = reader.ReadVarInt();
		}
		if ((num & 4) != 0)
		{
			result.ParamPositionX = reader.ReadFloat();
			result.ParamPositionY = reader.ReadFloat();
			result.ParamPositionZ = reader.ReadFloat();
		}
		return result;
	}

	public static void WriteUnitStateResponse(this NetworkWriter writer, UnitStateMessageResponse_S2C message)
	{
		byte b = 0;
		if (message.ParamUIntVal1 != 0L)
		{
			b |= 1;
		}
		if (message.ParamIntVal1 != 0)
		{
			b |= 2;
		}
		if (message.ParamPositionX != 0f || message.ParamPositionY != 0f || message.ParamPositionZ != 0f)
		{
			b |= 4;
		}
		writer.WriteVarULong(message.UnitUID);
		writer.WriteByte(message.StateIDValue);
		writer.WriteByte(message.Flags);
		writer.WriteByte(b);
		if ((b & 1) != 0)
		{
			writer.WriteVarULong(message.ParamUIntVal1);
		}
		if ((b & 2) != 0)
		{
			writer.WriteVarInt(message.ParamIntVal1);
		}
		if ((b & 4) != 0)
		{
			writer.WriteFloat(message.ParamPositionX);
			writer.WriteFloat(message.ParamPositionY);
			writer.WriteFloat(message.ParamPositionZ);
		}
	}

	public static UnitStateMessageResponse_S2C ReadUnitStateResponse(this NetworkReader reader)
	{
		UnitStateMessageResponse_S2C result = new UnitStateMessageResponse_S2C
		{
			UnitUID = reader.ReadVarULong(),
			StateIDValue = reader.ReadByte(),
			Flags = reader.ReadByte()
		};
		byte num = reader.ReadByte();
		if ((num & 1) != 0)
		{
			result.ParamUIntVal1 = reader.ReadVarULong();
		}
		if ((num & 2) != 0)
		{
			result.ParamIntVal1 = reader.ReadVarInt();
		}
		if ((num & 4) != 0)
		{
			result.ParamPositionX = reader.ReadFloat();
			result.ParamPositionY = reader.ReadFloat();
			result.ParamPositionZ = reader.ReadFloat();
		}
		return result;
	}
}
