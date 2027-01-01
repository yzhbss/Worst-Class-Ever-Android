using Mirror;

public struct BalloonLaunch_C2S : NetworkMessage
{
	public BalloonLaunch_S2C launch;

	public int chargeStage;
}
