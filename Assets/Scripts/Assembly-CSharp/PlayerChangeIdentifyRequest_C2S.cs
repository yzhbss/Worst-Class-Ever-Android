using Mirror;
using UnityEngine;

public struct PlayerChangeIdentifyRequest_C2S : NetworkMessage
{
	public ulong UID;

	public bool isTeacher;

	public int teacherID;

	public Vector3 overridePos;
}
