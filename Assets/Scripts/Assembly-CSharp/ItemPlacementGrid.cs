using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("School/Item Placement Grid")]
public sealed class ItemPlacementGrid : PlacementGridPlane
{
	[Tooltip("布局时允许在抽屉平面内旋转 90 度。占地网格应覆盖模型和实际碰撞体，平面放在物品底部。")]
	[SerializeField]
	private bool allowRotate90 = true;

	public bool AllowRotate90 => allowRotate90;

	private void Reset()
	{
		rows = 2;
		columns = 2;
		cellSize = 0.025f;
	}
}
