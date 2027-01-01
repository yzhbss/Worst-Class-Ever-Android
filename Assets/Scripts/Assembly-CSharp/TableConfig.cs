using System.Collections.Generic;
using UnityEngine;

public class TableConfig : MonoBehaviour, IDrawerOwner
{
	[Tooltip("关闭后，该桌子下的椅子不会被学生 NPC 选择。")]
	[SerializeField]
	protected bool allowNPCSit = true;

	[Tooltip("座位前没有桌板时勾选，学生坐下时双手不扶桌。")]
	public bool useNoDeskSitPose;

	[Tooltip("美术座位使用画板坐姿。")]
	public bool useArtSitPose;

	public ObjectModel drawerUnit;

	[SerializeField]
	[Tooltip("双层桌的下层抽屉。画室上层满时，道具画奖励放入这里。")]
	private ObjectModel lowerDrawerUnit;

	public ObjectModel chairObject;

	public ObjectModel bookObject;

	public ObjectModel penObject;

	[Tooltip("本桌试卷的 Unit 标记，与书和笔一样引用子物体。")]
	public ObjectModel examPaperObject;

	public List<Transform> itemPosList = new List<Transform>();

	[Tooltip("允许抽屉自动生成道具和补货。关闭后，只能调用 DrawerComponent.AddItemAsync 手动添加，不清除已存在的物品。")]
	[SerializeField]
	private bool allowDrawerItemGeneration = true;

	[Min(0f)]
	[Tooltip("消耗后剩余道具不超过这个数量时，补一件。")]
	public int refillRemainingThreshold = 1;

	public Transform bookStandPos;

	public Transform tableSetting;

	private bool hasDefaultPenPosition;

	private Vector3 defaultPenLocalPosition;

	public bool IsExamDesk
	{
		get
		{
			if (examPaperObject != null && MonoSingletonT<ClassroomManager>.Instance != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10;
			}
			return false;
		}
	}

	public Unit DrawerOccupant => GetChairUnit()?.GetComponent<ChairComponent>()?.sitter;

	internal DoodleBoardComponent DrawingBoard { get; set; }

	public List<Transform> DrawerItemPositions => itemPosList;

	public bool AllowNPCSit => allowNPCSit;

	public bool AllowDrawerItemGeneration => allowDrawerItemGeneration;

	private bool IsCleaningDesk
	{
		get
		{
			Unit unit = GetDrawerUnit();
			if (unit == null)
			{
				return false;
			}
			return unit.GetComponent<DrawerComponent>()?.IsCleaningClassroomDesk == true;
		}
	}

	public Unit GetExamPaperUnit()
	{
		if (!(examPaperObject != null))
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(examPaperObject.UID);
	}

	protected virtual void Awake()
	{
		CacheDefaultPenPosition();
	}

	private void CacheDefaultPenPosition()
	{
		if (!hasDefaultPenPosition && !(penObject == null) && penObject.transform.IsChildOf(base.transform))
		{
			defaultPenLocalPosition = base.transform.InverseTransformPoint(penObject.transform.position);
			hasDefaultPenPosition = true;
		}
	}

	public bool TryGetPenPosition(out Vector3 position)
	{
		CacheDefaultPenPosition();
		position = base.transform.TransformPoint(defaultPenLocalPosition);
		return hasDefaultPenPosition;
	}

	public virtual List<int> GetInitialRandomPoolIds()
	{
		if (IsCleaningDesk)
		{
			return StudentRandomPoolIds.GetInitialPoolIds(12, 1);
		}
		return StudentRandomPoolIds.GetInitialPoolIds(MonoSingletonT<ClassroomManager>.Instance.currentFloor, MonoSingletonT<UnitManager>.Instance.StudentCount);
	}

	public virtual int GetRefillRandomPoolId()
	{
		if (IsCleaningDesk)
		{
			return 0;
		}
		return StudentRandomPoolIds.GetDrawerRefillId(MonoSingletonT<ClassroomManager>.Instance.currentFloor, MonoSingletonT<UnitManager>.Instance.StudentCount);
	}

	public Unit GetDrawerUnit(bool lower = false)
	{
		ObjectModel objectModel = (lower ? lowerDrawerUnit : drawerUnit);
		if (!(objectModel != null))
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID);
	}

	public Unit GetChairUnit()
	{
		if (chairObject == null)
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(chairObject.UID);
	}
}
