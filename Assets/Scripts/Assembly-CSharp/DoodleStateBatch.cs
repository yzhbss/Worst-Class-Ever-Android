using System;
using Mirror;

public struct DoodleStateBatch : NetworkMessage
{
	public ArraySegment<DoodleState> states;
}
