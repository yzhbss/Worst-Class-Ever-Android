using Mirror;
using UnityEngine;

public struct ActivateRadioBroadcast_C2S : NetworkMessage
{
	public ulong unitUID;

	public Vector3 hitPoint;
}
