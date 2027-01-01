using Mirror;
using UnityEngine;

public struct DroneDeployRequest_C2S : NetworkMessage
{
	public ulong itemUID;

	public ulong airframeUID;

	public Vector3 position;

	public float yaw;
}
