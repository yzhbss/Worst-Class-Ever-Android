using System;
using UnityEngine;

[Serializable]
public class TeacherSwordSettings
{
	[InspectorName("启用剑术（关闭恢复粉笔）")]
	public bool enabled = true;

	[InspectorName("横砍时间")]
	public TeacherSwordTiming horizontal = new TeacherSwordTiming();

	[InspectorName("竖劈时间")]
	public TeacherSwordTiming vertical = new TeacherSwordTiming();

	[InspectorName("横砍震屏／顿帧")]
	public TeacherSwordFeedbackSettings horizontalFeedback = new TeacherSwordFeedbackSettings();

	[InspectorName("竖劈震屏／顿帧")]
	public TeacherSwordFeedbackSettings verticalFeedback = new TeacherSwordFeedbackSettings();

	[InspectorName("待机镜头偏移（右／上／前）")]
	public Vector3 idleCameraOffset = new Vector3(0.35f, -0.38f, 0.7f);

	[InspectorName("剑刃颜色")]
	public Color bladeColor = new Color(0.65f, 0.9f, 1f);

	[InspectorName("普通残影颜色")]
	public Color trailColor = new Color(0.2f, 0.85f, 1f, 0.65f);

	[Header("大面积渐变半透明拖尾")]
	[InspectorName("启用大面积渐变面片")]
	public bool gradientTrail = true;

	[InspectorName("渐变根部颜色")]
	public Color gradientRootColor = new Color(0.65f, 0.015f, 0.04f, 1f);

	[InspectorName("渐变主体颜色")]
	public Color gradientBodyColor = new Color(1f, 0.025f, 0.08f, 1f);

	[InspectorName("渐变外沿颜色")]
	public Color gradientEdgeColor = new Color(1f, 0.98f, 0.9f, 1f);

	[InspectorName("生命周期透明度曲线")]
	[Tooltip("横轴0=刚生成、1=即将消失；纵轴为透明度倍率0–1。")]
	public AnimationCurve gradientLifetimeFade = new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.5f, 0.8f), new Keyframe(0.85f, 0.45f), new Keyframe(1f, 0f));

	[Header("动漫斩击拖尾（关闭渐变模式后使用）")]
	[InspectorName("启用硬边动漫拖尾")]
	public bool animeTrail = true;

	[InspectorName("动漫主色")]
	public Color animeTrailColor = new Color(1f, 0.025f, 0.08f, 1f);

	[InspectorName("动漫描边色")]
	public Color animeOutlineColor = new Color(0.025f, 0.015f, 0.04f, 1f);

	[InspectorName("动漫刃光色")]
	public Color animeCoreColor = new Color(1f, 0.98f, 0.9f, 1f);

	[InspectorName("Gizmos 显示判定区域")]
	public bool debug = true;

	[InspectorName("横砍范围颜色")]
	public Color debugHorizontalColor = new Color(0.1f, 1f, 0.85f, 1f);

	[InspectorName("竖劈范围颜色")]
	public Color debugVerticalColor = new Color(1f, 0.7f, 0.1f, 1f);
}
