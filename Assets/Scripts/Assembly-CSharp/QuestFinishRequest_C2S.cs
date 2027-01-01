using System.Collections.Generic;
using Mirror;

public struct QuestFinishRequest_C2S : NetworkMessage
{
	public List<ulong> escapedPlayerUIDs;

	public int currentScore;
}
