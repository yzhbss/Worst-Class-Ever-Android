using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusShelfConfig : AutoSyncObject
{
	public enum StockKind
	{
		Mixed = 0,
		Snack = 1,
		Fruit = 2,
		Grill = 3,
		Sausage = 4,
		Baozi = 5
	}

	[Serializable]
	public struct FixedStockSlot
	{
		[InspectorName("货位")]
		public Transform anchor;
	}

	[InspectorName("商品类别")]
	public StockKind stockKind;

	[InspectorName("货物挂点")]
	public Transform stockRoot;

	[InspectorName("书包货位")]
	public Transform[] backpackSlots;

	[InspectorName("随机商品货位")]
	public Transform[] foodSlots;

	[InspectorName("旧商品货位（参与随机）")]
	public FixedStockSlot[] fixedStockSlots;

	[Min(0f)]
	[InspectorName("货架额外拾取距离（米）")]
	public float shelfExtraReach = 0.8f;

	[InspectorName("书包 Unit ID")]
	public int backpackId = 3099;

	[Min(0.1f)]
	[InspectorName("书包补货时间（秒）")]
	public float restockSeconds = 2f;
}
