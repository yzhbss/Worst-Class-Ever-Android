using System;
using UnityEngine;

[Serializable]
public class TeacherSwordFeedbackSettings
{
	[InspectorName("挥剑震屏")]
	public TeacherSwordShakeSettings swingShake = new TeacherSwordShakeSettings();

	[InspectorName("命中震屏")]
	public TeacherSwordShakeSettings hitShake = new TeacherSwordShakeSettings();

	[InspectorName("启用命中顿帧")]
	public bool hitPauseEnabled = true;
}
