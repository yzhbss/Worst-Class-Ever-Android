using Mirror;
using UnityEngine;

public struct TaserFired_S2C : NetworkMessage
{
	public ulong itemUID;

	public ulong userUID;

	public bool accepted;

	public Vector3 origin;

	public Vector3 direction;

	public float speed;

	public float range;

	public float radius;

	public float stunDuration;
}
