using Mirror;

public struct TrickCountChangeMessageRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public float changedCount;

	public ulong sourceLayoutUID;

	public int radioExerciseQuestion;
}
