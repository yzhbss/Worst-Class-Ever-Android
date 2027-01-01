using System;
using UnityEngine;

[Serializable]
public sealed class DroneSettings
{
	[InspectorName("起步加速时间（秒）")]
	[Min(0.02f)]
	[Tooltip("接近全速的响应时间，平移和升降共用。")]
	public float accelerationTime = 0.3f;

	[InspectorName("松键刹停时间（秒）")]
	[Min(0.02f)]
	[Tooltip("从全速松键到悬停的时间，越长滑行距离越远。")]
	public float brakingTime = 0.25f;

	[InspectorName("转向缓冲（秒）")]
	[Range(0.03f, 0.5f)]
	public float turnResponse = 0.13f;

	[InspectorName("机身最大倾角（度）")]
	[Range(0f, 30f)]
	[Tooltip("控制加减速、反向制动和侧移时的机身倾斜。")]
	public float maxTilt = 18f;

	[InspectorName("跟拍后距（米）")]
	[Min(0.3f)]
	public float cameraDistance = 0.54f;

	[InspectorName("跟拍高度（米）")]
	[Min(0f)]
	public float cameraHeight = 0.216f;

	[InspectorName("镜头位置跟随时间（秒）")]
	[Range(0.03f, 0.4f)]
	public float cameraFollowTime = 0.16f;

	[InspectorName("镜头转向跟随时间（秒）")]
	[Range(0.03f, 0.4f)]
	public float cameraTurnResponse = 0.18f;

	[InspectorName("镜头最大拖后距离（米）")]
	[Range(0f, 0.5f)]
	public float cameraMaxLag = 0.22f;

	[InspectorName("镜头前视时间（秒）")]
	[Range(0f, 0.2f)]
	public float cameraLookAheadTime = 0.1f;

	[InspectorName("镜头侧倾跟随强度")]
	[Range(0f, 0.12f)]
	[Tooltip("绕镜头前轴的翻滚；0 为保持地平线水平。")]
	public float cameraRollInfluence = 0.05f;

	[InspectorName("镜头注视点高于机体（米）")]
	[Min(0f)]
	[Tooltip("准星保持居中，通过抬高注视点让无人机位于画面下方。")]
	public float cameraAimHeight = 0.15f;

	[InspectorName("落地后残骸保留（秒）")]
	[Min(0f)]
	public float wreckLifetime = 2f;
}
