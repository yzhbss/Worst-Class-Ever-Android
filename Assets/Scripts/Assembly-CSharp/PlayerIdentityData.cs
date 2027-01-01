using System;
using System.Buffers;
using MemoryPack;
using MemoryPack.Formatters;
using MemoryPack.Internal;

[MemoryPackable(GenerateType.VersionTolerant)]
public class PlayerIdentityData : IMemoryPackable<PlayerIdentityData>, IMemoryPackFormatterRegister
{
	[Preserve]
	private sealed class PlayerIdentityDataFormatter : MemoryPackFormatter<PlayerIdentityData>
	{
		[Preserve]
		public override void Serialize<TBufferWriter>(ref MemoryPackWriter<TBufferWriter> writer, ref PlayerIdentityData value)
		{
			PlayerIdentityData.Serialize(ref writer, ref value);
		}

		[Preserve]
		public override void Deserialize(ref MemoryPackReader reader, ref PlayerIdentityData value)
		{
			PlayerIdentityData.Deserialize(ref reader, ref value);
		}
	}

	[MemoryPackOrder(0)]
	public string PlayerID;

	static PlayerIdentityData()
	{
		RegisterFormatter();
	}

	[Preserve]
	public static void RegisterFormatter()
	{
		if (!MemoryPackFormatterProvider.IsRegistered<PlayerIdentityData>())
		{
			MemoryPackFormatterProvider.Register(new PlayerIdentityDataFormatter());
		}
		if (!MemoryPackFormatterProvider.IsRegistered<PlayerIdentityData[]>())
		{
			MemoryPackFormatterProvider.Register(new ArrayFormatter<PlayerIdentityData>());
		}
	}

	[Preserve]
	public static void Serialize<TBufferWriter>(ref MemoryPackWriter<TBufferWriter> writer, ref PlayerIdentityData? value) where TBufferWriter : class, IBufferWriter<byte>
	{
		if (value == null)
		{
			writer.WriteNullObjectHeader();
			return;
		}
		writer.WriteObjectHeader(1);
		writer.WriteVarInt(writer.GetStringWriteLength(value.PlayerID));
		writer.WriteString(value.PlayerID);
	}

	[Preserve]
	public static void Deserialize(ref MemoryPackReader reader, ref PlayerIdentityData? value)
	{
		if (!reader.TryReadObjectHeader(out var memberCount))
		{
			value = null;
			return;
		}
		Span<int> span = stackalloc int[(int)memberCount];
		for (int i = 0; i < memberCount; i++)
		{
			span[i] = reader.ReadVarIntInt32();
		}
		int num = 1;
		string playerID;
		if (memberCount == 1)
		{
			if (value != null)
			{
				playerID = value.PlayerID;
				if (span[0] != 0)
				{
					playerID = reader.ReadString();
				}
				goto IL_00ab;
			}
			playerID = ((span[0] != 0) ? reader.ReadString() : null);
		}
		else
		{
			playerID = ((value != null) ? value.PlayerID : null);
			if (memberCount != 0)
			{
				if (span[0] != 0)
				{
					playerID = reader.ReadString();
				}
				_ = 1;
			}
			if (value != null)
			{
				goto IL_00ab;
			}
		}
		value = new PlayerIdentityData
		{
			PlayerID = playerID
		};
		goto IL_00c3;
		IL_00c3:
		if (memberCount != num)
		{
			for (int j = num; j < memberCount; j++)
			{
				reader.Advance(span[j]);
			}
		}
		return;
		IL_00ab:
		value.PlayerID = playerID;
		goto IL_00c3;
	}
}
