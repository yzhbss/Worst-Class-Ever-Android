using System;
using UnityEngine;

[Serializable]
public sealed class BalloonSettings
{
	[InspectorName("碰撞检测层")]
	[Tooltip("气球只检测勾选的层。撞到学生或老师会遮挡其屏幕，撞到其他物体只会破裂。")]
	public LayerMask collisionLayers = 10304;

	public int burstEffectID = 100003;

	public int teacherStunEffectID = 100002;

	public bool testAllowFreeUse => ConfigManager.GameSetting.PlayerBalloonTestAllowFreeUse;

	public int MaxChargeStage => ConfigManager.PlayerEffectSetting.bubbleMaxBlowCount - 1;

	public float GetFlightDuration(int rounds)
	{
		float num = ConfigManager.PlayerEffectSetting.balloonBaseFlightDuration + (float)Mathf.Max(0, rounds) * ConfigManager.PlayerEffectSetting.balloonFlightDurationPerRound;
		if (!(ConfigManager.PlayerEffectSetting.balloonMaxFlightDuration > 0f))
		{
			return num;
		}
		return Mathf.Min(ConfigManager.PlayerEffectSetting.balloonMaxFlightDuration, num);
	}

	public float GetHitEffectDuration(int chargeStage)
	{
		Vector2 balloonHitEffectDurationRange = ConfigManager.PlayerEffectSetting.balloonHitEffectDurationRange;
		float a = Mathf.Max(0f, balloonHitEffectDurationRange.x);
		float b = Mathf.Max(a, balloonHitEffectDurationRange.y);
		return Mathf.Lerp(a, b, Mathf.InverseLerp(1f, MaxChargeStage, chargeStage));
	}
}
