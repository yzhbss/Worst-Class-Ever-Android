using UnityEngine;

[CreateAssetMenu(fileName = "BusStudentSlopeSetting", menuName = "Settings/BusStudentSlopeSetting")]
public sealed class BusStudentSlopeSetting : ScriptableObject
{
	[Header("上坡速度")]
	[Min(0f)]
	[Tooltip("学生沿斜面向上时的移动速度倍率。1 为正常速度。")]
	public float uphillSpeedMultiplier = 1f;

	[Min(0f)]
	[Tooltip("上坡的垂直速度上限（米/秒）。超出时沿坡速度按比例降低。")]
	public float maxGroundRiseSpeed = 10f;

	[Min(0f)]
	[Tooltip("跨台阶时的垂直抬升速度（米/秒），例如车内斜面和台阶交接处。")]
	public float stepUpSpeed = 3.8f;

	[Header("坡面检测")]
	[Range(0f, 89.99f)]
	[Tooltip("地面与水平面的夹角超过此值时，按障碍处理。")]
	public float maxWalkableSlopeAngle = 65f;

	[Range(0f, 89.99f)]
	[Tooltip("小于或等于此角度的地面跳过前方支撑检查。")]
	public float flatGroundMaxAngle = 5f;

	[Min(0.01f)]
	[Tooltip("沿移动方向向前检查坡面支撑的距离（米）。")]
	public float groundSlopeSampleDistance = 0.12f;

	[Min(0f)]
	[Tooltip("前方支撑面与当前坡面的法线夹角容差（度）。")]
	public float groundSlopeNormalTolerance = 10f;

	[Min(0f)]
	[Tooltip("前方支撑点与当前坡面推算高度的偏差上限（米）。")]
	public float groundSlopeHeightTolerance = 0.05f;
}
