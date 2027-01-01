using UnityEngine;

[CreateAssetMenu(fileName = "ThrowTrajectorySettings", menuName = "Game/投掷物预览 Settings")]
public sealed class ThrowTrajectorySettings : ScriptableObject
{
	private const float DefaultLaunchDepth = 0.25f;

	private static readonly Vector2 DefaultLaunchViewportPosition = new Vector2(-0.08f, 0.4f);

	[Header("总开关")]
	public bool previewEnabled = true;

	public Color trailColor = new Color(0.55f, 0.92f, 1f, 0.45f);

	[Min(0f)]
	[Tooltip("0 表示每个画面帧更新预测；大于 0 时限制每秒预测次数。")]
	public float predictionUpdatesPerSecond;

	[Min(0.5f)]
	public float lineWidthPixels = 4f;

	[Min(0f)]
	public float launchDepth = 0.25f;

	[Min(0f)]
	public float hideNearDistance = 0.65f;

	[Min(0f)]
	public float nearFadeDistance = 0.9f;

	[Min(0.01f)]
	public float markerDiameter = 0.16f;

	[Header("普通投掷物出手位置")]
	[Tooltip("启用后，预览和实际投掷都从指定的屏幕位置与深度起步；关闭后从相机位置起步。")]
	public bool useScreenLaunchPosition = true;

	[Tooltip("屏幕归一化坐标，左下角(0,0)，右上角(1,1)。X 小于 0 时从屏幕左侧外进入。")]
	public Vector2 launchViewportPosition = DefaultLaunchViewportPosition;

	[Header("整条轨迹自由曲线：横轴 0 出手，1 首次碰撞")]
	[Tooltip("纵轴为透明度倍率。全部设为 1 则全程显示；0 完全透明。不再叠加最高点自动渐变。")]
	public AnimationCurve opacityAlongPath = AnimationCurve.Linear(0f, 1f, 1f, 1f);

	[Tooltip("纵轴为实线宽度倍率，1 为上方配置的宽度，0 隐藏；可大于 1。与透明度独立。")]
	public AnimationCurve widthAlongPath = AnimationCurve.Linear(0f, 1f, 1f, 1f);

	[Header("可选近镜头隐藏（关闭后仅受相机近裁剪面限制）")]
	public bool enableNearFade;

	[Header("第一次碰撞点小球")]
	public bool showMarker = true;

	public Color markerColor = new Color(0.55f, 0.92f, 1f, 0.85f);

	internal static Vector3 GetBallisticLaunchPosition(Camera camera, ThrowTrajectorySettings settings)
	{
		if (settings != null && !settings.useScreenLaunchPosition)
		{
			return camera.transform.position;
		}
		Vector2 vector = ((settings != null) ? settings.launchViewportPosition : DefaultLaunchViewportPosition);
		float z = Mathf.Max(camera.nearClipPlane + 0.01f, (settings != null) ? settings.launchDepth : 0.25f);
		return camera.ViewportToWorldPoint(new Vector3(vector.x, vector.y, z));
	}

	internal static bool TryGetHandLaunchPosition(Unit thrower, Unit held, out Vector3 position)
	{
		position = default;
		if (thrower == null || thrower.GetComponent<CameraComponent>()?.IsLocalThirdPersonView != true)
		{
			return false;
		}
		Transform partRoot = thrower.GetPartRoot(EUnitPartType.HandPosition);
		position = ((partRoot != null) ? partRoot.position : held.Position);
		return true;
	}
}
