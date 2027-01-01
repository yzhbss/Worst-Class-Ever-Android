using UnityEngine;

[CreateAssetMenu(menuName = "画面/宿舍老师伽马配置", fileName = "DormitoryTeacherGammaSettings")]
public sealed class DormitoryTeacherGammaSettings : ScriptableObject
{
	[InspectorName("启用宿舍老师伽马滤镜")]
	public bool effectEnabled = true;

	[InspectorName("伽马（1为原画，越大越暗）")]
	[Range(1f, 5f)]
	[Tooltip("压暗中暗部，保留灯照亮的高光。运行时修改立即生效。")]
	public float gamma = 2.2f;

	[InspectorName("滤镜强度")]
	[Range(0f, 1f)]
	[Tooltip("0为原画，1为完整效果。运行时修改立即生效。")]
	public float intensity = 1f;
}
