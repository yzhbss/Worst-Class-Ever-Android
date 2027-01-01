using System;
using UnityEngine;

[Serializable]
public class SprintSettings
{
	[InspectorName("启用Shift奔跑")]
	[Tooltip("画面效果使用固定配置强度，不按跑步/走路速度比例缩放。实际速度只用于判断是否正在移动。")]
	public bool enabled = true;

	[Header("奔跑额外体力（老师，叠加原有衰减）")]
	[InspectorName("启用奔跑额外体力消耗")]
	public bool energyDrainEnabled = true;

	[InspectorName("仅上课阶段扣奔跑体力")]
	[Tooltip("默认与原有自动衰减阶段保持一致；关闭则其他阶段奔跑也额外扣除。")]
	public bool energyDrainOnlyDuringClass = true;

	[Header("起跑兴奋脉冲（不改变FOV）")]
	[InspectorName("启用起跑兴奋脉冲")]
	public bool entryPulse = true;

	[InspectorName("起跑脉冲颜色")]
	public Color entryPulseColor = new Color(0.65f, 1f, 0.35f, 1f);

	[InspectorName("起跑脉冲曲线（时间→强度）")]
	public AnimationCurve entryPulseCurve = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.12f, 1f), new Keyframe(0.5f, 0.35f), new Keyframe(1f, 0f));

	[Header("奔跑边缘动态模糊")]
	[InspectorName("启用边缘动态模糊")]
	public bool edgeBlur = true;

	[Header("边缘速度线")]
	[HideInInspector]
	public bool speedLines;

	[InspectorName("速度线颜色")]
	public Color lineColor = new Color(0.55f, 0.9f, 1f, 0.9f);

	[InspectorName("速度线对比底边颜色")]
	public Color lineOutlineColor = new Color(0.015f, 0.13f, 0.2f, 0.32f);

	[Header("奔跑镜头律动（固定强度，与移速倍率无关）")]
	[InspectorName("启用奔跑镜头律动")]
	public bool cameraMotion = true;
}
