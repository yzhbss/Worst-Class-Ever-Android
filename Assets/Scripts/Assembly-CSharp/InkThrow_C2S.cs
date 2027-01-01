using Mirror;
using UnityEngine;

public struct InkThrow_C2S : NetworkMessage
{
	public ulong itemUID;

	public ulong userUID;

	public ulong targetUID;

	public Vector3 start;
}
