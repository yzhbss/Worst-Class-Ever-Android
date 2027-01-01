using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ConveyorBelt : MonoBehaviour
{
	[Serializable]
	public sealed class PathSection
	{
		public Vector3 startPoint;

		public List<Vector3> waypoints = new List<Vector3>();

		public Vector3 endPoint = new Vector3(0f, 0f, 3f);
	}

	[Tooltip("原有路径为第一段，以下各段按列表顺序连接；段间瞬移，最后回到第一段。")]
	public List<PathSection> additionalSections = new List<PathSection>();

	[Header("轨迹（相对于当前节点的局部坐标）")]
	public Vector3 startPoint;

	public List<Vector3> waypoints = new List<Vector3>();

	public Vector3 endPoint = new Vector3(0f, 0f, 3f);

	[Tooltip("开启后由控制点生成平滑曲线；关闭时沿折线运动。")]
	public bool smoothPath;

	[Range(4f, 64f)]
	public int samplesPerSegment = 20;

	[Header("输送")]
	public bool faceMovement = true;

	[Tooltip("物品相对于路径朝向的旋转修正。")]
	public Vector3 itemRotation;

	[Header("生成")]
	[Tooltip("布局对应的容量与补货上限读取 LevelSceneSetting。")]
	public ConveyorLayout layout;

	[InspectorName("使用默认盘位数量作为上限")]
	[Tooltip("勾选后按路径长度及速度 × 生成间隔计算全部盘位，预览、初始铺货和补货均以此为上限，不受表中 Capacity/RefillLimit 限制；未勾选时使用配置表数量。")]
	public bool useSlotCountAsRefillLimit;

	[Tooltip("正式上课后，传送带加载完成即按速度 × 生成间隔一次性随机铺货，最多 Max Items On Belt 件且不超出路径；关闭后仅正式上课时从起点逐个生成。")]
	public bool prefillOnStart = true;

	[Tooltip("仅关闭 Prefill On Start 时，控制第一件物品是否立即生成。")]
	public bool spawnImmediately = true;

	public float speed => Mathf.Max(0f, ConfigManager.LevelSceneSetting.conveyorBeltSpeed);

	public int maxItemsOnBelt
	{
		get
		{
			if (layout != ConveyorLayout.Four)
			{
				if (layout != ConveyorLayout.Three)
				{
					return ConfigManager.LevelSceneSetting.conveyorSingleCapacity;
				}
				return ConfigManager.LevelSceneSetting.conveyorThreeCapacity;
			}
			return ConfigManager.LevelSceneSetting.conveyorFourCapacity;
		}
	}

	public int maxAutoRefillItems
	{
		get
		{
			if (layout != ConveyorLayout.Four)
			{
				if (layout != ConveyorLayout.Three)
				{
					return ConfigManager.LevelSceneSetting.conveyorSingleRefillLimit;
				}
				return ConfigManager.LevelSceneSetting.conveyorThreeRefillLimit;
			}
			return ConfigManager.LevelSceneSetting.conveyorFourRefillLimit;
		}
	}

	public int PathRevision { get; private set; }

	public void NotifyPathChanged()
	{
		PathRevision++;
	}

	private void OnValidate()
	{
		samplesPerSegment = Mathf.Clamp(samplesPerSegment, 4, 64);
		NotifyPathChanged();
	}
}
