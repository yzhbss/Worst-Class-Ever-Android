using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("School/Drawer Placement Grid")]
public sealed class DrawerPlacementGrid : PlacementGridPlane
{
	[Tooltip("同一抽屉内必须唯一且非负。网络挂载按此 ID 查找网格，不依赖子节点顺序。")]
	[SerializeField]
	[Min(0f)]
	private int gridID;

	[Tooltip("容量读取 LevelSceneSetting；网格形状继续由本 Prefab 配置。")]
	public DrawerCapacityKind capacityKind;

	public int GridID => gridID;

	public int MaxStoredItems => Mathf.Max(0, capacityKind switch
	{
		DrawerCapacityKind.Bed => ConfigManager.LevelSceneSetting.bedDrawerCapacity, 
		DrawerCapacityKind.Toilet => ConfigManager.LevelSceneSetting.toiletDrawerCapacity, 
		DrawerCapacityKind.Art => ConfigManager.LevelSceneSetting.artDrawerCapacity, 
		_ => ConfigManager.LevelSceneSetting.drawerCapacity, 
	});

	private void Reset()
	{
		rows = 8;
		columns = 12;
		cellSize = 0.025f;
	}

	public Vector3 GetCellCenter(RectInt cells)
	{
		return new Vector3(((float)cells.x + (float)cells.width * 0.5f) * base.CellSize - base.Size.x * 0.5f, 0f, ((float)cells.y + (float)cells.height * 0.5f) * base.CellSize - base.Size.y * 0.5f);
	}
}
