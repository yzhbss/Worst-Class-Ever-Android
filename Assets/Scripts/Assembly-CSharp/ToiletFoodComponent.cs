using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class ToiletFoodComponent : FoodComponent, IItemDurabilityDepletedHandler, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private static readonly Dictionary<int, List<Unit>> groundLeftoversByFloor = new Dictionary<int, List<Unit>>();

	private const float SweepCellSize = 2f;

	private static readonly Dictionary<Vector3Int, List<Unit>> sweepCells = new Dictionary<Vector3Int, List<Unit>>();

	private Vector3Int sweepCell;

	private int? groundFloor;

	private int groundIndex;

	private ClassroomItem groundRoom;

	private ClassroomConfig groundLayout;

	private Vector3 indexedPosition;

	private ClassroomItem sampledRoom;

	private ClassroomConfig sampledLayout;

	private PlaygroundNavigationArea sampledArea;

	private Vector3 sampledPosition;

	private int sampledFloor;

	private int sampledAgentType;

	private int sampledAreaMask;

	private double floorSampleExpires;

	private bool sampledOnFloor;

	private bool sampledInsideRoom;

	private RoleData roleData;

	private ToiletFoodConfig config;

	private GameObject foodVisual;

	private GameObject leftoversVisual;

	private GameObject unopenedVisual;

	private GameObject openedVisual;

	internal static uint GroundRevision { get; private set; }

	public bool IsLeftovers => roleData.NetData.ToiletFoodLeftovers;

	internal bool IsLooseLeftovers
	{
		get
		{
			if (IsLeftovers)
			{
				return roleData.NetData.MountingPointNet.MountingUID == 0;
			}
			return false;
		}
	}

	public bool HasLeftoversVisual => leftoversVisual != null;

	public override void Init(Unit unit)
	{
		base.Init(unit);
		roleData = unit.GetData<RoleData>();
	}

	public override void OnActive()
	{
		base.OnActive();
		RefreshGroundLeftovers();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = obj.GetComponent<ToiletFoodConfig>();
		unopenedVisual = FindVisual(obj, EUnitPartType.Part1);
		openedVisual = FindVisual(obj, EUnitPartType.Part2);
		foodVisual = ((config != null) ? config.foodVisual : null);
		leftoversVisual = ((config != null && config.leftoversVisual != null) ? config.leftoversVisual : FindVisual(obj, EUnitPartType.Part3));
		base.OnBindObj(obj);
		RefreshPackageVisuals();
		RefreshGroundLeftovers();
	}

	private static GameObject FindVisual(ObjectModel obj, EUnitPartType partType)
	{
		Transform part = obj.GetPart(partType);
		if (part != null)
		{
			return part.gameObject;
		}
		UnitPart[] componentsInChildren = obj.GetComponentsInChildren<UnitPart>(includeInactive: true);
		foreach (UnitPart unitPart in componentsInChildren)
		{
			if (unitPart.PartType == partType && unitPart.GetComponentInParent<ObjectModel>(includeInactive: true) == obj)
			{
				return unitPart.gameObject;
			}
		}
		return null;
	}

	protected override void RefreshPackageVisuals()
	{
		if (foodVisual != null)
		{
			foodVisual.SetActive(!IsLeftovers);
		}
		base.RefreshPackageVisuals();
		if (IsLeftovers)
		{
			if (unopenedVisual != null)
			{
				unopenedVisual.SetActive(value: false);
			}
			if (openedVisual != null)
			{
				openedVisual.SetActive(value: false);
			}
		}
		if (leftoversVisual != null)
		{
			leftoversVisual.SetActive(IsLeftovers);
		}
	}

	public void ApplyLeftovers()
	{
		bool num = !IsLeftovers;
		roleData.NetData.ToiletFoodLeftovers = true;
		base.owner.GetData<ItemData>().CurrentDurability = 0f;
		RefreshPackageVisuals();
		RefreshGroundLeftovers();
		if (num && MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner)
		{
			MsgCenter.Broadcast(MsgID.OnHoldItem, base.owner.UID, base.owner.ID);
		}
	}

	internal static IReadOnlyList<Unit> GetGroundLeftovers(int floor)
	{
		if (!groundLeftoversByFloor.TryGetValue(floor, out var value))
		{
			return Array.Empty<Unit>();
		}
		return value;
	}

	internal bool PrecedesInFloorList(ToiletFoodComponent other)
	{
		if (groundFloor == other.groundFloor)
		{
			return groundIndex < other.groundIndex;
		}
		return false;
	}

	private static int Cell(float coordinate)
	{
		return Mathf.FloorToInt(coordinate / 2f);
	}

	internal static void CollectNearbyLeftovers(Vector3 center, float radius, List<Unit> results)
	{
		results.Clear();
		int num = Cell(center.x - radius) - 1;
		int num2 = Cell(center.x + radius) + 1;
		int num3 = Cell(center.z - radius) - 1;
		int num4 = Cell(center.z + radius) + 1;
		long num5 = ((long)num2 - (long)num + 1) * ((long)num4 - (long)num3 + 1);
		foreach (KeyValuePair<int, List<Unit>> item in groundLeftoversByFloor)
		{
			int key = item.Key;
			ClassroomItem classroomItem = ClassroomConfig.Active?.GetClassroomByFloor(key);
			if (classroomItem != null)
			{
				Bounds cleaningFloorWorldBounds = classroomItem.CleaningFloorWorldBounds;
				Vector3 point = new Vector3(center.x, cleaningFloorWorldBounds.center.y, center.z);
				if (cleaningFloorWorldBounds.SqrDistance(point) > radius * radius)
				{
					continue;
				}
			}
			if (item.Value.Count <= num5)
			{
				results.AddRange(item.Value);
				continue;
			}
			for (int i = num; i <= num2; i++)
			{
				for (int j = num3; j <= num4; j++)
				{
					if (sweepCells.TryGetValue(new Vector3Int(i, key, j), out var value))
					{
						results.AddRange(value);
					}
				}
			}
		}
	}

	internal bool IsOnCleaningFloor(ClassroomItem room, PlaygroundNavigationArea area, NavMeshAgent agent, bool requireFresh)
	{
		if (!IsLooseLeftovers)
		{
			return false;
		}
		Vector3 position = base.owner.Position;
		ClassroomConfig active = ClassroomConfig.Active;
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		if (!requireFresh && unscaledTimeAsDouble < floorSampleExpires && sampledPosition.Equals(position) && (object)sampledRoom == room && sampledFloor == room.floorIndex && (object)sampledLayout == active && sampledArea == area && (sampledInsideRoom || area == null || (sampledAgentType == agent.agentTypeID && sampledAreaMask == (agent.areaMask & area.AreaMask))))
		{
			return sampledOnFloor;
		}
		sampledInsideRoom = room.Contains(position);
		RaycastHit hit;
		if (sampledInsideRoom)
		{
			sampledOnFloor = BroomComponent.TryGetSweepFloor(position, room.transform.position.y, out hit);
		}
		else if (area == null)
		{
			sampledOnFloor = false;
		}
		else
		{
			sampledAgentType = agent.agentTypeID;
			sampledAreaMask = agent.areaMask & area.AreaMask;
			NavMeshQueryFilter filter = new NavMeshQueryFilter
			{
				agentTypeID = sampledAgentType,
				areaMask = sampledAreaMask
			};
			sampledOnFloor = area.TrySampleDestination(position, 0.6f, filter, out var hit2) && BroomComponent.TryGetSweepFloor(position, hit2.position.y, out hit);
		}
		sampledPosition = position;
		sampledRoom = room;
		sampledFloor = room.floorIndex;
		sampledLayout = active;
		sampledArea = area;
		floorSampleExpires = unscaledTimeAsDouble + 0.1;
		return sampledOnFloor;
	}

	internal void RefreshGroundLeftovers(Vector3? position = null)
	{
		GroundRevision++;
		floorSampleExpires = 0.0;
		if (!base.IsActive || base.owner.transform == null || !IsLeftovers || roleData.NetData.MountingPointNet.MountingUID != 0L)
		{
			RemoveGroundLeftovers();
		}
		else
		{
			UpdateGroundFloor(position ?? base.owner.Position);
		}
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (groundFloor.HasValue)
		{
			Vector3 position = roleData.NetData.Position;
			if (!position.Equals(indexedPosition) || (object)groundLayout != ClassroomConfig.Active)
			{
				UpdateGroundFloor(base.owner.Position);
			}
		}
	}

	private void UpdateGroundFloor(Vector3 position)
	{
		ClassroomConfig active = ClassroomConfig.Active;
		if (groundFloor.HasValue && (object)groundLayout == active)
		{
			if (indexedPosition.Equals(position))
			{
				return;
			}
			if (groundRoom != null && groundRoom.ContainsCleaningFloor(position))
			{
				GroundRevision++;
				floorSampleExpires = 0.0;
				UpdateSweepCell(position, groundFloor.Value);
				indexedPosition = position;
				return;
			}
		}
		GroundRevision++;
		floorSampleExpires = 0.0;
		ClassroomItem classroomItem = null;
		if (active != null && active.classroomTransList != null)
		{
			foreach (ClassroomItem classroomTrans in active.classroomTransList)
			{
				if (classroomTrans != null && classroomTrans.ContainsCleaningFloor(position))
				{
					classroomItem = classroomTrans;
					break;
				}
			}
		}
		int num = ((classroomItem != null) ? classroomItem.floorIndex : 0);
		if (groundFloor != num)
		{
			RemoveGroundLeftovers();
			if (!groundLeftoversByFloor.TryGetValue(num, out var value))
			{
				value = new List<Unit>();
				groundLeftoversByFloor.Add(num, value);
			}
			groundIndex = value.Count;
			value.Add(base.owner);
			sweepCell = new Vector3Int(Cell(position.x), num, Cell(position.z));
			AddToSweepCell();
			groundFloor = num;
		}
		else
		{
			UpdateSweepCell(position, num);
		}
		groundLayout = active;
		groundRoom = classroomItem;
		indexedPosition = position;
	}

	private void UpdateSweepCell(Vector3 position, int floor)
	{
		Vector3Int vector3Int = new Vector3Int(Cell(position.x), floor, Cell(position.z));
		if (!(vector3Int == sweepCell))
		{
			RemoveFromSweepCell();
			sweepCell = vector3Int;
			AddToSweepCell();
		}
	}

	private void AddToSweepCell()
	{
		if (!sweepCells.TryGetValue(sweepCell, out var value))
		{
			sweepCells.Add(sweepCell, value = new List<Unit>());
		}
		value.Add(base.owner);
	}

	private void RemoveFromSweepCell()
	{
		List<Unit> list = sweepCells[sweepCell];
		list.Remove(base.owner);
		if (list.Count == 0)
		{
			sweepCells.Remove(sweepCell);
		}
	}

	internal void OnLooseItemMoved(Vector3 position)
	{
		if (groundFloor.HasValue)
		{
			UpdateGroundFloor(position);
		}
	}

	private void RemoveGroundLeftovers()
	{
		floorSampleExpires = 0.0;
		sampledRoom = null;
		sampledLayout = null;
		sampledArea = null;
		if (groundFloor.HasValue)
		{
			GroundRevision++;
			RemoveFromSweepCell();
			List<Unit> list = groundLeftoversByFloor[groundFloor.Value];
			int num = list.Count - 1;
			if (groundIndex != num)
			{
				Unit unit = list[num];
				list[groundIndex] = unit;
				unit.GetComponent<ToiletFoodComponent>().groundIndex = groundIndex;
			}
			list.RemoveAt(num);
			if (list.Count == 0)
			{
				groundLeftoversByFloor.Remove(groundFloor.Value);
			}
			groundFloor = null;
		}
		groundRoom = null;
		groundLayout = null;
	}

	public bool OnDurabilityDepleted(Unit user)
	{
		if (user == null || !HasLeftoversVisual)
		{
			return false;
		}
		user.GetComponent<StudentItemUseComponent>()?.StopUseItem();
		user.GetComponent<StudentItemUseComponent>()?.BlockHeldUseInputs();
		ToiletInteractionUtility.Request(base.owner, user, ToiletOperation.Leftovers, base.owner);
		return true;
	}

	public override void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (!IsLeftovers)
		{
			base.OnItemStartUse(user, useType);
		}
	}

	public override void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (!IsLeftovers)
		{
			base.OnItemUseSuccess(user, useType);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RemoveGroundLeftovers();
		base.OnDisBindObj(obj);
		config = null;
		foodVisual = null;
		leftoversVisual = null;
		unopenedVisual = null;
		openedVisual = null;
	}

	public override void OnPassive()
	{
		RemoveGroundLeftovers();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		RemoveGroundLeftovers();
		indexedPosition = default;
		roleData = null;
		config = null;
		foodVisual = null;
		leftoversVisual = null;
		unopenedVisual = null;
		openedVisual = null;
		base.OnRecycle();
		base.owner = null;
	}
}
