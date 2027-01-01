using Mirror;
using UnityEngine;

public struct TaserHit_S2C : NetworkMessage
{
	public ulong itemUID;

	public ulong userUID;

	public ulong targetUID;

	public Vector3 position;

	public float stunDuration;

	public bool collided;
}
