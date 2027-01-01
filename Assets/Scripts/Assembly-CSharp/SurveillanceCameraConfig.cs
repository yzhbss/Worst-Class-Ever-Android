using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SurveillanceCameraConfig : MonoBehaviour
{
	[Header("节点：根节点管理监控，Yaw Pivot 子节点独立同步旋转")]
	[Tooltip("指定子节点的 AutoSyncObject 所在物体；markUnitID 可为 0，由该子 Unit 同步旋转。")]
	public Transform yawPivot;

	[Tooltip("多个学生同时进入光束时，优先选择最靠近镜头正前方（蓝色 Z 轴）的目标。")]
	public Transform lens;

	[Header("摄像头材质")]
	[Tooltip("需要统一切换材质的 Renderer，所有材质槽都会替换；不要包含照射光。")]
	public List<Renderer> rendererList = new List<Renderer>();

	[Tooltip("开始工作后使用，报警期间也保持此材质。")]
	public Material originalMaterial;

	[Tooltip("老师拥有启用次数时，尚未启用的摄像头以此材质显示；学生不可见。")]
	public Material ghostMaterial;

	[Header("照射光")]
	[Tooltip("指定独立的照射光节点。所有关卡均使用该节点的凸形 MeshCollider 和 SurveillanceLightTrigger 检测学生。")]
	public GameObject workLight;

	[Tooltip("运行时光柱使用的渐隐材质。渐隐比例和不透明度由 LevelSceneSetting 控制。")]
	public Material workLightVisualMaterial;

	public float minYaw => ConfigManager.GameSetting.SurveillanceModelMinYaw;

	public float maxYaw => Mathf.Max(minYaw, ConfigManager.GameSetting.SurveillanceModelMaxYaw);

	public float initialYaw => Mathf.Clamp(ConfigManager.GameSetting.SurveillanceModelInitialYaw, minYaw, maxYaw);
}
