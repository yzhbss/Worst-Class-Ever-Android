using Mirror;
using UnityEngine;

public struct SpawnFxSyncResponse_S2C : NetworkMessage
{
	public int EffectId;

	public ulong CreaterUID;

	public float Power;

	public Vector3 BornPosition;

	public Vector3 BornRotation;
}
