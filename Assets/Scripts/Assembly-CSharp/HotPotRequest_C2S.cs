using Mirror;
using UnityEngine;

public struct HotPotRequest_C2S : NetworkMessage
{
	public ulong ItemUID;

	public ulong UserUID;

	public ulong PotUID;

	public uint Version;

	public HotPotOperation Operation;

	public Vector3 Position;
}
