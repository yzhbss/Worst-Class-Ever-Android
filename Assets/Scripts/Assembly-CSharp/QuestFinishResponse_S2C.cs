using System.Collections.Generic;
using Mirror;

public struct QuestFinishResponse_S2C : NetworkMessage
{
	public List<ulong> escapedPlayerUIDs;

	public int currentScore;
}
