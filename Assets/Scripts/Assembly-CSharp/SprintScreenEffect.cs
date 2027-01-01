using UnityEngine;

public static class SprintScreenEffect
{
	public static Camera Camera { get; private set; }

	public static SprintSettings Settings { get; private set; }

	public static float Strength { get; private set; }

	public static float Pulse { get; private set; }

	public static void Set(Camera camera, SprintSettings settings, float strength, float pulse)
	{
		Camera = camera;
		Settings = settings;
		Strength = Mathf.Clamp01(strength);
		Pulse = Mathf.Max(0f, pulse);
	}

	public static void Clear(Camera camera)
	{
		if (!(Camera != camera))
		{
			Camera = null;
			Settings = null;
			Strength = (Pulse = 0f);
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void Reset()
	{
		Camera = null;
		Settings = null;
		Strength = (Pulse = 0f);
	}
}
