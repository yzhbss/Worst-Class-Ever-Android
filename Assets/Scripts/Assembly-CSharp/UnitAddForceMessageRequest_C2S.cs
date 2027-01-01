using Mirror;
using UnityEngine;

public struct UnitAddForceMessageRequest_C2S : NetworkMessage
{
	public bool isThrow;

	public ulong throwerUID;

	public uint predictionId;

	public ulong unitUID;

	public Vector3 force;

	public ForceMode forceMode;

	public Vector3 startPos;
}
