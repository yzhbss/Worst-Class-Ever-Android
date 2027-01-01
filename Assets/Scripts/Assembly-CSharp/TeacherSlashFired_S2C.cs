using Mirror;
using UnityEngine;

public struct TeacherSlashFired_S2C : NetworkMessage
{
	public ulong teacherUID;

	public uint sequence;

	public bool vertical;

	public bool eraser;

	public Vector3 origin;

	public Vector3 direction;

	public Vector3 boxSize;

	public float speed;

	public float range;
}
