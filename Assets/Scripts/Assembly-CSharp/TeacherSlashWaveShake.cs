using System;
using UnityEngine;

[Serializable]
public sealed class TeacherSlashWaveShake
{
	[InspectorName("位移幅度（米）")]
	[Min(0f)]
	public float positionAmplitude = 0.075f;

	[InspectorName("水平转动幅度（度）")]
	[Min(0f)]
	public float yawAmplitude = 0.55f;

	[InspectorName("震动频率")]
	[Min(0f)]
	[Tooltip("平滑噪声的采样速率，越大抖动越密。")]
	public float frequency = 32f;

	[InspectorName("满强度距离（米）")]
	[Min(0f)]
	public float innerRadius = 2.5f;

	[InspectorName("影响半径倍率")]
	[Min(0.01f)]
	[Tooltip("乘以全局配置中的剑气震屏半径，当前基准为18米。")]
	public float radiusMultiplier = 1f;

	[InspectorName("波锋前方距离（米）")]
	[Min(0.1f)]
	public float aheadDistance = 5.5f;

	[InspectorName("波锋后方距离（米）")]
	[Min(0.1f)]
	public float wakeDistance = 9f;
}
