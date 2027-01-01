using UnityEngine;
using UnityEngine.Rendering;

public sealed class CleaningSunsetSettings : ScriptableObject
{
	[Header("太阳")]
	[InspectorName("朝向（欧拉角）")]
	public Vector3 sunRotation;

	[InspectorName("颜色")]
	public Color sunColor;

	[Min(0f)]
	[InspectorName("强度")]
	public float sunIntensity;

	[Header("环境光")]
	[InspectorName("天空光")]
	public Color ambientSky;

	[InspectorName("水平光")]
	public Color ambientEquator;

	[InspectorName("地面光")]
	public Color ambientGround;

	[Header("雾")]
	[InspectorName("启用雾")]
	public bool fogEnabled;

	[InspectorName("颜色")]
	public Color fogColor;

	[Min(0f)]
	[InspectorName("浓度（指数平方雾）")]
	public float fogDensity;

	[Header("后期调色")]
	[Range(0f, 1f)]
	[InspectorName("整体权重")]
	public float gradingWeight;

	[HideInInspector]
	public Material skybox;

	[HideInInspector]
	public VolumeProfile gradingProfile;
}
