using System;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CampusGateLayoutConfig : MonoBehaviour
{
	[Serializable]
	public struct DisplayItem
	{
		public CampusShelfConfig.StockKind kind;

		[InspectorName("商品 Unit ID")]
		public int unitId;

		[InspectorName("货位局部偏移")]
		public Vector3 offset;
	}

	[Serializable]
	internal struct ContrabandItem
	{
		[InspectorName("物品 Unit ID")]
		public int unitId;

		[Min(0f)]
		[InspectorName("交货基础分")]
		public int deliveryScore;
	}

	public const int LayoutUnitId = 7057;

	[Tooltip("仅供单独打开 134 和烘焙使用。叠加到 101 时由查岗楼层提供走廊、电梯和上课铃。")]
	[SerializeField]
	private GameObject standaloneCorridor;

	[Header("查岗开局光照")]
	[SerializeField]
	private Light roundSun;

	[SerializeField]
	private Volume roundVolume;

	private bool roundSunEnabled;

	private bool roundVolumeEnabled;

	[Header("校门关书包渲染")]
	[Tooltip("仅替换使用这个网格的书包。未配置时沿用物品预制体。")]
	public Mesh originalBagMesh;

	public Mesh combinedBagMesh;

	public Material[] combinedBagMaterials;

	[Header("动线")]
	public CampusDeliveryConfig delivery;

	public CampusCrosswalkConfig crossing;

	public CampusShelfConfig bagShelf;

	public StudentNPCSpawner studentSpawner;

	public Transform[] gateApproaches;

	public Transform teacherSpawn;

	public CampusRetractableGateConfig retractableGate;

	[SerializeField]
	[HideInInspector]
	internal NavMeshLink[] navigationLinks;

	[Header("小卖部与摊位")]
	[InspectorName("分类商品及摆放")]
	public DisplayItem[] displayItems;

	[InspectorName("商品随机池 ID")]
	public int goodsRandomPoolId = 150001;

	[Min(0f)]
	[InspectorName("在售商品上限")]
	public int goodsOnShelvesLimit = 24;

	[Min(0f)]
	[InspectorName("商品总存量上限")]
	public int liveGoodsLimit = 48;

	[Min(0.1f)]
	[InspectorName("商品补货时间（秒）")]
	public float goodsRestockSeconds = 2f;

	[InspectorName("开局小卖部货架")]
	public CampusShelfConfig openingShopShelf;

	[Min(0f)]
	[InspectorName("开局小卖部商品数")]
	public int openingShopGoods = 3;

	[Header("手提音响（相对交货返回点）")]
	[InspectorName("小卖部门内右侧位置")]
	public Vector3 speakerOffset = new Vector3(3.46f, 0.33f, 0.32f);

	[InspectorName("朝向角度")]
	public float speakerYaw = 78f;

	[Header("查岗道具刷新（所有学生共享，开局铺货不计）")]
	[Min(0f)]
	[InspectorName("普通道具次数上限")]
	public int normalRefillLimit = 5;

	[Min(0f)]
	[InspectorName("特殊道具次数上限")]
	public int specialRefillLimit = 3;

	[Min(0f)]
	[InspectorName("每人到达终点恢复普通次数")]
	public int normalRefillsPerDelivery = 3;

	[Min(0f)]
	[InspectorName("每人到达终点恢复特殊次数")]
	public int specialRefillsPerDelivery = 1;

	[SerializeField]
	[InspectorName("交货基础分配置")]
	[Tooltip("所有能交货得分的物品都会触发安检。未配置的物品默认计 3 分，手提音响独立计分。")]
	internal ContrabandItem[] contrabandItems = new ContrabandItem[8]
	{
		new ContrabandItem
		{
			unitId = 6001,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6002,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6004,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6007,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6013,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6020,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6042,
			deliveryScore = 1
		},
		new ContrabandItem
		{
			unitId = 6043,
			deliveryScore = 1
		}
	};

	internal Light RoundSun => roundSun;

	internal bool HasRoundLighting
	{
		get
		{
			if (roundSun != null)
			{
				return roundVolume != null;
			}
			return false;
		}
	}

	internal int NavigationReadyFrame { get; private set; }

	private void Awake()
	{
		NavigationReadyFrame = Time.frameCount + 2;
		ClassroomConfig active = ClassroomConfig.Active;
		bool flag = active != null && active.gameObject.scene != base.gameObject.scene;
		if (flag && standaloneCorridor != null)
		{
			ClassroomItem classroomByFloor = active.GetClassroomByFloor(15);
			if (classroomByFloor != null && classroomByFloor.HideRoot != null)
			{
				standaloneCorridor.SetActive(value: false);
			}
		}
		if (HasRoundLighting)
		{
			roundSunEnabled = roundSun.enabled;
			roundVolumeEnabled = roundVolume.enabled;
			if (flag)
			{
				SetRoundLightingActive(active: false);
			}
		}
	}

	internal void SetRoundLightingActive(bool active)
	{
		if (roundSun != null)
		{
			roundSun.enabled = active && roundSunEnabled;
		}
		if (roundVolume != null)
		{
			roundVolume.enabled = active && roundVolumeEnabled;
		}
	}
}
