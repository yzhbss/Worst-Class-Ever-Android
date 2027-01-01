using System;
using UnityEngine;

public class RunwayPathConfig : MonoBehaviour
{
	private struct Lane
	{
		public float radius;

		public float arc;

		public float length;
	}

	public CapsuleCollider outerCapsule;

	public CapsuleCollider grassCapsule;

	public Vector2 centerA = new Vector2(0f, -9f);

	public Vector2 centerB = new Vector2(0f, 9f);

	[Min(0.01f)]
	public float firstLaneRadius = 6.75f;

	[Min(0.01f)]
	public float laneWidth = 0.9f;

	[Range(1f, 16f)]
	public int laneCount = 4;

	public float groundHeight = 0.03f;

	public bool reverse;

	private Lane[] lanes;

	private Vector2 cachedA;

	private Vector2 cachedB;

	private float cachedRadius;

	private float cachedWidth;

	private float straight;

	private Vector3 axis;

	private Vector3 side;

	private int geometryFrame = -1;

	private bool geometryValid;

	public bool IsValid
	{
		get
		{
			if (Application.isPlaying && geometryFrame == Time.frameCount)
			{
				return geometryValid;
			}
			geometryFrame = Time.frameCount;
			geometryValid = (centerB - centerA).sqrMagnitude > 0.001f && firstLaneRadius > 0f && laneWidth > 0f && laneCount > 0 && (base.transform.lossyScale - Vector3.one).sqrMagnitude < 0.0001f && Vector3.Dot(base.transform.up, Vector3.up) > 0.999f;
			if (geometryValid)
			{
				PrepareGeometry();
			}
			return geometryValid;
		}
	}

	private void PrepareGeometry()
	{
		if (lanes == null || lanes.Length != laneCount || !cachedA.Equals(centerA) || !cachedB.Equals(centerB) || cachedRadius != firstLaneRadius || cachedWidth != laneWidth)
		{
			cachedA = centerA;
			cachedB = centerB;
			cachedRadius = firstLaneRadius;
			cachedWidth = laneWidth;
			Vector2 vector = centerB - centerA;
			straight = vector.magnitude;
			axis = new Vector3(vector.x, 0f, vector.y) / straight;
			side = Vector3.Cross(Vector3.up, axis);
			if (lanes == null || lanes.Length != laneCount)
			{
				lanes = new Lane[laneCount];
			}
			for (int i = 0; i < lanes.Length; i++)
			{
				float num = firstLaneRadius + (float)i * laneWidth;
				float num2 = MathF.PI * num;
				lanes[i] = new Lane
				{
					radius = num,
					arc = num2,
					length = 2f * (straight + num2)
				};
			}
		}
	}

	private void OnValidate()
	{
		geometryFrame = -1;
	}

	private void OnEnable()
	{
		geometryFrame = -1;
	}

	public float GetLaneLength(int lane)
	{
		if (!IsValid || lane < 0 || lane >= laneCount)
		{
			return 0f;
		}
		return GetLaneLengthUnchecked(lane);
	}

	internal float GetLaneLengthUnchecked(int lane)
	{
		return lanes[lane].length;
	}

	internal bool IsStraightAhead(int lane, float distance, float ahead)
	{
		float arc = lanes[lane].arc;
		float num = Mathf.Repeat(reverse ? (0f - distance) : distance, lanes[lane].length);
		float num2 = (reverse ? (num - ahead) : (num + ahead));
		if (!(num <= straight) || !(num2 >= 0f) || !(num2 <= straight))
		{
			if (num >= straight + arc && num <= 2f * straight + arc && num2 >= straight + arc)
			{
				return num2 <= 2f * straight + arc;
			}
			return false;
		}
		return true;
	}

	public float GetNearestDistance(int lane, Vector3 worldPosition)
	{
		Vector3 vector = base.transform.InverseTransformPoint(worldPosition);
		Vector2 vector2 = new Vector2(vector.x, vector.z) - centerA;
		if (!IsValid || lane < 0 || lane >= laneCount)
		{
			return 0f;
		}
		float num = vector2.x * axis.x + vector2.y * axis.z;
		float num2 = vector2.x * side.x + vector2.y * side.z;
		float radius = lanes[lane].radius;
		float arc = lanes[lane].arc;
		float num3 = ((num > straight) ? (straight + radius * Mathf.Atan2(num - straight, num2)) : ((!(num < 0f)) ? ((num2 >= 0f) ? num : (2f * straight + arc - num)) : (2f * straight + arc + radius * Mathf.Atan2(0f - num, 0f - num2))));
		if (!reverse)
		{
			return num3;
		}
		return Mathf.Repeat(0f - num3, lanes[lane].length);
	}

	public bool Evaluate(int lane, float distance, out Vector3 position, out Vector3 tangent)
	{
		position = (tangent = default);
		if (!IsValid || lane < 0 || lane >= laneCount)
		{
			return false;
		}
		Vector3 vector = new Vector3(centerA.x, groundHeight, centerA.y);
		Vector3 vector2 = new Vector3(centerB.x, groundHeight, centerB.y);
		float radius = lanes[lane].radius;
		float arc = lanes[lane].arc;
		float num = Mathf.Repeat(reverse ? (0f - distance) : distance, lanes[lane].length);
		if (num < straight)
		{
			position = vector + side * radius + axis * num;
			tangent = axis;
		}
		else if (num < straight + arc)
		{
			float f = (num - straight) / radius;
			float num2 = Mathf.Cos(f);
			float num3 = Mathf.Sin(f);
			position = vector2 + radius * (side * num2 + axis * num3);
			tangent = -side * num3 + axis * num2;
		}
		else if (num < straight * 2f + arc)
		{
			position = vector2 - side * radius - axis * (num - straight - arc);
			tangent = -axis;
		}
		else
		{
			float f2 = (num - straight * 2f - arc) / radius;
			float num4 = Mathf.Cos(f2);
			float num5 = Mathf.Sin(f2);
			position = vector - radius * (side * num4 + axis * num5);
			tangent = side * num5 - axis * num4;
		}
		position = base.transform.TransformPoint(position);
		tangent = base.transform.TransformDirection(reverse ? (-tangent) : tangent).normalized;
		return true;
	}

	private void OnDrawGizmosSelected()
	{
		if (!IsValid)
		{
			return;
		}
		for (int i = 0; i < laneCount; i++)
		{
			Gizmos.color = Color.HSVToRGB((float)i / (float)laneCount, 0.75f, 1f);
			float laneLength = GetLaneLength(i);
			Evaluate(i, 0f, out var position, out var tangent);
			for (int j = 1; j <= 160; j++)
			{
				Evaluate(i, laneLength * (float)j / 160f, out var position2, out tangent);
				Gizmos.DrawLine(position, position2);
				position = position2;
			}
		}
	}
}
