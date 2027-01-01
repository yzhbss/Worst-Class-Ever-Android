using System.Collections.Generic;
using UnityEngine;

public class PlaygroundComponent : UnitComponent
{
	private struct CapsuleRegion
	{
		private Matrix4x4 worldToLocal;

		private Vector3 center;

		private float halfSegment;

		private float radiusSquared;

		private bool alongZ;

		public CapsuleRegion(CapsuleCollider collider)
		{
			worldToLocal = collider.transform.worldToLocalMatrix;
			center = collider.center;
			halfSegment = Mathf.Max(0f, collider.height * 0.5f - collider.radius);
			radiusSquared = collider.radius * collider.radius;
			alongZ = collider.direction == 2;
		}

		public bool Contains(Vector3 worldPosition)
		{
			Vector3 vector = worldToLocal.MultiplyPoint3x4(worldPosition) - center;
			float num = (alongZ ? vector.z : vector.x);
			float num2 = (alongZ ? vector.x : vector.z);
			float num3 = num - Mathf.Clamp(num, 0f - halfSegment, halfSegment);
			return num2 * num2 + num3 * num3 <= radiusSquared;
		}
	}

	private static readonly List<PlaygroundComponent> playgrounds = new List<PlaygroundComponent>();

	private const float HeightTolerance = 2f;

	private Transform runwayRoot;

	private CapsuleRegion outerRegion;

	private CapsuleRegion grassRegion;

	private Matrix4x4 boxWorldToLocal;

	private Vector3 boxCenter;

	private Vector3 boxHalfSize;

	private bool ready;

	internal static int RegionVersion { get; private set; }

	internal static bool HasRunway => playgrounds.Count > 0;

	public RunwayPathConfig RunwayPath { get; private set; }

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ClearRegion();
		RunwayPath = obj.GetComponent<RunwayPathConfig>();
		Transform part = obj.GetPart(EUnitPartType.Part1);
		Transform part2 = obj.GetPart(EUnitPartType.Part2);
		if (!(part == null) && !(part2 == null))
		{
			CapsuleCollider component = part.GetComponent<CapsuleCollider>();
			CapsuleCollider component2 = part2.GetComponent<CapsuleCollider>();
			BoxCollider component3 = part.GetComponent<BoxCollider>();
			if (!(component == null) && !(component2 == null) && !(component3 == null) && component.direction != 1 && component2.direction != 1)
			{
				runwayRoot = obj.transform;
				outerRegion = new CapsuleRegion(component);
				grassRegion = new CapsuleRegion(component2);
				boxWorldToLocal = component3.transform.worldToLocalMatrix;
				boxCenter = component3.center;
				boxHalfSize = component3.size * 0.5f;
				ready = true;
				playgrounds.Add(this);
				RegionVersion++;
			}
		}
	}

	public bool ContainsRunway(Vector3 worldPosition)
	{
		if (!ready || !base.IsActive || runwayRoot == null || base.owner == null || !base.owner.isActived)
		{
			return false;
		}
		if (Mathf.Abs(runwayRoot.InverseTransformPoint(worldPosition).y) > 2f)
		{
			return false;
		}
		Vector3 vector = boxWorldToLocal.MultiplyPoint3x4(worldPosition) - boxCenter;
		if (Mathf.Abs(vector.x) <= boxHalfSize.x && Mathf.Abs(vector.z) <= boxHalfSize.z)
		{
			return true;
		}
		if (outerRegion.Contains(worldPosition))
		{
			return !grassRegion.Contains(worldPosition);
		}
		return false;
	}

	public static bool IsPositionOnRunway(Vector3 worldPosition)
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (current != null && current.Contains(worldPosition))
		{
			return false;
		}
		for (int i = 0; i < playgrounds.Count; i++)
		{
			if (playgrounds[i].ContainsRunway(worldPosition))
			{
				return true;
			}
		}
		return false;
	}

	public override void OnPassive()
	{
		ClearRegion();
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearRegion();
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		ClearRegion();
		base.owner = null;
		base.OnRecycle();
	}

	private void ClearRegion()
	{
		if (playgrounds.Remove(this))
		{
			RegionVersion++;
		}
		ready = false;
		runwayRoot = null;
		RunwayPath = null;
		outerRegion = default;
		grassRegion = default;
		boxWorldToLocal = default;
		boxCenter = (boxHalfSize = Vector3.zero);
	}
}
