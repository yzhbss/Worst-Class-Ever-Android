using System;
using System.IO;
using Mirror;

public static class ExamSyncRequestSerialization
{
	internal const int MaxPapers = 32;

	public static void WriteExamSyncRequest(this NetworkWriter writer, ExamSyncRequest request)
	{
		writer.WriteVarULong(request.PaperUID);
		writer.WriteVarULong(request.ItemUID);
		ulong[] otherPaperUIDs = request.OtherPaperUIDs;
		if (otherPaperUIDs != null && otherPaperUIDs.Length != 0)
		{
			if (otherPaperUIDs.Length >= 32)
			{
				throw new ArgumentOutOfRangeException("OtherPaperUIDs");
			}
			writer.WriteByte((byte)otherPaperUIDs.Length);
			ulong[] array = otherPaperUIDs;
			foreach (ulong value in array)
			{
				writer.WriteVarULong(value);
			}
		}
	}

	public static ExamSyncRequest ReadExamSyncRequest(this NetworkReader reader)
	{
		ExamSyncRequest result = new ExamSyncRequest
		{
			PaperUID = reader.ReadVarULong(),
			ItemUID = reader.ReadVarULong()
		};
		if (reader.Remaining == 0)
		{
			return result;
		}
		int num = reader.ReadByte();
		if (result.PaperUID == 0L || result.ItemUID != 0L || num == 0 || num >= 32 || reader.Remaining < num)
		{
			throw new InvalidDataException("无效的试卷查询长度");
		}
		result.OtherPaperUIDs = new ulong[num];
		for (int i = 0; i < num; i++)
		{
			result.OtherPaperUIDs[i] = reader.ReadVarULong();
		}
		return result;
	}
}
