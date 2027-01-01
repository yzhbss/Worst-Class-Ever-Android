using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

public class DormitoryRoomConfig : MonoBehaviour
{
	internal readonly struct DoorPoint
	{
		public readonly Vector3 Position;

		public readonly float Distance;

		public DoorPoint(Vector3 position, float distance)
		{
			Position = position;
			Distance = distance;
		}
	}

	[Tooltip("对应灯组的 roomId，例如 7F_A。不同寝室使用不同标识。")]
	public string roomId;

	public bool allowNPC = true;

	[Tooltip("0 表示选床时不按楼层筛选，选中后再检查寻路。")]
	public int floorNumber;

	[Tooltip("宿舍房门定位点，可放在门内；只用于按 XZ 水平距离查找 1 米内的门。NPC 会寻路到门 Unit 附近可达的交互点。")]
	public Transform doorApproachPoint;

	private ClassroomBackDoorComponent cachedDoor;

	private Vector3 lookupPosition;

	private ulong cachedDoorUID;

	private float nextDoorLookup;

	private int sampleFrame = -1;

	private Vector3 sampleCenter;

	private Vector3 sampleInteractionPoint;

	private int sampleAgentType;

	private int sampleAreaMask;

	private readonly List<DoorPoint> doorPoints = new List<DoorPoint>(25);

	private static readonly Vector3[] doorOffsets = BuildDoorOffsets();

	public ClassroomBackDoorComponent FindDoor()
	{
		if (doorApproachPoint == null)
		{
			return null;
		}
		Vector3 position = doorApproachPoint.position;
		if (Time.time < nextDoorLookup && lookupPosition == position && cachedDoor?.Config != null && cachedDoor.IsActive && cachedDoor.Config.isActiveAndEnabled && cachedDoor.owner?.UID == cachedDoorUID && cachedDoor.owner.isActived)
		{
			return cachedDoor;
		}
		nextDoorLookup = Time.time + 0.5f;
		lookupPosition = position;
		ClassroomBackDoorComponent classroomBackDoorComponent = null;
		float num = 1f;
		foreach (Unit npcDoor in MonoSingletonT<UnitManager>.Instance.NpcDoors)
		{
			if (npcDoor == null || !npcDoor.isActived || npcDoor.transform == null)
			{
				continue;
			}
			ClassroomBackDoorComponent component = npcDoor.GetComponent<ClassroomBackDoorComponent>();
			if (component != null && component.IsActive && !(component.Config == null) && component.Config.isActiveAndEnabled)
			{
				Vector3 vector = npcDoor.Position - position;
				float num2 = vector.x * vector.x + vector.z * vector.z;
				if (!(num2 > num))
				{
					num = num2;
					classroomBackDoorComponent = component;
				}
			}
		}
		cachedDoor = classroomBackDoorComponent;
		cachedDoorUID = classroomBackDoorComponent?.owner.UID ?? 0;
		return cachedDoor;
	}

	private static Vector3[] BuildDoorOffsets()
	{
		Vector3[] array = new Vector3[25];
		for (int i = 1; i <= 3; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				float f = (float)j * MathF.PI / 4f;
				array[1 + (i - 1) * 8 + j] = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * ((float)i * 0.5f);
			}
		}
		return array;
	}

	internal List<DoorPoint> GetDoorPoints(Vector3 center, Vector3 interactionPoint, NavMeshQueryFilter filter)
	{
		if (sampleFrame == Time.frameCount && sampleCenter.Equals(center) && sampleInteractionPoint.Equals(interactionPoint) && sampleAgentType == filter.agentTypeID && sampleAreaMask == filter.areaMask)
		{
			return doorPoints;
		}
		sampleFrame = Time.frameCount;
		sampleCenter = center;
		sampleInteractionPoint = interactionPoint;
		sampleAgentType = filter.agentTypeID;
		sampleAreaMask = filter.areaMask;
		doorPoints.Clear();
		Vector3[] array = doorOffsets;
		foreach (Vector3 vector in array)
		{
			if (NavMesh.SamplePosition(center + vector, out var hit, 0.5f, filter) && Mathf.Abs(hit.position.y - center.y) <= 0.75f)
			{
				doorPoints.Add(new DoorPoint(hit.position, Vector3.Distance(hit.position, interactionPoint)));
			}
		}
		doorPoints.Sort((DoorPoint a, DoorPoint b) =>
		{
			float distance = a.Distance;
			return distance.CompareTo(b.Distance);
		});
		return doorPoints;
	}
}
