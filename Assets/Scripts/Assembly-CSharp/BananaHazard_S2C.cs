using Mirror;
using UnityEngine;

public struct BananaHazard_S2C : NetworkMessage
{
	public ulong itemUID;

	public uint version;

	public Vector3 position;
}
