using Mirror;

public struct ReceiveQuestMessageResponse_S2C : NetworkMessage
{
	public int questID;

	public int targetScore;

	public int timeLimit;
}
