using System;
using UnityEngine;

internal sealed class RadioExerciseAnimator
{
	private const string LayerName = "RadioExercise";

	private static readonly int SpeedParameter = Animator.StringToHash("RadioExerciseSpeed");

	private static readonly string[] TrickStates = new string[3] { "Role00|20Pose4", "Role00|20Pose5", "Role00|20Pose1" };

	private Animator _animator;

	private int _layer = -1;

	private bool _visible;

	private bool _paused;

	private string _state;

	private int _trigger;

	private double _trickStart;

	internal static int TrickCount => TrickStates.Length;

	public Vector3 CameraRotation { get; private set; }

	public void Bind(Animator animator)
	{
		Hide();
		_animator = animator;
		_layer = -1;
	}

	public void Hide()
	{
		if (_visible && AnimationComponent.TrySetLayerWeight(_animator, _layer, 0f))
		{
			_animator.ResetTrigger(_trigger);
			_animator.SetFloat(SpeedParameter, 1f);
		}
		_visible = false;
		_state = null;
		_trickStart = 0.0;
		CameraRotation = Vector3.zero;
	}

	public void Sample(Unit owner, RadioExerciseSetting setting, int seed, double position, float poseOffsetSeconds, int trickPose, double trickStart)
	{
		if (_animator == null || !_animator.isInitialized || !_animator.isActiveAndEnabled)
		{
			return;
		}
		if (_layer < 0)
		{
			_layer = _animator.GetLayerIndex("RadioExercise");
			if (_layer < 0)
			{
				return;
			}
		}
		bool flag = trickPose > 0 && trickPose <= TrickCount;
		double num = position + (double)poseOffsetSeconds / setting.BeatSeconds;
		if (num < 0.0 && !flag)
		{
			Hide();
			return;
		}
		int num2 = (int)(num % (double)setting.TotalBeats) / 32;
		string text = (flag ? TrickStates[trickPose - 1] : setting.normalStates[num2]);
		double num3 = (flag ? trickStart : 0.0);
		bool phaseClockPaused = MonoSingletonT<ClassroomManager>.Instance.PhaseClockPaused;
		if (!_visible || _paused != phaseClockPaused)
		{
			_animator.SetFloat(SpeedParameter, phaseClockPaused ? 0f : 1f);
			_paused = phaseClockPaused;
		}
		if (!_visible || text != _state || num3 != _trickStart)
		{
			int num4 = Animator.StringToHash("RadioExercise." + text);
			if (!_animator.HasState(_layer, num4))
			{
				return;
			}
			int trigger = Animator.StringToHash("RadioExercise_" + text);
			float num5 = (flag ? 0f : ((float)(num % 32.0 * setting.BeatSeconds)));
			if (!_visible)
			{
				_animator.PlayInFixedTime(num4, _layer, num5);
				_animator.SetLayerWeight(_layer, 1f);
				_visible = true;
			}
			else
			{
				_animator.ResetTrigger(_trigger);
				if (!flag && _trickStart != 0.0)
				{
					_animator.CrossFadeInFixedTime(num4, 0.2f, _layer, num5);
				}
				else
				{
					_animator.SetTrigger(trigger);
				}
			}
			_trigger = trigger;
			_state = text;
			_trickStart = num3;
		}
		if (owner.isLocalPlayer)
		{
			int num6 = (int)position / 4;
			float num7 = SampleCameraPhase(seed, owner.UID, num6 + 1, (float)((position - (double)(num6 * 4)) / 4.0), setting);
			CameraRotation = new Vector3(setting.cameraMotionDegrees * Mathf.Sin(num7 * MathF.PI * 2f), 0f, 0f);
		}
	}

	internal static float GetStartOffsetSeconds(int seed, ulong uid, float range)
	{
		uint num = GetPhaseHash(seed, uid, 0) * 2221713035u;
		num ^= num >> 16;
		return Mathf.Lerp(0f - range, range, (float)num / 4.2949673E+09f);
	}

	private static uint GetPhaseHash(int seed, ulong uid, int group)
	{
		int num = seed ^ (int)uid ^ ((int)(uid >> 32) * -2048144789) ^ (group * -1640531527);
		uint num2 = ((uint)num ^ ((uint)num >> 16)) * 2146121005;
		return num2 ^ (num2 >> 15);
	}

	private static float SampleCameraPhase(int seed, ulong uid, int group, float phase, RadioExerciseSetting setting)
	{
		uint phaseHash = GetPhaseHash(seed, uid, group);
		int num = Mathf.Clamp(setting.phaseJitterMs, 0, (int)(setting.BeatSeconds * 1800.0));
		int num2 = (int)(phaseHash % (uint)(2 * num + 1)) - num;
		float num3 = 0.5f + (float)((double)num2 / (4000.0 * setting.BeatSeconds));
		float t = ((phase < num3) ? (phase / num3) : ((1f - phase) / (1f - num3)));
		return phase - (num3 - 0.5f) * Mathf.SmoothStep(0f, 1f, t);
	}
}
