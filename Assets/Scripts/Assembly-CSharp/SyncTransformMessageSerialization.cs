using Mirror;

public static class SyncTransformMessageSerialization
{
	private const int mGeneratedProtocolGuard = 4;

	public const int GeneratedSyncTransformRequestSchemaVersion = 1;

	public const int GeneratedSyncTransformResponseSchemaVersion = 1;

	public const int GeneratedSyncHeadTransformRequestSchemaVersion = 1;

	public const int GeneratedSyncHeadTransformResponseSchemaVersion = 1;

	public const int GeneratedSyncPlayerPoseRequestSchemaVersion = 1;

	public static void WriteSyncTransformRequest(this NetworkWriter writer, SyncTransform_C2S message)
	{
		byte b = 0;
		if (message.RigidVelocityX != 0 || message.RigidVelocityY != 0 || message.RigidVelocityZ != 0)
		{
			b |= 2;
		}
		if (message.FlightId != 0)
		{
			b |= 0x10;
		}
		writer.WriteVarUInt(message.UnitID);
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.Sequence);
		writer.WriteByte(b);
		writer.WriteVarInt(message.PositionX);
		writer.WriteShort(message.PositionY);
		writer.WriteVarInt(message.PositionZ);
		writer.WriteUShort(message.RotationX);
		writer.WriteUShort(message.RotationY);
		writer.WriteUShort(message.RotationZ);
		if ((b & 2) != 0)
		{
			writer.WriteShort(message.RigidVelocityX);
			writer.WriteShort(message.RigidVelocityY);
			writer.WriteShort(message.RigidVelocityZ);
		}
		writer.WriteByte(message.Flags);
		writer.WriteVarUInt(message.PoseEpoch);
		if ((b & 0x10) != 0)
		{
			writer.WriteVarUInt(message.FlightId);
		}
	}

	public static SyncTransform_C2S ReadSyncTransformRequest(this NetworkReader reader)
	{
		SyncTransform_C2S result = new SyncTransform_C2S
		{
			UnitID = reader.ReadVarUInt(),
			UnitUID = reader.ReadVarULong(),
			Sequence = reader.ReadVarUInt()
		};
		byte num = reader.ReadByte();
		result.PositionX = reader.ReadVarInt();
		result.PositionY = reader.ReadShort();
		result.PositionZ = reader.ReadVarInt();
		result.RotationX = reader.ReadUShort();
		result.RotationY = reader.ReadUShort();
		result.RotationZ = reader.ReadUShort();
		if ((num & 2) != 0)
		{
			result.RigidVelocityX = reader.ReadShort();
			result.RigidVelocityY = reader.ReadShort();
			result.RigidVelocityZ = reader.ReadShort();
		}
		result.Flags = reader.ReadByte();
		result.PoseEpoch = reader.ReadVarUInt();
		if ((num & 0x10) != 0)
		{
			result.FlightId = reader.ReadVarUInt();
		}
		return result;
	}

	public static void WriteSyncTransformResponse(this NetworkWriter writer, SyncTransform_S2C message)
	{
		byte b = 0;
		if (message.RigidVelocityX != 0 || message.RigidVelocityY != 0 || message.RigidVelocityZ != 0)
		{
			b |= 2;
		}
		if (message.ServerTime != 0.0)
		{
			b |= 4;
		}
		if (message.FlightId != 0)
		{
			b |= 0x10;
		}
		writer.WriteVarUInt(message.UnitID);
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.Sequence);
		writer.WriteVarInt(message.ServerTick);
		writer.WriteByte(b);
		if ((b & 4) != 0)
		{
			writer.WriteDouble(message.ServerTime);
		}
		writer.WriteVarInt(message.PositionX);
		writer.WriteShort(message.PositionY);
		writer.WriteVarInt(message.PositionZ);
		writer.WriteUShort(message.RotationX);
		writer.WriteUShort(message.RotationY);
		writer.WriteUShort(message.RotationZ);
		if ((b & 2) != 0)
		{
			writer.WriteShort(message.RigidVelocityX);
			writer.WriteShort(message.RigidVelocityY);
			writer.WriteShort(message.RigidVelocityZ);
		}
		writer.WriteByte(message.Flags);
		writer.WriteVarUInt(message.PoseEpoch);
		if ((b & 0x10) != 0)
		{
			writer.WriteVarUInt(message.FlightId);
		}
	}

	public static SyncTransform_S2C ReadSyncTransformResponse(this NetworkReader reader)
	{
		SyncTransform_S2C result = new SyncTransform_S2C
		{
			UnitID = reader.ReadVarUInt(),
			UnitUID = reader.ReadVarULong(),
			Sequence = reader.ReadVarUInt(),
			ServerTick = reader.ReadVarInt()
		};
		byte num = reader.ReadByte();
		if ((num & 4) != 0)
		{
			result.ServerTime = reader.ReadDouble();
		}
		result.PositionX = reader.ReadVarInt();
		result.PositionY = reader.ReadShort();
		result.PositionZ = reader.ReadVarInt();
		result.RotationX = reader.ReadUShort();
		result.RotationY = reader.ReadUShort();
		result.RotationZ = reader.ReadUShort();
		if ((num & 2) != 0)
		{
			result.RigidVelocityX = reader.ReadShort();
			result.RigidVelocityY = reader.ReadShort();
			result.RigidVelocityZ = reader.ReadShort();
		}
		result.Flags = reader.ReadByte();
		result.PoseEpoch = reader.ReadVarUInt();
		if ((num & 0x10) != 0)
		{
			result.FlightId = reader.ReadVarUInt();
		}
		return result;
	}

	public static void WriteSyncHeadTransformRequest(this NetworkWriter writer, SyncHeadTransform_C2S message)
	{
		writer.WriteVarUInt(message.UnitID);
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.Sequence);
		writer.WriteUShort(message.RotationX);
		writer.WriteUShort(message.RotationY);
		writer.WriteUShort(message.RotationZ);
		writer.WriteVarUInt(message.PoseEpoch);
		writer.WriteBool(message.IsCritical);
	}

	public static SyncHeadTransform_C2S ReadSyncHeadTransformRequest(this NetworkReader reader)
	{
		return new SyncHeadTransform_C2S
		{
			UnitID = reader.ReadVarUInt(),
			UnitUID = reader.ReadVarULong(),
			Sequence = reader.ReadVarUInt(),
			RotationX = reader.ReadUShort(),
			RotationY = reader.ReadUShort(),
			RotationZ = reader.ReadUShort(),
			PoseEpoch = reader.ReadVarUInt(),
			IsCritical = reader.ReadBool()
		};
	}

	public static void WriteSyncHeadTransformResponse(this NetworkWriter writer, SyncHeadTransform_S2C message)
	{
		writer.WriteVarUInt(message.UnitID);
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.Sequence);
		writer.WriteUShort(message.RotationX);
		writer.WriteUShort(message.RotationY);
		writer.WriteUShort(message.RotationZ);
		writer.WriteVarUInt(message.PoseEpoch);
		writer.WriteVarInt(message.ServerTick);
	}

	public static SyncHeadTransform_S2C ReadSyncHeadTransformResponse(this NetworkReader reader)
	{
		return new SyncHeadTransform_S2C
		{
			UnitID = reader.ReadVarUInt(),
			UnitUID = reader.ReadVarULong(),
			Sequence = reader.ReadVarUInt(),
			RotationX = reader.ReadUShort(),
			RotationY = reader.ReadUShort(),
			RotationZ = reader.ReadUShort(),
			PoseEpoch = reader.ReadVarUInt(),
			ServerTick = reader.ReadVarInt()
		};
	}

	public static void WriteSyncPlayerPoseRequest(this NetworkWriter writer, SyncPlayerPose_C2S message)
	{
		writer.WriteVarULong(message.UnitUID);
		writer.WriteVarUInt(message.PoseEpoch);
		writer.WriteVarUInt(message.BodySequence);
		writer.WriteVarUInt(message.HeadSequence);
		writer.WriteVarInt(message.PositionX);
		writer.WriteShort(message.PositionY);
		writer.WriteVarInt(message.PositionZ);
		writer.WriteUShort(message.RotationX);
		writer.WriteUShort(message.RotationY);
		writer.WriteUShort(message.RotationZ);
		writer.WriteUShort(message.HeadRotationX);
		writer.WriteUShort(message.HeadRotationY);
		writer.WriteUShort(message.HeadRotationZ);
	}

	public static SyncPlayerPose_C2S ReadSyncPlayerPoseRequest(this NetworkReader reader)
	{
		return new SyncPlayerPose_C2S
		{
			UnitUID = reader.ReadVarULong(),
			PoseEpoch = reader.ReadVarUInt(),
			BodySequence = reader.ReadVarUInt(),
			HeadSequence = reader.ReadVarUInt(),
			PositionX = reader.ReadVarInt(),
			PositionY = reader.ReadShort(),
			PositionZ = reader.ReadVarInt(),
			RotationX = reader.ReadUShort(),
			RotationY = reader.ReadUShort(),
			RotationZ = reader.ReadUShort(),
			HeadRotationX = reader.ReadUShort(),
			HeadRotationY = reader.ReadUShort(),
			HeadRotationZ = reader.ReadUShort()
		};
	}
}
