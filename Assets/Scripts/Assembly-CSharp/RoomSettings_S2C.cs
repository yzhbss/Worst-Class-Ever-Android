using System.Collections.Generic;
using Mirror;

public struct RoomSettings_S2C : NetworkMessage
{
	public string RoomName;

	public bool IsPrivate;

	public int PlayerLimit;

	public List<RoomVoiceState> Players;

	public bool ClassBellHostOnly;
}
