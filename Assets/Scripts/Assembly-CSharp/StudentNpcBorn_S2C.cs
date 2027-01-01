using Mirror;
using UnityEngine;

public struct StudentNpcBorn_S2C : NetworkMessage
{
	public ulong UnitUID;

	public Vector3 Position;

	public Vector3 Rotation;

	public int BodyMeshIndex;
}
