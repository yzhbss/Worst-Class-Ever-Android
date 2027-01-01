using System;
using UnityEngine;

[Serializable]
public sealed class TeacherSlashBladeAppearance
{
	[InspectorName("白刃中心宽度（米）")]
	[Min(0f)]
	[Tooltip("粗细曲线纵轴为1时的白色实心部分宽度。")]
	public float width = 0.04f;

	[InspectorName("白刃透明度")]
	[Range(0f, 1f)]
	public float opacity = 0.9f;

	[InspectorName("白刃颜色／亮度")]
	[ColorUsage(false, true)]
	public Color color = new Color(0.96f, 0.98f, 1f);

	[InspectorName("柔边范围")]
	[Range(0.01f, 0.4f)]
	public float softness = 0.2f;

	[InspectorName("两端收细曲线")]
	[Tooltip("横轴从刀光一端到另一端；纵轴为宽度倍率，中心建议为1。")]
	public AnimationCurve widthAlongArc = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(0.15f, 0.45f), new Keyframe(0.5f, 1f), new Keyframe(0.85f, 0.45f), new Keyframe(1f, 0.05f));
}
