using UnityEngine;

internal static class StudentNPCBehaviorRandom
{
	public static float Range(float minimum, float maximum)
	{
		float num = Mathf.Min(minimum, maximum);
		float num2 = Mathf.Max(minimum, maximum);
		if (!Mathf.Approximately(num, num2))
		{
			return Random.Range(num, num2);
		}
		return num;
	}

	public static int Range(int minimum, int maximum)
	{
		int num = Mathf.Min(minimum, maximum);
		int num2 = Mathf.Max(minimum, maximum);
		if (num != num2)
		{
			return Random.Range(num, num2 + 1);
		}
		return num;
	}
}
