using Mirror;

public struct ToiletState_S2C : NetworkMessage
{
	public ulong unitUID;

	public ulong userUID;

	public ulong itemUID;

	public ToiletOperation operation;

	public bool value;

	public bool flush;

	public MountingPointDataNet mountingPoint;

	public double flushEndTime;

	public double flushPauseTime;
}
