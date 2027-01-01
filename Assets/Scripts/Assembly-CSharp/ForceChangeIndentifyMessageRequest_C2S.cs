using Mirror;
using UnityEngine;

public struct ForceChangeIndentifyMessageRequest_C2S : NetworkMessage
{
	public ulong unitUID;

	public bool isTeacher;

	public Vector3 position;
}
