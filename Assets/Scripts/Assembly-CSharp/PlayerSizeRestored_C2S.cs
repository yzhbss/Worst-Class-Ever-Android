using Mirror;
using UnityEngine;

public struct PlayerSizeRestored_C2S : NetworkMessage
{
	public double EndsAt;

	public bool Relocated;

	public Vector3 Position;
}
