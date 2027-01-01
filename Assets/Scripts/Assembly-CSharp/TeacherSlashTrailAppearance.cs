using System;
using UnityEngine;

[Serializable]
public sealed class TeacherSlashTrailAppearance
{
	[InspectorName("拖尾透明度")]
	[Range(0f, 1f)]
	public float opacity = 0.5f;

	[InspectorName("中心拖尾长度（米，按3米刃宽计）")]
	[Min(0f)]
	public float length = 0.55f;

	[InspectorName("拖尾颜色／亮度")]
	[ColorUsage(false, true)]
	public Color color = new Color(0.96f, 0.98f, 1f);

	[Header("渐变")]
	[InspectorName("中心保留强度")]
	[Range(0.5f, 3f)]
	[Tooltip("数值越大，透明度越集中于中部。")]
	public float centerRetention = 1.25f;

	[InspectorName("两侧收短程度")]
	[Range(0.1f, 3f)]
	[Tooltip("数值越大，两侧拖尾越短。")]
	public float sideLengthFalloff = 0.65f;

	[InspectorName("向玩家一侧衰减")]
	[Range(0.5f, 4f)]
	[Tooltip("数值越大，后端透明度衰减越快。")]
	public float tailFalloff = 1.65f;

	[Header("扰动")]
	[InspectorName("扰动强度（米）")]
	[Range(0f, 0.15f)]
	public float distortionStrength = 0.025f;

	[InspectorName("波纹密度")]
	[Range(1f, 30f)]
	public float distortionScale = 12f;

	[InspectorName("波纹流动速度")]
	[Range(0f, 6f)]
	public float distortionSpeed = 1.4f;
}
