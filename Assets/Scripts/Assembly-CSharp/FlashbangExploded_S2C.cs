using Mirror;
using UnityEngine;

public struct FlashbangExploded_S2C : NetworkMessage
{
	public ulong achievementToken;

	public ulong itemUID;

	public Vector3 position;

	public float duration;
}
