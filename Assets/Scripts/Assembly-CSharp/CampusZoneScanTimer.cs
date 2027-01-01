using UnityEngine;

internal struct CampusZoneScanTimer
{
	private float progress;

	internal bool Advance(float dt)
	{
		progress += dt * 30f;
		if (progress < 0.999999f)
		{
			return false;
		}
		progress = Mathf.Clamp01(progress - 1f);
		return true;
	}
}
