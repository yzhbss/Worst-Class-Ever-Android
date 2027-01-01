using Mirror;
using UnityEngine;

public struct UnitAddForceMessageResponse_S2C : NetworkMessage
{
	public bool isThrow;

	public ulong throwerUID;

	public uint predictionId;

	public uint flightId;

	public int serverTick;

	public ulong unitUID;

	public Vector3 force;

	public ForceMode forceMode;

	public Vector3 startPos;
}
