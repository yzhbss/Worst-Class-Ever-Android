using Mirror;
using School.Net.Serialization;

[GenerateSyncSerialization("SyncPlayerPoseRequest", SerializationClass = "SyncTransformMessageSerialization")]
public struct SyncPlayerPose_C2S : NetworkMessage
{
	[SyncField(0)]
	public ulong UnitUID;

	[SyncField(1)]
	public uint PoseEpoch;

	[SyncField(2)]
	public uint BodySequence;

	[SyncField(3)]
	public uint HeadSequence;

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

	[SyncField(10)]
	public ushort HeadRotationX;

	[SyncField(11)]
	public ushort HeadRotationY;

	[SyncField(12)]
	public ushort HeadRotationZ;

	internal SyncPlayerPose_C2S(SyncTransform_C2S body, SyncHeadTransform_C2S head)
	{
		UnitUID = body.UnitUID;
		PoseEpoch = body.PoseEpoch;
		BodySequence = body.Sequence;
		HeadSequence = head.Sequence;
		PositionX = body.PositionX;
		PositionY = body.PositionY;
		PositionZ = body.PositionZ;
		RotationX = body.RotationX;
		RotationY = body.RotationY;
		RotationZ = body.RotationZ;
		HeadRotationX = head.RotationX;
		HeadRotationY = head.RotationY;
		HeadRotationZ = head.RotationZ;
	}
}
