using System;
using System.Collections.Generic;
using UnityEngine;

public class ClassroomItem : MonoBehaviour
{
	public Transform teacherPos;

	public Transform studentPos;

	[Tooltip("教室内部的本地范围，包含座位和讲台，排除走廊和相邻房间。")]
	[SerializeField]
	private Bounds interior = new Bounds(new Vector3(0f, 1.75f, 0.5f), new Vector3(8f, 4.5f, 12f));

	[InspectorName("启用 NPC 随机选点范围")]
	[SerializeField]
	private bool useNpcWanderBounds;

	[InspectorName("NPC 随机选点范围")]
	[SerializeField]
	private Bounds npcWanderBounds = new Bounds(new Vector3(0f, 1.75f, 0.5f), new Vector3(8f, 4.5f, 12f));

	public int floorIndex;

	[Tooltip("追加布局根相对本层的位置，用于对齐走廊和关卡门口。")]
	public Vector3 layoutOffset;

	public GameObject HideRoot;

	[Tooltip("大扫除楼层走廊和办公室的残渣生成范围。碰撞体可以禁用。")]
	public BoxCollider CleaningFloorBox;

	[SerializeField]
	[HideInInspector]
	private Vector3[] cleaningExteriorLocalPoints = Array.Empty<Vector3>();

	public bool UseNpcWanderBounds => useNpcWanderBounds;

	internal Bounds NpcWanderLocalBounds => npcWanderBounds;

	public Bounds NpcWanderWorldBounds => GetWorldBounds(base.transform, npcWanderBounds);

	public Vector3 LayoutPosition => base.transform.TransformPoint(layoutOffset);

	public IReadOnlyList<Vector3> CleaningExteriorLocalPoints => cleaningExteriorLocalPoints;

	public Bounds InteriorWorldBounds => GetWorldBounds(base.transform, interior);

	internal Bounds CleaningFloorWorldBounds
	{
		get
		{
			Bounds interiorWorldBounds = InteriorWorldBounds;
			if (CleaningFloorBox != null)
			{
				interiorWorldBounds.Encapsulate(GetWorldBounds(localBounds: new Bounds(CleaningFloorBox.center, CleaningFloorBox.size), space: CleaningFloorBox.transform));
			}
			return interiorWorldBounds;
		}
	}

	internal bool AllowsNpcWanderPoint(Vector3 point)
	{
		if (useNpcWanderBounds)
		{
			return npcWanderBounds.Contains(base.transform.InverseTransformPoint(point));
		}
		return true;
	}

	public bool Contains(Vector3 position)
	{
		return interior.Contains(base.transform.InverseTransformPoint(position));
	}

	public bool ContainsCleaningExterior(Vector3 position)
	{
		if (CleaningFloorBox == null)
		{
			return false;
		}
		Vector3 point = CleaningFloorBox.transform.InverseTransformPoint(position);
		return new Bounds(CleaningFloorBox.center, CleaningFloorBox.size).Contains(point);
	}

	public bool ContainsCleaningFloor(Vector3 position)
	{
		if (!Contains(position))
		{
			return ContainsCleaningExterior(position);
		}
		return true;
	}

	private static Bounds GetWorldBounds(Transform space, Bounds localBounds)
	{
		Bounds result = new Bounds(space.TransformPoint(localBounds.center), Vector3.zero);
		Vector3 min = localBounds.min;
		Vector3 max = localBounds.max;
		for (int i = 0; i < 8; i++)
		{
			Vector3 position = new Vector3(((i & 1) == 0) ? min.x : max.x, ((i & 2) == 0) ? min.y : max.y, ((i & 4) == 0) ? min.z : max.z);
			result.Encapsulate(space.TransformPoint(position));
		}
		return result;
	}
}
