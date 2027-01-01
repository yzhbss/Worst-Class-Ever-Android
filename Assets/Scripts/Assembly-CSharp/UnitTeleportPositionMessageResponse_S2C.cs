using Mirror;
using UnityEngine;

public struct UnitTeleportPositionMessageResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public Vector3 position;

	public Vector3 rotation;

	public int floor;
}
