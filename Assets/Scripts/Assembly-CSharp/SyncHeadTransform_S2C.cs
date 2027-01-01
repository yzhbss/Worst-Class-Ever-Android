using Mirror;
using School.Net.Serialization;
using UnityEngine;

[GenerateSyncSerialization("SyncHeadTransformResponse", SerializationClass = "SyncTransformMessageSerialization")]
public struct SyncHeadTransform_S2C : NetworkMessage
{
	[SyncField(0)]
	public uint UnitID;

	[SyncField(1)]
	public ulong UnitUID;

	[SyncField(2)]
	public uint Sequence;

	[SyncField(3)]
	public ushort RotationX;

	[SyncField(4)]
	public ushort RotationY;

	[SyncField(5)]
	public ushort RotationZ;

	[SyncField(6)]
	public uint PoseEpoch;

	[SyncField(7)]
	public int ServerTick;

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
}
