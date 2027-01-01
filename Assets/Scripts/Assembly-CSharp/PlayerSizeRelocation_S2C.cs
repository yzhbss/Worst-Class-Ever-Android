using Mirror;
using UnityEngine;

public struct PlayerSizeRelocation_S2C : NetworkMessage
{
	public ulong UnitUID;

	public double EndsAt;

	public Vector3 Position;
}
