using System.Collections.Generic;
using Mirror;

public struct BusBoarding_S2C : NetworkMessage
{
	public ulong settingUID;

	public List<UnitTeleportPositionMessageResponse_S2C> passengers;
}
