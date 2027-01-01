using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusCrosswalkConfig : AutoSyncObject
{
	[Tooltip("在预制体中移动或缩放 CrosswalkArea，可同步调整条纹、候行点和停车位置。局部 X 沿车道，Z 为过街方向。")]
	[InspectorName("斑马线范围")]
	public BoxCollider crosswalk;

	[Min(0.3f)]
	[InspectorName("候行点距路缘（米）")]
	public float curbSetback = 0.8f;

	[Min(0f)]
	[InspectorName("等灯横向散布宽度（米）")]
	public float waitingWidth = 6f;

	[Min(0f)]
	[InspectorName("等灯纵向散布深度（米）")]
	public float waitingDepth = 1.45f;

	[Min(0f)]
	[InspectorName("离开商店的随机延迟上限（秒）")]
	public float startSpreadSeconds = 4f;

	[Min(0.45f)]
	[InspectorName("行人舒适间距（米）")]
	public float studentSpacing = 1.05f;

	[Header("过街天桥")]
	[InspectorName("桥面中点")]
	public Transform bridgeMidpoint;

	[InspectorName("校侧下桥后的落点")]
	public Transform bridgeExit;

	[Range(0f, 1f)]
	[InspectorName("学生每趟走天桥的概率")]
	[Tooltip("从商店侧出发时选择一次。未配置桥面和落点时走原有斑马线。")]
	public float bridgeProbability;

	[Header("行人信号灯")]
	[Tooltip("行人红灯、车辆绿灯。")]
	[Min(0.1f)]
	[InspectorName("红灯时长（秒）")]
	public float redSeconds = 20f;

	[Tooltip("行人绿灯、车辆红灯。")]
	[Min(0.1f)]
	[InspectorName("绿灯放行时长（秒）")]
	public float greenSeconds = 8f;

	public CampusSignalConfig[] signals;

	[InspectorName("倒计时灯具")]
	public CampusSignalCountdown[] countdownSignals;

	[InspectorName("支路逐辆出车")]
	public bool staggerBranchTraffic;

	public CampusCarConfig[] cars;
}
