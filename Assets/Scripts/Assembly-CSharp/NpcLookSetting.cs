using UnityEngine;

[CreateAssetMenu(fileName = "NpcLookSetting", menuName = "Settings/NpcLookSetting")]
public sealed class NpcLookSetting : ScriptableObject
{
	[Header("观察目标")]
	public Vector2 gazeInterval = new Vector2(1.5f, 3f);

	public Vector2 teacherObserveDuration = new Vector2(0.2f, 0.7f);

	public float gazeYawError = 2f;

	public float gazePitchError = 1f;

	[Header("转向力度与速度")]
	public Vector2 lookSensitivity = new Vector2(0.8f, 1.2f);

	public Vector2 turnIntensity = new Vector2(0.85f, 1.15f);

	public Vector2 lookTurnSpeed = new Vector2(120f, 360f);

	public Vector2 lookStartRampDuration = new Vector2(0.04f, 0.12f);

	public float lookSpeedPeakProgress = 0.2f;

	public float lookEdgeSpeedFactor = 0.1f;

	public Vector2 lookAcceleration = new Vector2(1200f, 3600f);

	public Vector2 lookDeceleration = new Vector2(350f, 1000f);

	public Vector2 turnFluctuationRange = new Vector2(0.8f, 1.2f);

	public Vector2 turnFluctuationInterval = new Vector2(0.12f, 0.35f);

	public float turnFluctuationSmoothTime = 0.16f;

	public float lookNoiseSmoothTime = 0.16f;

	[Header("鼠标式输入")]
	public Vector2 mouseInputInterval = new Vector2(0.04f, 0.11f);

	public Vector2 mouseSpeedVariation = new Vector2(0.6f, 1.5f);

	public Vector2 mouseAimJitter = new Vector2(0.45f, 0.25f);

	public float mousePauseChance = 0.12f;

	public Vector2 mousePauseDuration = new Vector2(0.02f, 0.065f);

	public int mouseMaxPauses = 2;

	[Header("收尾与头身跟随")]
	public float lookSettleTolerance = 6f;

	public float lookMaxTurnTime = 2.2f;

	public float headSmoothTime = 0.08f;

	public float headTurnSpeed = 240f;

	public float headMaxYaw = 10f;

	public float headMaxPitch = 25f;

	public float bodySmoothTime = 0.1f;

	public float bodyTurnSpeed = 720f;
}
