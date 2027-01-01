using Mirror;

public struct ReceiveQuestMessageRequest_C2S : NetworkMessage
{
	public int questID;

	public int targetScore;

	public int timeLimit;
}
