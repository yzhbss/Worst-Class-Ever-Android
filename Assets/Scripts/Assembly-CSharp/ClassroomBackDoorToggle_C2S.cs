using Mirror;
using UnityEngine;

public struct ClassroomBackDoorToggle_C2S : NetworkMessage
{
	public ulong unitUID;

	public bool open;

	public Vector3 hitPoint;
}
