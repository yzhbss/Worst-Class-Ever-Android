using Mirror;
using UnityEngine;

public struct CorridorReturn_S2C : NetworkMessage
{
	public ulong playerUID;

	public bool success;

	public string tip;

	public Vector3 position;

	public Vector3 rotation;
}
