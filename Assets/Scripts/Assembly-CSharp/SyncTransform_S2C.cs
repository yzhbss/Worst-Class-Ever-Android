using Mirror;
using School.Net.Serialization;
using UnityEngine;

[GenerateSyncSerialization("SyncTransformResponse", SerializationClass = "SyncTransformMessageSerialization", OptionalMaskOrder = 4)]
[SyncGroup(1, Mode = ESyncGroupMode.OmitZero)]
[SyncGroup(2, Mode = ESyncGroupMode.OmitZero)]
[SyncGroup(4, Mode = ESyncGroupMode.OmitZero)]
public struct SyncTransform_S2C : NetworkMessage
{
	[SyncField(0)]
	public uint UnitID;

	[SyncField(1)]
	public ulong UnitUID;

	[SyncField(2)]
	public uint Sequence;

	[SyncField(3)]
	public int ServerTick;

	[SyncField(5, Group = 2)]
	public double ServerTime;

	[SyncField(6)]
	public int PositionX;

	[SyncField(7)]
	public short PositionY;

	[SyncField(8)]
	public int PositionZ;

	[SyncField(9)]
	public ushort RotationX;

	[SyncField(10)]
	public ushort RotationY;

	[SyncField(11)]
	public ushort RotationZ;

	[SyncField(12, Group = 1)]
	public short RigidVelocityX;

	[SyncField(13, Group = 1)]
	public short RigidVelocityY;

	[SyncField(14, Group = 1)]
	public short RigidVelocityZ;

	[SyncField(15)]
	public byte Flags;

	[SyncField(16)]
	public uint PoseEpoch;

	[SyncField(17, Group = 4)]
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

	public bool IsFlightSnapshot => (Flags & 8) != 0;

	public bool IsLeftoversDrop => (Flags & 0x10) != 0;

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
