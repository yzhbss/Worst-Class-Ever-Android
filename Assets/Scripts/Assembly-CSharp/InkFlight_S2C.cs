using Mirror;
using UnityEngine;

public struct InkFlight_S2C : NetworkMessage
{
	public ulong itemUID;

	public ulong throwerUID;

	public Vector3 start;
}
