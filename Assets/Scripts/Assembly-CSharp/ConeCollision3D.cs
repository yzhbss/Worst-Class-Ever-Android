using System;
using UnityEngine;

public static class ConeCollision3D
{
	public static bool IsEditorVisual => false;

	public static bool ContainsPoint(Vector3 worldPoint, Vector3 apex, Vector3 axis, float height, float fullAngleDeg)
	{
		if (height <= 0f || fullAngleDeg <= 0f)
		{
			return false;
		}
		axis = NormalizeAxis(axis);
		Vector3 vector = worldPoint - apex;
		float num = Vector3.Dot(vector, axis);
		if (num < 0f || num > height)
		{
			return false;
		}
		float f = fullAngleDeg * 0.5f * (MathF.PI / 180f);
		float num2 = num * Mathf.Tan(f);
		return (vector - axis * num).sqrMagnitude <= num2 * num2 + 1E-06f;
	}

	public static bool IntersectsCollider(Collider collider, Vector3 apex, Vector3 axis, float height, float fullAngleDeg)
	{
		if (collider == null)
		{
			return false;
		}
		return IntersectsBounds(collider.bounds, apex, axis, height, fullAngleDeg);
	}

	public static bool IntersectsBounds(Bounds bounds, Vector3 apex, Vector3 axis, float height, float fullAngleDeg)
	{
		Vector3 center = bounds.center;
		Vector3 extents = bounds.extents;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				for (int k = -1; k <= 1; k += 2)
				{
					if (ContainsPoint(center + new Vector3(extents.x * (float)i, extents.y * (float)j, extents.z * (float)k), apex, axis, height, fullAngleDeg))
					{
						return true;
					}
				}
			}
		}
		return ContainsPoint(center, apex, axis, height, fullAngleDeg);
	}

	public static int OverlapNonAlloc(Vector3 apex, Vector3 axis, float height, float fullAngleDeg, Collider[] results, int layerMask, QueryTriggerInteraction queryTriggers = QueryTriggerInteraction.Collide)
	{
		if (results == null || results.Length == 0 || height <= 0f || fullAngleDeg <= 0f)
		{
			return 0;
		}
		axis = NormalizeAxis(axis);
		GetBroadphaseSphere(apex, axis, height, fullAngleDeg, out var center, out var radius);
		int num = Physics.OverlapSphereNonAlloc(center, radius, results, layerMask, queryTriggers);
		int result = 0;
		for (int i = 0; i < num; i++)
		{
			Collider collider = results[i];
			if (!(collider == null) && IntersectsCollider(collider, apex, axis, height, fullAngleDeg))
			{
				results[result++] = collider;
			}
		}
		return result;
	}

	public static Unit TryGetUnit(Collider collider)
	{
		if (collider == null)
		{
			return null;
		}
		ObjectModel objectModel = collider.GetComponent<ObjectModel>();
		if (objectModel == null)
		{
			objectModel = collider.GetComponentInParent<ObjectModel>();
		}
		if (objectModel == null)
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID);
	}

	public static void GetBroadphaseSphere(Vector3 apex, Vector3 axis, float height, float fullAngleDeg, out Vector3 center, out float radius)
	{
		axis = NormalizeAxis(axis);
		float f = fullAngleDeg * 0.5f * (MathF.PI / 180f);
		float num = height * Mathf.Tan(f);
		center = apex + axis * (height * 0.5f);
		radius = height * 0.5f + num;
	}

	private static Vector3 NormalizeAxis(Vector3 axis)
	{
		if (axis.sqrMagnitude < 1E-08f)
		{
			return Vector3.forward;
		}
		return axis.normalized;
	}
}
