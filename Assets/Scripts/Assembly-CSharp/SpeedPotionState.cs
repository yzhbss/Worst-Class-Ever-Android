using UnityEngine;

public struct SpeedPotionState
{
	public float SpeedIncrease;

	public double EndsAt;

	internal static double Now
	{
		get
		{
			if (!NetRuntime.HasSession)
			{
				return Time.timeAsDouble;
			}
			return NetRuntime.SessionTime;
		}
	}

	public float ActiveBonus
	{
		get
		{
			if (!(SpeedIncrease > 0f) || !(Now < EndsAt))
			{
				return 0f;
			}
			return SpeedIncrease;
		}
	}
}
