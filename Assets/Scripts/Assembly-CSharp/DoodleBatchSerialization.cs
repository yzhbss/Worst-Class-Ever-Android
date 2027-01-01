using System;
using System.IO;
using Mirror;

public static class DoodleBatchSerialization
{
	internal const int MaxBoards = 32;

	public static void WriteDoodleRequest(this NetworkWriter writer, DoodleRequest edit)
	{
		writer.WriteVarULong(edit.boardUID);
		writer.WriteVarUInt(edit.revision);
		writer.WriteVarUInt(edit.edit);
		writer.WriteBool(edit.prankPage);
		writer.WriteFloat(edit.fill);
	}

	public static DoodleRequest ReadDoodleRequest(this NetworkReader reader)
	{
		return new DoodleRequest
		{
			boardUID = reader.ReadVarULong(),
			revision = reader.ReadVarUInt(),
			edit = reader.ReadVarUInt(),
			prankPage = reader.ReadBool(),
			fill = reader.ReadFloat()
		};
	}

	public static void WriteDoodleQuery(this NetworkWriter writer, DoodleQuery query)
	{
		writer.WriteVarULong(query.boardUID);
		if (query.otherBoards != null && query.otherBoards.Length != 0)
		{
			if (query.otherBoards.Length >= 32)
			{
				throw new ArgumentOutOfRangeException("query");
			}
			writer.WriteByte((byte)query.otherBoards.Length);
			ulong[] otherBoards = query.otherBoards;
			foreach (ulong value in otherBoards)
			{
				writer.WriteVarULong(value);
			}
		}
	}

	public static DoodleQuery ReadDoodleQuery(this NetworkReader reader)
	{
		DoodleQuery result = new DoodleQuery
		{
			boardUID = reader.ReadVarULong()
		};
		if (reader.Remaining == 0)
		{
			return result;
		}
		int num = reader.ReadByte();
		if (num < 1 || num >= 32 || reader.Remaining < num)
		{
			throw new InvalidDataException("画板查询数量无效");
		}
		result.otherBoards = new ulong[num];
		for (int i = 0; i < num; i++)
		{
			result.otherBoards[i] = reader.ReadVarULong();
		}
		return result;
	}

	public static void WriteDoodleStateBatch(this NetworkWriter writer, DoodleStateBatch batch)
	{
		ArraySegment<DoodleState> states = batch.states;
		if (states.Count > 32)
		{
			throw new ArgumentOutOfRangeException("batch");
		}
		writer.WriteByte((byte)states.Count);
		for (int i = 0; i < states.Count; i++)
		{
			writer.Write(states.Array[states.Offset + i]);
		}
	}

	public static DoodleStateBatch ReadDoodleStateBatch(this NetworkReader reader)
	{
		int num = reader.ReadByte();
		if (num > 32)
		{
			throw new InvalidDataException("画板状态数量无效");
		}
		DoodleState[] array = new DoodleState[num];
		for (int i = 0; i < num; i++)
		{
			array[i] = reader.Read<DoodleState>();
		}
		return new DoodleStateBatch
		{
			states = new ArraySegment<DoodleState>(array)
		};
	}
}
