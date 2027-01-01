using Mirror;

public static class AnimationMessageSerialization
{
	private const int mGeneratedProtocolGuard = 2;

	public const int GeneratedChangeAnimationRequestSchemaVersion = 1;

	public const int GeneratedChangeAnimationResponseSchemaVersion = 1;

	public static void WriteChangeAnimationRequest(this NetworkWriter writer, ChangeAnimationRequest_C2S message)
	{
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarInt(message.ParamHash);
		writer.WriteByte(message.ParamTypeValue);
		writer.WriteByte(message.Flags);
		if (message.ParamTypeValue == 3)
		{
			writer.WriteVarInt(message.IntValue);
		}
		if (message.ParamTypeValue == 2)
		{
			writer.WriteFloat(message.FloatValue);
		}
	}

	public static ChangeAnimationRequest_C2S ReadChangeAnimationRequest(this NetworkReader reader)
	{
		ChangeAnimationRequest_C2S result = new ChangeAnimationRequest_C2S
		{
			UnitUID = reader.ReadVarULong(),
			ParamHash = reader.ReadVarInt(),
			ParamTypeValue = reader.ReadByte(),
			Flags = reader.ReadByte()
		};
		if (result.ParamTypeValue == 3)
		{
			result.IntValue = reader.ReadVarInt();
		}
		if (result.ParamTypeValue == 2)
		{
			result.FloatValue = reader.ReadFloat();
		}
		return result;
	}

	public static void WriteChangeAnimationResponse(this NetworkWriter writer, ChangeAnimationResponse_S2C message)
	{
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarInt(message.ParamHash);
		writer.WriteByte(message.ParamTypeValue);
		writer.WriteByte(message.Flags);
		if (message.ParamTypeValue == 3)
		{
			writer.WriteVarInt(message.IntValue);
		}
		if (message.ParamTypeValue == 2)
		{
			writer.WriteFloat(message.FloatValue);
		}
	}

	public static ChangeAnimationResponse_S2C ReadChangeAnimationResponse(this NetworkReader reader)
	{
		ChangeAnimationResponse_S2C result = new ChangeAnimationResponse_S2C
		{
			UnitUID = reader.ReadVarULong(),
			ParamHash = reader.ReadVarInt(),
			ParamTypeValue = reader.ReadByte(),
			Flags = reader.ReadByte()
		};
		if (result.ParamTypeValue == 3)
		{
			result.IntValue = reader.ReadVarInt();
		}
		if (result.ParamTypeValue == 2)
		{
			result.FloatValue = reader.ReadFloat();
		}
		return result;
	}
}
