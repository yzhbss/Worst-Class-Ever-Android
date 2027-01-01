using UnityEngine;

[CreateAssetMenu(menuName = "Gameplay/背包配置")]
public sealed class BackpackSettings : ScriptableObject
{
	[Min(1f)]
	[Tooltip("每个道具实例占一格")]
	public int capacity = 4;

	[Min(0.1f)]
	[InspectorName("往其他学生包里塞道具时长（秒）")]
	public float insertSeconds = 1.5f;

	[Min(0f)]
	[InspectorName("背在身上时的额外交互距离（米）")]
	public float wornExtraReach = 0.6f;

	[Tooltip("相对于学生脊柱上 BackPackPos 挂点的位置偏移（米）。")]
	public Vector3 wornPosition;

	public Vector3 wornRotation;
}
