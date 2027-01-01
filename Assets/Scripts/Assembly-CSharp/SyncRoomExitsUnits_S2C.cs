using System.Collections.Generic;
using Mirror;

public struct SyncRoomExitsUnits_S2C : NetworkMessage
{
	public List<RoomPlayerInfo> AllPlayerInfos;

	public List<UnitDataNet> OtherUnits;
}
