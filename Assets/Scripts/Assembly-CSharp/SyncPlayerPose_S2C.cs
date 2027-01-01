using Mirror;

public struct SyncPlayerPose_S2C : NetworkMessage
{
	public SyncPlayerPose_C2S Pose;

	public uint UnitID;

	public int ServerTick;

	internal SyncTransform_S2C Body => new SyncTransform_S2C
	{
		UnitID = UnitID,
		UnitUID = Pose.UnitUID,
		PoseEpoch = Pose.PoseEpoch,
		ServerTick = ServerTick,
		Sequence = Pose.BodySequence,
		PositionX = Pose.PositionX,
		PositionY = Pose.PositionY,
		PositionZ = Pose.PositionZ,
		RotationX = Pose.RotationX,
		RotationY = Pose.RotationY,
		RotationZ = Pose.RotationZ
	};

	internal SyncHeadTransform_S2C Head => new SyncHeadTransform_S2C
	{
		UnitID = UnitID,
		UnitUID = Pose.UnitUID,
		PoseEpoch = Pose.PoseEpoch,
		ServerTick = ServerTick,
		Sequence = Pose.HeadSequence,
		RotationX = Pose.HeadRotationX,
		RotationY = Pose.HeadRotationY,
		RotationZ = Pose.HeadRotationZ
	};
}
