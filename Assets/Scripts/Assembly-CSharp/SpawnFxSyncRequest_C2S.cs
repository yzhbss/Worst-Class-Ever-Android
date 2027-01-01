using Mirror;
using UnityEngine;

public struct SpawnFxSyncRequest_C2S : NetworkMessage
{
	public int EffectId;

	public ulong CreaterUID;

	public float Power;

	public Vector3 BornPosition;

	public Vector3 BornRotation;
}
