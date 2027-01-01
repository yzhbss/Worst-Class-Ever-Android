using Mirror;
using UnityEngine;

public struct InkPoseMessage : NetworkMessage
{
	public ulong itemUID;

	public uint sequence;

	public Vector3 position;

	public Vector3 velocity;
}
