using Mirror;
using UnityEngine;

public struct ForceChangeIndentifyMessageResponse_S2C : NetworkMessage
{
	public ulong unitUID;

	public bool isTeacher;

	public Vector3 position;
}
