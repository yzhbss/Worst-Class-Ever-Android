using Mirror;
using UnityEngine;

public struct ToiletLeftoversDrop_C2S : NetworkMessage
{
	public ulong ItemUID;

	public ulong SeatUID;

	public uint RequestID;

	public Vector3 Position;

	public Vector3 Rotation;

	public Vector3 Direction;
}
