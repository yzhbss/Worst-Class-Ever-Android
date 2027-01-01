using Mirror;

public struct TrickCountChangeMessageResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public float changedCount;

	public uint phaseSequence;

	public bool playgroundMusic;

	public bool radioExerciseShowtimeTick;

	public int radioExerciseQuestion;

	public ulong sourceLayoutUID;
}
