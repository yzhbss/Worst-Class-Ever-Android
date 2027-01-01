using Mirror;
using UnityEngine;

public struct TeacherSlashFire_C2S : NetworkMessage
{
	public uint sequence;

	public bool vertical;

	public bool eraser;

	public Vector3 origin;

	public Vector3 direction;
}
