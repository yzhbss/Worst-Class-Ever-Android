using Mirror;
using UnityEngine;

public struct UnitTeleportPositionMessageRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public Vector3 position;

	public Vector3 rotation;

	public int floor;
}
