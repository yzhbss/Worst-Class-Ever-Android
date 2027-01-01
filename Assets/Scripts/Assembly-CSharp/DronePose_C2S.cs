using Mirror;
using UnityEngine;

public struct DronePose_C2S : NetworkMessage
{
	public ulong airframeUID;

	public uint sequence;

	public Vector3 position;

	public float yaw;
}
