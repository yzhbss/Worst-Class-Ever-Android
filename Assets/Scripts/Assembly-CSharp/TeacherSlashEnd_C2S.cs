using Mirror;
using UnityEngine;

public struct TeacherSlashEnd_C2S : NetworkMessage
{
	public uint sequence;

	public Vector3 position;

	public bool collided;

	public bool hitCharacter;

	public ulong[] eraserTargetUIDs;
}
