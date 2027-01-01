using Mirror;
using UnityEngine;

public struct NpcShieldResponse_S2C : NetworkMessage
{
	public ulong pliersUID;

	public ulong carrierUID;

	public ulong npcUID;

	public bool release;

	public Vector3 position;

	public float yaw;
}
