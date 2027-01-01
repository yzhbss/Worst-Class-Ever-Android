using Mirror;
using UnityEngine;

public struct SpawnFxEffectResponse_S2C : NetworkMessage
{
	public int EffectId;

	public ulong FromUID;

	public float Power;

	public Vector3 BornPosition;

	public Vector3 Offset;

	public float duration;

	public EUnitPartType PartType;

	public FlashFaceTiming flashTiming;
}
