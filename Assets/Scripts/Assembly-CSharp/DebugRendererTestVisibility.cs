using System.Collections.Generic;
using UnityEngine;

internal static class DebugRendererTestVisibility
{
	private sealed class State
	{
		public bool WasEnabled;

		public int Owners;
	}

	public const int Revision2157 = 1;

	public const int Transparent = 2;

	private static readonly Dictionary<Renderer, State> States = new Dictionary<Renderer, State>();

	public static void Hide(Renderer renderer, int owner)
	{
		if (!States.TryGetValue(renderer, out var value))
		{
			value = new State
			{
				WasEnabled = renderer.enabled
			};
			States.Add(renderer, value);
		}
		value.Owners |= owner;
		renderer.enabled = false;
	}

	public static void Release(Renderer renderer, int owner)
	{
		if (!States.TryGetValue(renderer, out var value))
		{
			return;
		}
		value.Owners &= ~owner;
		if (value.Owners == 0)
		{
			if (renderer != null)
			{
				renderer.enabled = value.WasEnabled;
			}
			States.Remove(renderer);
		}
	}
}
