using Mirror;

public struct RadioExercisePoseState : NetworkMessage
{
	public ulong studentUID;

	public ulong layoutUID;

	public int round;

	public int generation;

	public int revision;

	public bool participating;

	public int trickPose;

	public double trickStart;

	public double trickEnd;

	public double showtimeMusicStart;

	public double showtimeEnd;

	public float poseOffsetSeconds;

	public ulong npcLeaderUID;
}
