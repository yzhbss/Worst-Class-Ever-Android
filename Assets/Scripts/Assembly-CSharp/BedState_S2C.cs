using Mirror;
using UnityEngine;

public struct BedState_S2C : NetworkMessage
{
	public ulong bedUID;

	public uint version;

	public ulong occupantUID;

	public ulong releasedUID;

	public BedPhase phase;

	public bool normalExit;

	public Vector3 exitPosition;
}
