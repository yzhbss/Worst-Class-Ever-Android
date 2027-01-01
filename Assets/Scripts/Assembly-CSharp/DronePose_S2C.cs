using Mirror;
using UnityEngine;

public struct DronePose_S2C : NetworkMessage
{
	public ulong pilot;

	public ulong airframeUID;

	public uint sequence;

	public double serverTime;

	public Vector3 position;

	public float yaw;
}
