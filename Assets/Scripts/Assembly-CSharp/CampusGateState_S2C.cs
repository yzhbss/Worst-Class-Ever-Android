using System;
using Mirror;
using UnityEngine;

public struct CampusGateState_S2C : NetworkMessage
{
	public ulong layoutUID;

	public uint revision;

	public bool open;

	public bool paused;

	public double startedAt;

	public float startProgress;

	internal float ProgressAt(double now, float duration)
	{
		if (paused)
		{
			return startProgress;
		}
		float num = (float)Math.Max(0.0, now - startedAt);
		return Mathf.MoveTowards(startProgress, open ? 1f : 0f, num / duration);
	}
}
