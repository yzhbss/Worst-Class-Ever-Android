using UnityEngine;

[CreateAssetMenu(fileName = "WeaponEffectSetting", menuName = "Settings/WeaponEffectSetting")]
public sealed class WeaponEffectSetting : ScriptableObject
{
	[Header("刀光资源")]
	[InspectorName("刀光预制体")]
	public GameObject slashProjectilePrefab;

	[InspectorName("黑板擦预制体")]
	public GameObject eraserProjectilePrefab;

	[InspectorName("黑板擦球形爆炸特效")]
	public GameObject eraserExplosionPrefab;

	[Header("左键横斩判定")]
	[InspectorName("命中盒尺寸（米）")]
	[Tooltip("X 是右向宽度，Y 是上向高度，Z 是前向厚度。")]
	public Vector3 horizontalSlashBoxSize = new Vector3(1.1f, 0.1f, 0.3f);

	[InspectorName("生成点前移（米）")]
	[Min(0f)]
	public float horizontalSlashLaunchForwardOffset = 0.35f;

	[InspectorName("生成点下移（米）")]
	[Min(0f)]
	public float horizontalSlashLaunchDrop = 0.05f;

	[InspectorName("最大上下瞄准角（度）")]
	[Range(0f, 89f)]
	public float horizontalSlashMaxPitch = 75f;

	[InspectorName("飞行速度（米/秒）")]
	[Min(0.1f)]
	public float horizontalSlashSpeed = 3.5f;

	[InspectorName("最大飞行距离（米）")]
	[Min(0.1f)]
	public float horizontalSlashRange = 1.65f;

	[InspectorName("场景阻挡半径（米）")]
	[Min(0.001f)]
	public float horizontalSlashEnvironmentRadius = 0.1f;

	[Header("刀光外观（左右键共用）")]
	[InspectorName("弧度（中部领先两端／米，按3米刃宽计）")]
	[Range(0f, 0.6f)]
	public float slashArcDepth = 0.12f;

	[InspectorName("前沿白刃")]
	public TeacherSlashBladeAppearance slashBlade = new TeacherSlashBladeAppearance();

	[InspectorName("面片拖尾")]
	public TeacherSlashTrailAppearance slashTrail = new TeacherSlashTrailAppearance();

	[Header("竖劈生成点")]
	[InspectorName("生成点前移（米）")]
	[Min(0f)]
	public float verticalSlashLaunchForwardOffset = 0.35f;

	[Header("竖劈外观")]
	[InspectorName("视觉高度倍率")]
	[Min(0.01f)]
	[Tooltip("以竖劈命中盒高度为基准，同时缩放白刃和拖尾的上下跨度。")]
	public float verticalVisualHeightMultiplier = 1.3f;

	[InspectorName("白刃宽度倍率")]
	[Min(0f)]
	public float verticalBladeWidthMultiplier = 2.5f;

	[InspectorName("视觉深度倍率")]
	[Min(0.01f)]
	[Tooltip("沿飞行方向缩放白刃弧度和拖尾。")]
	public float verticalVisualDepthMultiplier = 1f;

	[InspectorName("拖尾长度倍率")]
	[Min(0f)]
	public float verticalTrailLengthMultiplier = 2.6f;

	[InspectorName("竖劈白刃末端保留")]
	[Range(0f, 1f)]
	[Tooltip("值越大，白刃越接近末端才开始渐隐。两端始终平滑淡出。")]
	public float verticalBladeTipRetention = 0.5f;

	[InspectorName("贴近场景淡出距离（米）")]
	[Min(0f)]
	public float verticalIntersectionFadeDistance = 1.25f;

	[InspectorName("竖劈飞行震屏")]
	public TeacherSlashWaveShake verticalWaveShake = new TeacherSlashWaveShake();

	[Header("刀光显隐（左右键共用）")]
	[InspectorName("快速出现（秒）")]
	[Min(0f)]
	public float appearDuration = 0.035f;

	[InspectorName("终点淡出（秒）")]
	[Min(0.01f)]
	public float fadeDuration = 0.08f;
}
