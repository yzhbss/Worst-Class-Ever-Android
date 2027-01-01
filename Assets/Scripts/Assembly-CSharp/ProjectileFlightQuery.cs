using System;
using System.Collections.Generic;
using UnityEngine;

internal sealed class ProjectileFlightQuery
{
	internal delegate bool TargetFilter(Collider collider, out Unit target);

	private static readonly int WallLayer = LayerMask.NameToLayer("Wall");

	private readonly int mask;

	private readonly TargetFilter accepts;

	private readonly BoxCollider box;

	private readonly List<Collider> separating = new List<Collider>();

	private Collider[] overlaps = new Collider[16];

	private RaycastHit[] hits = new RaycastHit[16];

	private SphereCollider sphereProbe;

	private bool hitAtLaunch;

	private ulong launchTargetUID;

	private Vector3 BoxCenter => box.transform.TransformPoint(box.center);

	private Vector3 BoxHalfSize
	{
		get
		{
			Vector3 lossyScale = box.transform.lossyScale;
			return Vector3.Scale(box.size, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z))) * 0.5f;
		}
	}

	internal ProjectileFlightQuery(int mask, TargetFilter accepts, BoxCollider box = null)
	{
		this.mask = mask;
		this.accepts = accepts;
		this.box = box;
	}

	internal void Begin(Vector3 position, float radius, Vector3 direction)
	{
		Physics.SyncTransforms();
		int num = GetOverlaps(position, radius);
		hitAtLaunch = SelectOverlap(num, position, radius, direction, atLaunch: true, out launchTargetUID);
		Array.Clear(overlaps, 0, num);
	}

	internal bool TryHit(Vector3 position, float radius, Vector3 delta, out ulong targetUID, out float distance, out Vector3 hitPoint)
	{
		distance = 0f;
		hitPoint = position;
		if (hitAtLaunch)
		{
			targetUID = launchTargetUID;
			return true;
		}
		float magnitude = delta.magnitude;
		Vector3 direction = ((magnitude > 0f) ? (delta / magnitude) : Vector3.zero);
		int num = GetOverlaps(position, radius);
		for (int num2 = separating.Count - 1; num2 >= 0; num2--)
		{
			if (Array.IndexOf(overlaps, separating[num2], 0, num) < 0)
			{
				separating.RemoveAt(num2);
			}
		}
		bool flag = SelectOverlap(num, position, radius, direction, atLaunch: false, out targetUID);
		Array.Clear(overlaps, 0, num);
		if (flag || magnitude == 0f)
		{
			return flag;
		}
		int num3;
		while (true)
		{
			num3 = ((box != null) ? Physics.BoxCastNonAlloc(BoxCenter, BoxHalfSize, direction, hits, box.transform.rotation, magnitude, mask, QueryTriggerInteraction.Collide) : ((!(radius > 0f)) ? Physics.RaycastNonAlloc(position, direction, hits, magnitude, mask, QueryTriggerInteraction.Collide) : Physics.SphereCastNonAlloc(position, radius, direction, hits, magnitude, mask, QueryTriggerInteraction.Collide)));
			if (num3 < hits.Length)
			{
				break;
			}
			Array.Resize(ref hits, hits.Length * 2);
		}
		distance = float.MaxValue;
		for (int i = 0; i < num3; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!(raycastHit.distance >= distance) && (raycastHit.distance != 0f || !separating.Contains(raycastHit.collider)) && accepts(raycastHit.collider, out var target))
			{
				distance = raycastHit.distance;
				hitPoint = raycastHit.point;
				targetUID = target?.UID ?? 0;
			}
		}
		Array.Clear(hits, 0, num3);
		return distance < float.MaxValue;
	}

	private int GetOverlaps(Vector3 position, float radius)
	{
		int num;
		while (true)
		{
			num = ((box != null) ? Physics.OverlapBoxNonAlloc(BoxCenter, BoxHalfSize, overlaps, box.transform.rotation, mask, QueryTriggerInteraction.Collide) : Physics.OverlapSphereNonAlloc(position, radius, overlaps, mask, QueryTriggerInteraction.Collide));
			if (num < overlaps.Length)
			{
				break;
			}
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		return num;
	}

	private bool SelectOverlap(int count, Vector3 position, float radius, Vector3 direction, bool atLaunch, out ulong targetUID)
	{
		targetUID = 0uL;
		bool result = false;
		for (int i = 0; i < count; i++)
		{
			Collider collider = overlaps[i];
			if (!accepts(collider, out var target))
			{
				continue;
			}
			if (target != null)
			{
				targetUID = target.UID;
				return true;
			}
			if ((atLaunch ? (collider.gameObject.layer == WallLayer) : separating.Contains(collider)) && IsMovingOut(collider, position, radius, direction))
			{
				if (atLaunch)
				{
					separating.Add(collider);
				}
				continue;
			}
			result = true;
			if (!atLaunch)
			{
				break;
			}
		}
		return result;
	}

	private bool IsMovingOut(Collider other, Vector3 position, float radius, Vector3 direction)
	{
		if (sphereProbe == null)
		{
			GameObject gameObject = new GameObject("Projectile overlap query")
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			sphereProbe = gameObject.AddComponent<SphereCollider>();
			sphereProbe.enabled = false;
			sphereProbe.isTrigger = true;
		}
		sphereProbe.radius = Mathf.Max(radius, 0.0001f);
		sphereProbe.enabled = true;
		try
		{
			Transform transform = other.transform;
			if (!Physics.ComputePenetration(sphereProbe, position, Quaternion.identity, other, transform.position, transform.rotation, out var direction2, out var distance) && !Physics.ComputePenetration(sphereProbe, position - direction * 0.0001f, Quaternion.identity, other, transform.position, transform.rotation, out direction2, out distance))
			{
				return false;
			}
			return Vector3.Dot(direction, direction2) > 0.0001f;
		}
		finally
		{
			sphereProbe.enabled = false;
		}
	}

	internal void Dispose()
	{
		if (sphereProbe != null)
		{
			UnityEngine.Object.Destroy(sphereProbe.gameObject);
			sphereProbe = null;
		}
		separating.Clear();
	}
}
