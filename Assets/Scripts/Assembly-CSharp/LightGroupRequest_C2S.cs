using Mirror;
using UnityEngine;

public struct LightGroupRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public uint expectedVersion;

	public bool isOn;

	public Vector3 hitPoint;
}
