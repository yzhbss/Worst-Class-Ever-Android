using Mirror;

public static class BalloonMessageSerialization
{
	private const int mGeneratedProtocolGuard = 2;

	public const int GeneratedBalloonBlowStateSchemaVersion = 1;

	public const int GeneratedBalloonFlightStateSchemaVersion = 1;

	public static void WriteBalloonBlowState(this NetworkWriter writer, BalloonBlowState_S2C message)
	{
		byte b = 0;
		if (message.cooldownRemaining != 0f)
		{
			b |= 1;
		}
		writer.WriteVarULong(message.playerUID);
		writer.WriteVarULong(message.balloonUID);
		writer.WriteByte(message.progressValue);
		writer.WriteByte(message.stateFlags);
		writer.WriteByte(b);
		if ((b & 1) != 0)
		{
			writer.WriteFloat(message.cooldownRemaining);
		}
	}

	public static BalloonBlowState_S2C ReadBalloonBlowState(this NetworkReader reader)
	{
		BalloonBlowState_S2C result = new BalloonBlowState_S2C
		{
			playerUID = reader.ReadVarULong(),
			balloonUID = reader.ReadVarULong(),
			progressValue = reader.ReadByte(),
			stateFlags = reader.ReadByte()
		};
		if ((reader.ReadByte() & 1) != 0)
		{
			result.cooldownRemaining = reader.ReadFloat();
		}
		return result;
	}

	public static void WriteBalloonFlightState(this NetworkWriter writer, BalloonFlightState_S2C message)
	{
		writer.WriteVarULong(message.balloonUID);
		writer.WriteVarUInt(message.sequence);
		writer.WriteFloat(message.elapsed);
		writer.WriteFloat(message.sentOffset);
	}

	public static BalloonFlightState_S2C ReadBalloonFlightState(this NetworkReader reader)
	{
		return new BalloonFlightState_S2C
		{
			balloonUID = reader.ReadVarULong(),
			sequence = reader.ReadVarUInt(),
			elapsed = reader.ReadFloat(),
			sentOffset = reader.ReadFloat()
		};
	}
}
