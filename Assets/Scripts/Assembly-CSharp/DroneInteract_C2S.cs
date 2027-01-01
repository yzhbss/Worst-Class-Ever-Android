using Mirror;
using UnityEngine;

public struct DroneInteract_C2S : NetworkMessage
{
	public ulong token;

	public ulong target;

	public ulong related;

	public uint press;

	public uint revision;

	public DroneInteractionKind kind;

	public bool value;

	public Vector3 releasePosition;
}
