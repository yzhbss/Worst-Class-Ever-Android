using Mirror;
using UnityEngine;

public struct TaserImpact_C2S : NetworkMessage
{
	public ulong itemUID;

	public ulong targetUID;

	public ulong dronePilotUID;

	public ulong droneToken;

	public Vector3 position;

	public bool collided;
}
