using Mirror;

public static class ExpressionMessageSerialization
{
	public static void WriteExpressionRequest(this NetworkWriter writer, ExpressionRequest_C2S message)
	{
		writer.WriteByte((byte)message.Command);
		writer.WriteVarUInt(message.RequestId);
		writer.WriteVarUInt(message.InterruptEpoch);
		writer.WriteVarInt(message.ExpressionId);
		writer.WriteVarUInt(message.CancelThroughRequestId);
	}

	public static ExpressionRequest_C2S ReadExpressionRequest(this NetworkReader reader)
	{
		return new ExpressionRequest_C2S
		{
			Command = (EExpressionCommand)reader.ReadByte(),
			RequestId = reader.ReadVarUInt(),
			InterruptEpoch = reader.ReadVarUInt(),
			ExpressionId = reader.ReadVarInt(),
			CancelThroughRequestId = reader.ReadVarUInt()
		};
	}

	public static void WriteExpressionState(this NetworkWriter writer, ExpressionState_S2C message)
	{
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.Revision);
		writer.WriteVarUInt(message.InterruptEpoch);
		writer.WriteVarInt(message.ExpressionId);
		writer.WriteVarUInt(message.PlaybackId);
		writer.WriteVarUInt(message.LastRequestId);
		writer.WriteVarUInt(message.ReplyRequestId);
		writer.WriteBool(message.Accepted);
	}

	public static ExpressionState_S2C ReadExpressionState(this NetworkReader reader)
	{
		return new ExpressionState_S2C
		{
			UnitUID = reader.ReadVarULong(),
			Revision = reader.ReadVarUInt(),
			InterruptEpoch = reader.ReadVarUInt(),
			ExpressionId = reader.ReadVarInt(),
			PlaybackId = reader.ReadVarUInt(),
			LastRequestId = reader.ReadVarUInt(),
			ReplyRequestId = reader.ReadVarUInt(),
			Accepted = reader.ReadBool()
		};
	}
}
