using System;
using UnityEngine;

public class SphereSweep
{
	private RaycastHit[] hits = new RaycastHit[16];

	private Collider[] overlaps = new Collider[16];

	public bool TryHit(Vector3 origin, Vector3 delta, float radius, int layerMask, Func<Collider, bool> accepts, out Collider collider, out Vector3 position)
	{
		Vector3 normal;
		return TryHit(origin, delta, radius, layerMask, accepts, out collider, out position, out normal);
	}

	public bool TryHit(Vector3 origin, Vector3 delta, float radius, int layerMask, Func<Collider, bool> accepts, out Collider collider, out Vector3 position, out Vector3 normal)
	{
		collider = null;
		position = origin;
		normal = Vector3.zero;
		int num;
		while (true)
		{
			num = Physics.OverlapSphereNonAlloc(origin, radius, overlaps, layerMask, QueryTriggerInteraction.Collide);
			if (num < overlaps.Length)
			{
				break;
			}
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			if (accepts(overlaps[i]) && (collider == null || (collider.isTrigger && !overlaps[i].isTrigger)))
			{
				collider = overlaps[i];
			}
		}
		Array.Clear(overlaps, 0, overlaps.Length);
		if (collider != null)
		{
			return true;
		}
		float magnitude = delta.magnitude;
		if (magnitude <= 0f)
		{
			return false;
		}
		while (true)
		{
			num = Physics.SphereCastNonAlloc(origin, radius, delta / magnitude, hits, magnitude, layerMask, QueryTriggerInteraction.Collide);
			if (num < hits.Length)
			{
				break;
			}
			Array.Resize(ref hits, hits.Length * 2);
		}
		float num2 = float.MaxValue;
		for (int j = 0; j < num; j++)
		{
			if (!(hits[j].distance >= num2) && accepts(hits[j].collider))
			{
				num2 = hits[j].distance;
				collider = hits[j].collider;
				position = origin + delta / magnitude * num2;
				normal = hits[j].normal;
			}
		}
		Array.Clear(hits, 0, hits.Length);
		return collider != null;
	}

	public static bool IsFinite(Vector3 value)
	{
		if (!float.IsNaN(value.x) && !float.IsInfinity(value.x) && !float.IsNaN(value.y) && !float.IsInfinity(value.y) && !float.IsNaN(value.z))
		{
			return !float.IsInfinity(value.z);
		}
		return false;
	}
}
