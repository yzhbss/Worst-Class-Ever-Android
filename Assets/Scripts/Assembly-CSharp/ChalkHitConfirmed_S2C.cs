using Mirror;
using UnityEngine;

public struct ChalkHitConfirmed_S2C : NetworkMessage
{
	public ulong ChalkUID;

	public ulong UnitUID;

	public Vector3 Position;

	public ulong PlayerUID;

	public ulong SteamID;
}
