using Mirror;
using UnityEngine;

public struct SportsEquipmentState_S2C : NetworkMessage
{
	public ulong equipmentUID;

	public ulong occupantUID;

	public ulong releasedUID;

	public uint version;

	public bool normalExit;

	public Vector3 exitPosition;
}
