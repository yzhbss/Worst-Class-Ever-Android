using Mirror;
using UnityEngine;

public struct BalloonLaunch_S2C : NetworkMessage
{
	public ulong balloonUID;

	public Vector3 position;

	public Vector3 direction;

	public Vector3 rootScale;

	public float speed;

	public float duration;

	public float releaseScale;

	public int animationState;

	public float animationTime;

	public double sentAt;

	public Vector3[] turnDirections;

	public float[] turnIntervals;

	public float turnSpeed;

	public float deflateSpeed;
}
