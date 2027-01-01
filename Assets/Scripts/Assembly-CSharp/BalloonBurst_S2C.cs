using Mirror;
using UnityEngine;

public struct BalloonBurst_S2C : NetworkMessage
{
	public ulong balloonUID;

	public ulong hitUnitUID;

	public Vector3 position;

	public int chargeStage;
}
