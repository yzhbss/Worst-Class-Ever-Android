using Mirror;

public struct CampusSpeakerState_S2C : NetworkMessage
{
	public ulong itemUID;

	public bool secondTrack;

	public bool playing;

	public double startedAt;
}
