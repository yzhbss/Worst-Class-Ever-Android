using Mirror;
using School.Net.Serialization;
using UnityEngine;

[GenerateSyncSerialization("SyncTransformRequest", SerializationClass = "SyncTransformMessageSerialization", OptionalMaskOrder = 3)]
[SyncGroup(1, Mode = ESyncGroupMode.OmitZero)]
[SyncGroup(4, Mode = ESyncGroupMode.OmitZero)]
public struct SyncTransform_C2S : NetworkMessage
{
	[SyncField(0)]
	public uint UnitID;

	[SyncField(1)]
	public ulong UnitUID;

	[SyncField(2)]
	public uint Sequence;

	[SyncField(4)]
	public int PositionX;

	[SyncField(5)]
	public short PositionY;

	[SyncField(6)]
	public int PositionZ;

	[SyncField(7)]
	public ushort RotationX;

	[SyncField(8)]
	public ushort RotationY;

	[SyncField(9)]
	public ushort RotationZ;

	[SyncField(10, Group = 1)]
	public short RigidVelocityX;

	[SyncField(11, Group = 1)]
	public short RigidVelocityY;

	[SyncField(12, Group = 1)]
	public short RigidVelocityZ;

	[SyncField(13)]
	public byte Flags;

	[SyncField(14)]
	public uint PoseEpoch;

	[SyncField(15, Group = 4)]
	public uint FlightId;

	public bool IsCritical
	{
		get
		{
			return (Flags & 4) != 0;
		}
		set
		{
			Flags = (value ? ((byte)(Flags | 4)) : ((byte)(Flags & -5)));
		}
	}

	public bool IsFlightSnapshot
	{
		get
		{
			return (Flags & 8) != 0;
		}
		set
		{
			Flags = (value ? ((byte)(Flags | 8)) : ((byte)(Flags & -9)));
		}
	}

	public bool IsLeftoversDrop
	{
		get
		{
			return (Flags & 0x10) != 0;
		}
		set
		{
			Flags = (value ? ((byte)(Flags | 0x10)) : ((byte)(Flags & -17)));
		}
	}

	public Vector3 Position
	{
		get
		{
			return new Vector3(SyncTransformCompression.DequantizeHorizontalPosition(PositionX), SyncTransformCompression.DequantizeVerticalPosition(PositionY), SyncTransformCompression.DequantizeHorizontalPosition(PositionZ));
		}
		set
		{
			PositionX = SyncTransformCompression.QuantizeHorizontalPosition(value.x);
			PositionY = SyncTransformCompression.QuantizeVerticalPosition(value.y);
			PositionZ = SyncTransformCompression.QuantizeHorizontalPosition(value.z);
		}
	}

	public Vector3 Rotation
	{
		get
		{
			return new Vector3(SyncTransformCompression.DequantizeRotation(RotationX), SyncTransformCompression.DequantizeRotation(RotationY), SyncTransformCompression.DequantizeRotation(RotationZ));
		}
		set
		{
			RotationX = SyncTransformCompression.QuantizeRotation(value.x);
			RotationY = SyncTransformCompression.QuantizeRotation(value.y);
			RotationZ = SyncTransformCompression.QuantizeRotation(value.z);
		}
	}

	public Vector3 RigidVelocity
	{
		get
		{
			return new Vector3(SyncTransformCompression.DequantizeVelocity(RigidVelocityX), SyncTransformCompression.DequantizeVelocity(RigidVelocityY), SyncTransformCompression.DequantizeVelocity(RigidVelocityZ));
		}
		set
		{
			RigidVelocityX = SyncTransformCompression.QuantizeVelocity(value.x);
			RigidVelocityY = SyncTransformCompression.QuantizeVelocity(value.y);
			RigidVelocityZ = SyncTransformCompression.QuantizeVelocity(value.z);
		}
	}
}
