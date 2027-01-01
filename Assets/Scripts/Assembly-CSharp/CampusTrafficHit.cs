using Mirror;
using UnityEngine;

public struct CampusTrafficHit : NetworkMessage
{
	public ulong carUID;

	public ulong playerUID;

	public bool firstContact;

	public bool pushesAside;

	public Vector3 pushedPosition;
}
