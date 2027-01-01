using System;

public sealed class SprintEnergyAccumulator
{
	private double seconds;

	private double cost;

	public void Accumulate(float deltaTime, float costPerSecond)
	{
		if (!(deltaTime <= 0f) && !(costPerSecond <= 0f))
		{
			seconds += deltaTime;
			cost += (double)deltaTime * (double)costPerSecond;
		}
	}

	public bool TryTakeTick(double interval, out float amount)
	{
		amount = 0f;
		if (interval <= 0.0 || seconds + 1E-08 < interval || seconds <= 0.0)
		{
			return false;
		}
		double num = Math.Min(seconds, interval);
		double num2 = cost * (num / seconds);
		seconds -= num;
		cost = Math.Max(0.0, cost - num2);
		amount = (float)num2;
		if (seconds < 1E-08)
		{
			Reset();
		}
		return true;
	}

	public float TakeRemainder()
	{
		float result = (float)cost;
		Reset();
		return result;
	}

	public void Reset()
	{
		seconds = (cost = 0.0);
	}
}
