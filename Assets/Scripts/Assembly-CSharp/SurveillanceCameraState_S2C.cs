using Mirror;

public struct SurveillanceCameraState_S2C : NetworkMessage
{
	public ulong unitUID;

	public SurveillanceCameraState state;

	public double endTime;

	public ulong targetUID;
}
