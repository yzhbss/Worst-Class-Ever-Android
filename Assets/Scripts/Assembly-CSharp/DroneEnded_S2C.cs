using Mirror;
using UnityEngine;

public struct DroneEnded_S2C : NetworkMessage
{
	public ulong pilot;

	public ulong token;

	public Vector3 position;

	public float yaw;

	public bool destroyed;

	public bool expired;
}
