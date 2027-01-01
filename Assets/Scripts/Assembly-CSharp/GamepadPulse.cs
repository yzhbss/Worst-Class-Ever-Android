using System;
using UnityEngine;

[Serializable]
public struct GamepadPulse
{
	[InspectorName("强度")]
	[Range(0f, 1f)]
	public float strength;

	[InspectorName("时长（秒）")]
	[Min(0f)]
	public float duration;

	public GamepadPulse(float strength, float duration)
	{
		this.strength = strength;
		this.duration = duration;
	}

	public void Play(float scale = 1f)
	{
		MonoSingletonT<InputManager>.Instance.PlayGamepadPulse(strength * scale, duration);
	}
}
