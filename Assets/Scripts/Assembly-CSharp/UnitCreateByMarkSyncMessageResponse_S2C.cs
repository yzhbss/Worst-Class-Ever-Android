using System.Collections.Generic;
using Mirror;

public struct UnitCreateByMarkSyncMessageResponse_S2C : NetworkMessage
{
	public uint RequestId;

	public int Offset;

	public bool IsLast;

	public List<MarkedUnitSpawn> Entries;
}
