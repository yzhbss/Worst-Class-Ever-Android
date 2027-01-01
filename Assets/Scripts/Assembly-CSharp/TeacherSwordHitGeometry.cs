using System;
using UnityEngine;

public static class TeacherSwordHitGeometry
{
	private readonly struct Region
	{
		private readonly bool rectangle;

		private readonly bool disk;

		private readonly float radius;

		private readonly float halfWidth;

		private readonly float length;

		private readonly float halfHeight;

		private readonly float cosHalf;

		private readonly Vector2 left;

		private readonly Vector2 right;

		public Region(bool vertical, float radius, float angle, float thickness, float length, float width)
		{
			rectangle = vertical;
			disk = angle >= 359.999f;
			this.radius = Mathf.Max(0f, radius);
			halfWidth = Mathf.Max(0f, width) * 0.5f;
			this.length = Mathf.Max(0f, length);
			halfHeight = Mathf.Max(0f, thickness) * 0.5f;
			float f = angle * 0.5f * (MathF.PI / 180f);
			cosHalf = Mathf.Cos(f);
			right = new Vector2(Mathf.Sin(f), cosHalf) * this.radius;
			left = new Vector2(0f - right.x, right.y);
		}

		public Vector3 Closest(Vector3 point)
		{
			if (rectangle)
			{
				return new Vector3(Mathf.Clamp(point.x, 0f - halfWidth, halfWidth), point.y, Mathf.Clamp(point.z, 0f, length));
			}
			Vector2 vector = new Vector2(point.x, point.z);
			float magnitude = vector.magnitude;
			Vector2 vector2;
			if (disk || magnitude < 1E-06f || vector.y >= magnitude * cosHalf)
			{
				vector2 = ((magnitude > radius && magnitude > 0f) ? (vector * (radius / magnitude)) : vector);
			}
			else
			{
				Vector2 vector3 = ClosestOnRadius(vector, left);
				Vector2 vector4 = ClosestOnRadius(vector, right);
				vector2 = (((vector - vector3).sqrMagnitude <= (vector - vector4).sqrMagnitude) ? vector3 : vector4);
			}
			return new Vector3(vector2.x, Mathf.Clamp(point.y, 0f - halfHeight, halfHeight), vector2.y);
		}

		private static Vector2 ClosestOnRadius(Vector2 point, Vector2 end)
		{
			return end * Mathf.Clamp01(Vector2.Dot(point, end) / Mathf.Max(1E-07f, end.sqrMagnitude));
		}
	}

	public static bool Intersects(Collider collider, Vector3 origin, Quaternion basis, bool vertical, float radius, float angle, float thickness, float length, float width, float tolerance)
	{
		if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
		{
			return false;
		}
		Quaternion quaternion = Quaternion.Inverse(basis);
		Vector3 lossyScale = collider.transform.lossyScale;
		lossyScale = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
		if (collider is SphereCollider sphereCollider)
		{
			Vector3 vector = quaternion * (sphereCollider.transform.TransformPoint(sphereCollider.center) - origin);
			float capsuleRadius = sphereCollider.radius * Mathf.Max(lossyScale.x, Mathf.Max(lossyScale.y, lossyScale.z));
			return IntersectsCapsule(vector, vector, capsuleRadius, vertical, radius, angle, thickness, length, width, tolerance);
		}
		if (collider is CapsuleCollider capsuleCollider)
		{
			Vector3 vector2 = ((capsuleCollider.direction == 0) ? Vector3.right : ((capsuleCollider.direction == 1) ? Vector3.up : Vector3.forward));
			float num = ((capsuleCollider.direction == 0) ? lossyScale.x : ((capsuleCollider.direction == 1) ? lossyScale.y : lossyScale.z));
			float num2 = ((capsuleCollider.direction == 0) ? Mathf.Max(lossyScale.y, lossyScale.z) : ((capsuleCollider.direction == 1) ? Mathf.Max(lossyScale.x, lossyScale.z) : Mathf.Max(lossyScale.x, lossyScale.y)));
			float num3 = capsuleCollider.radius * num2;
			float num4 = Mathf.Max(0f, capsuleCollider.height * num * 0.5f - num3);
			Vector3 vector3 = capsuleCollider.transform.TransformPoint(capsuleCollider.center);
			Vector3 vector4 = capsuleCollider.transform.rotation * vector2 * num4;
			return IntersectsCapsule(quaternion * (vector3 - vector4 - origin), quaternion * (vector3 + vector4 - origin), num3, vertical, radius, angle, thickness, length, width, tolerance);
		}
		if (!vertical && angle > 180f && angle < 359.999f)
		{
			float num5 = angle * 0.25f;
			Region region = new Region(vertical: false, radius, angle * 0.5f, thickness, length, width);
			if (!IntersectsOther(collider, origin, basis * Quaternion.Euler(0f, 0f - num5, 0f), region, tolerance))
			{
				return IntersectsOther(collider, origin, basis * Quaternion.Euler(0f, num5, 0f), region, tolerance);
			}
			return true;
		}
		return IntersectsOther(collider, origin, basis, new Region(vertical, radius, angle, thickness, length, width), tolerance);
	}

	public static bool IntersectsCapsule(Vector3 a, Vector3 b, float capsuleRadius, bool vertical, float radius, float angle, float thickness, float length, float width, float tolerance = 0.002f)
	{
		float contactRadius = Mathf.Max(0f, capsuleRadius) + Mathf.Max(0f, tolerance);
		if (!vertical && angle > 180f && angle < 359.999f)
		{
			Region region = new Region(vertical: false, radius, angle * 0.5f, thickness, length, width);
			Quaternion quaternion = Quaternion.Euler(0f, angle * 0.25f, 0f);
			Quaternion quaternion2 = Quaternion.Inverse(quaternion);
			if (!IntersectsConvex(quaternion * a, quaternion * b, contactRadius, region))
			{
				return IntersectsConvex(quaternion2 * a, quaternion2 * b, contactRadius, region);
			}
			return true;
		}
		return IntersectsConvex(a, b, contactRadius, new Region(vertical, radius, angle, thickness, length, width));
	}

	private static float DistanceSquared(Vector3 point, Region region)
	{
		return (point - region.Closest(point)).sqrMagnitude;
	}

	private static bool IntersectsConvex(Vector3 a, Vector3 b, float contactRadius, Region region)
	{
		float num = contactRadius * contactRadius;
		if (DistanceSquared(a, region) <= num || DistanceSquared(b, region) <= num)
		{
			return true;
		}
		if ((b - a).sqrMagnitude < 1E-08f)
		{
			return false;
		}
		float num2 = 0f;
		float num3 = 1f;
		for (int i = 0; i < 36; i++)
		{
			float num4 = Mathf.Lerp(num2, num3, 1f / 3f);
			float num5 = Mathf.Lerp(num2, num3, 2f / 3f);
			if (DistanceSquared(Vector3.Lerp(a, b, num4), region) <= DistanceSquared(Vector3.Lerp(a, b, num5), region))
			{
				num3 = num5;
			}
			else
			{
				num2 = num4;
			}
		}
		return DistanceSquared(Vector3.Lerp(a, b, (num2 + num3) * 0.5f), region) <= num;
	}

	private static bool IntersectsOther(Collider collider, Vector3 origin, Quaternion basis, Region region, float tolerance)
	{
		Quaternion quaternion = Quaternion.Inverse(basis);
		Vector3 vector = collider.bounds.center;
		float num = Mathf.Max(0.0001f, tolerance);
		for (int i = 0; i < 96; i++)
		{
			Vector3 vector2 = origin + basis * region.Closest(quaternion * (vector - origin));
			Vector3 vector3 = collider.ClosestPoint(vector2);
			if ((vector3 - vector2).sqrMagnitude <= num * num)
			{
				return true;
			}
			if ((vector3 - vector).sqrMagnitude < 1E-10f)
			{
				return false;
			}
			vector = vector3;
		}
		return false;
	}
}
