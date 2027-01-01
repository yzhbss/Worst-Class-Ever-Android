using UnityEngine;

public class BedConfig : MonoBehaviour
{
	public ObjectModel drawer;

	[Min(0f)]
	[Tooltip("消耗后剩余道具不超过这个数量时，补一件。")]
	public int refillRemainingThreshold;

	[Tooltip("当前床位的枕头模型")]
	public Transform pillow;

	[Tooltip("靠着时枕头的位置和旋转；请放在枕头层级之外")]
	public Transform pillowHalfLyingPoint;

	[Tooltip("躺下时枕头的位置和旋转；请放在枕头层级之外")]
	public Transform pillowFullyLyingPoint;

	public BedComponent Bed { get; internal set; }

	public Transform ApproachPoint { get; private set; }

	public Transform HalfLyingPoint { get; private set; }

	public Transform FullyLyingPoint { get; private set; }

	public Transform ExitPoint => ApproachPoint;

	public DormitoryRoomConfig Room { get; private set; }

	public bool IsReady
	{
		get
		{
			if (ApproachPoint != null && HalfLyingPoint != null)
			{
				return FullyLyingPoint != null;
			}
			return false;
		}
	}

	public DrawerComponent Drawer
	{
		get
		{
			if (!(drawer == null))
			{
				return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(drawer.UID)?.GetComponent<DrawerComponent>();
			}
			return null;
		}
	}

	public void BindParts(ObjectModel model)
	{
		ApproachPoint = model.GetPart(EUnitPartType.Part1);
		HalfLyingPoint = model.GetPart(EUnitPartType.Part2);
		FullyLyingPoint = model.GetPart(EUnitPartType.Part3);
		Room = model.GetComponentInParent<DormitoryRoomConfig>();
	}

	public Transform GetPosturePoint(BedPhase phase)
	{
		if (phase != BedPhase.FullyLying)
		{
			return HalfLyingPoint;
		}
		return FullyLyingPoint;
	}
}
