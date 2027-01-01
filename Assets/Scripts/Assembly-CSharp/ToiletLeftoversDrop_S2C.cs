using Mirror;
using UnityEngine;

public struct ToiletLeftoversDrop_S2C : NetworkMessage
{
	public ulong ItemUID;

	public ulong PlayerUID;

	public uint RequestID;

	public uint DropID;

	public Vector3 Position;

	public Vector3 Rotation;
}
