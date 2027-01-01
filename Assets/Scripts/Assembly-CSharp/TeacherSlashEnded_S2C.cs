using Mirror;
using UnityEngine;

public struct TeacherSlashEnded_S2C : NetworkMessage
{
	public ulong teacherUID;

	public uint sequence;

	public Vector3 position;

	public bool collided;

	public bool hitCharacter;
}
