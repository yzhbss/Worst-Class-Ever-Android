using System;
using UnityEngine;

[Serializable]
public class TeacherSwordTiming
{
	[InspectorName("蓄力曲线（时间→姿态进度）")]
	public AnimationCurve windupCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

	[InspectorName("挥砍爆发曲线（时间→挥舞进度）")]
	[Tooltip("前段压住，中段陡升，尾段缓停。剑和残影共用；伤害关键帧仍按时间触发。")]
	public AnimationCurve swingCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.25f, 0.03f, 0.25f, 0.25f), new Keyframe(0.42f, 0.18f, 2f, 2f), new Keyframe(0.58f, 0.85f, 2f, 2f), new Keyframe(0.78f, 0.98f, 0.2f, 0.2f), new Keyframe(1f, 1f, 0f, 0f));

	[InspectorName("收剑曲线（时间→归位进度）")]
	public AnimationCurve recoveryCurve = new AnimationCurve(new Keyframe(0f, 0f, 0f, 0f), new Keyframe(0.25f, 0.04f, 0.3f, 0.3f), new Keyframe(1f, 1f, 0f, 0f));
}
