using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusDetectorConfig : MonoBehaviour
{
	internal const float DefaultAngle = 38f;

	internal const float DefaultDepth = 2.2f;

	internal const float DefaultFrequency = 4.7f;

	[Min(0.05f)]
	[InspectorName("光幕亮灭间隔（秒）")]
	public float alarmFlashInterval = 0.10638298f;

	[Min(0.1f)]
	[InspectorName("手持检测仪距离（米）")]
	public float detectorRange = 2.2f;

	[Range(5f, 100f)]
	[InspectorName("手持检测仪光锥全角（度）")]
	public float detectorAngle = 38f;

	[InspectorName("手持检测仪红色光束")]
	public Light detectorBeamPrefab;

	[Min(0f)]
	[InspectorName("开启消耗体力")]
	public float activationCost = 2f;

	[Range(1f, 60f)]
	[InspectorName("每秒扣除次数")]
	public int drainTicksPerSecond = 5;

	[Min(0f)]
	[InspectorName("持续消耗占操场跑步耗体的比例")]
	public float playgroundSprintCostRatio = 0.5f;

	internal static float? DebugAngle;

	internal static float? DebugDepth;

	internal static float? DebugFrequency;

	internal static float? DebugYaw;

	internal static float? DebugElevation;

	internal static bool DebugAnyStudent;

	internal static Color OutlineColor;

	internal static float OutlinePixels;

	internal static float Opacity;

	internal static float FadeFraction;

	internal static float RedIntensity;

	internal static float AlarmBoost;

	internal static float EdgeOpacity;

	internal static float ContactOpacity;

	internal static float? DebugLightIntensity;

	internal static float? DebugInnerAngle;

	internal static float? DebugGlare;

	internal static float? DebugBulbRadius;

	internal Vector2 AimOffset { get; set; }

	internal float DetectorDepth => Mathf.Max(0.1f, DebugDepth ?? detectorRange);

	internal float DetectorAngle => Mathf.Clamp(DebugAngle ?? detectorAngle, 5f, 100f);

	internal float DetectorSlope => Mathf.Tan(DetectorAngle * 0.5f * (MathF.PI / 180f));

	internal float AlarmFrequency => DebugFrequency ?? (0.5f / Mathf.Max(0.05f, alarmFlashInterval));

	static CampusDetectorConfig()
	{
		ResetDebug();
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	internal static void ResetDebug()
	{
		DebugAngle = (DebugDepth = (DebugFrequency = (DebugYaw = (DebugElevation = null))));
		DebugAnyStudent = false;
		OutlineColor = new Color(3f, 0.03f, 0.02f);
		OutlinePixels = 6f;
		Opacity = 0.265f;
		FadeFraction = 0.045f;
		RedIntensity = 1f;
		EdgeOpacity = 0.16f;
		ContactOpacity = 0.08f;
		AlarmBoost = 1.6f;
		DebugLightIntensity = (DebugInnerAngle = (DebugGlare = (DebugBulbRadius = null)));
	}

	internal Vector3 FieldDirection(Quaternion viewRotation, bool local)
	{
		float y = ((!local) ? AimOffset.x : (DebugYaw ?? AimOffset.x));
		float num = ((!local) ? AimOffset.y : (DebugElevation ?? AimOffset.y));
		return viewRotation * (Quaternion.Euler(0f - num, y, 0f) * Vector3.forward);
	}
}
