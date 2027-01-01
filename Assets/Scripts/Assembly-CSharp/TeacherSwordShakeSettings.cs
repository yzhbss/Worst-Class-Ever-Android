using System;
using UnityEngine;

[Serializable]
public class TeacherSwordShakeSettings
{
	[InspectorName("启用震屏")]
	public bool enabled = true;

	[InspectorName("震动衰减曲线（时间→强度）")]
	public AnimationCurve envelope = new AnimationCurve(new Keyframe(0f, 1f, -2f, -2f), new Keyframe(1f, 0f, 0f, 0f));
}
