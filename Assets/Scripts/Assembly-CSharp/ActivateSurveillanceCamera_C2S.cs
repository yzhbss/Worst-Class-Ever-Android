using Mirror;
using UnityEngine;

public struct ActivateSurveillanceCamera_C2S : NetworkMessage
{
	public ulong cameraUID;

	public Vector3 hitPoint;
}
