using Mirror;

public static class ExamWriteResultSerialization
{
	public static void WriteExamWriteResult(this NetworkWriter writer, ExamWriteResult result)
	{
		writer.WriteVarUInt(result.Epoch);
		writer.WriteVarULong(result.UserUID);
		writer.WriteVarULong(result.PaperUID);
		writer.WriteVarUInt(result.RequestID);
		writer.WriteByte((byte)result.Status);
		writer.WriteBool(result.CompletionBonusAwarded);
		writer.WriteVarInt(result.Question);
		if (result.Status == ExamWriteStatus.Completed)
		{
			writer.WriteUInt(result.Revision);
		}
	}

	public static ExamWriteResult ReadExamWriteResult(this NetworkReader reader)
	{
		ExamWriteResult result = new ExamWriteResult
		{
			Epoch = reader.ReadVarUInt(),
			UserUID = reader.ReadVarULong(),
			PaperUID = reader.ReadVarULong(),
			RequestID = reader.ReadVarUInt(),
			Status = (ExamWriteStatus)reader.ReadByte(),
			CompletionBonusAwarded = reader.ReadBool(),
			Question = reader.ReadVarInt()
		};
		if (result.Status == ExamWriteStatus.Completed && reader.Remaining > 0)
		{
			result.Revision = reader.ReadUInt();
		}
		return result;
	}
}
