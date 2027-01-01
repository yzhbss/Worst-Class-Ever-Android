using System.Collections.Generic;
using Mirror;

public struct LeaveLevelSceneResponse : NetworkMessage
{
	public List<RoomPlayerBackData> RoomPlayerBackData;
}
