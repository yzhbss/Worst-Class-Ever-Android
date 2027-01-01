using Mirror;
using UnityEngine;

public struct InkHitMessage : NetworkMessage
{
	public ulong itemUID;

	public ulong targetUID;

	public float duration;

	public Vector3 point;
}
