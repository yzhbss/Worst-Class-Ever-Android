using Mirror;
using UnityEngine;

public struct CampusGateSet_C2S : NetworkMessage
{
	public ulong layoutUID;

	public uint revision;

	public bool open;

	public Vector3 hitPoint;
}
