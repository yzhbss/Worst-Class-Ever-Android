using System;
using UnityEngine;

public sealed class PlayerStandUpSolver
{
	public struct Capsule
	{
		public Vector3 top;

		public Vector3 bottom;

		public float radius;

		public float FootOffset => Mathf.Min(top.y, bottom.y) - radius;
	}

	public struct Options
	{
		public float searchRadius;

		public float sampleSpacing;

		public float maxHeightDifference;

		public float maxSlopeAngle;

		public int obstacleMask;

		public int partitionMask;

		internal int? groundMask;

		internal float? contactTolerance;

		internal Collider body;

		internal Transform ignoredMount;

		internal bool allowStep;
	}

	private const float Skin = 0.005f;

	private readonly Collider[] _overlaps = new Collider[128];

	private readonly RaycastHit[] _hits = new RaycastHit[128];

	public void Clear()
	{
		Array.Clear(_overlaps, 0, _overlaps.Length);
		Array.Clear(_hits, 0, _hits.Length);
	}

	public bool TrySolve(PhysicsScene scene, Vector3 origin, Capsule standing, Capsule crawling, Transform ignoreRoot, Options options, out Vector3 position)
	{
		position = origin;
		if (HasSpace(scene, origin, standing, ignoreRoot, options.obstacleMask, 0.005f, options))
		{
			return true;
		}
		return TryFindNearby(scene, origin, standing, crawling, ignoreRoot, options, out position, includeCardinalDirections: false);
	}

	internal bool TryFindNearby(PhysicsScene scene, Vector3 origin, Capsule standing, Capsule moving, Transform ignoreRoot, Options options, out Vector3 position, bool includeCardinalDirections = true, int samplePass = 0)
	{
		position = origin;
		float num = Mathf.Max(0.05f, options.sampleSpacing);
		float num2 = Mathf.Max(0f, options.searchRadius);
		float num3 = float.MaxValue;
		bool result = false;
		float num4 = Mathf.Repeat((float)samplePass * 0.618034f, 1f);
		float num5 = Mathf.Repeat((float)samplePass * 0.41421357f, 1f);
		int num6 = Mathf.CeilToInt(num2 / num + num4);
		for (int i = 1; i <= num6; i++)
		{
			float num7 = Mathf.Min(num2, ((float)i - num4) * num);
			if (num7 * num7 > num3)
			{
				break;
			}
			int num8 = Mathf.Max(8, Mathf.CeilToInt(MathF.PI * 2f * num7 / num));
			if (includeCardinalDirections)
			{
				num8 = (num8 + 3) / 4 * 4;
			}
			int num9 = ((includeCardinalDirections && samplePass != 0 && i == num6) ? 4 : 0);
			for (int j = 0; j < num8 + num9; j++)
			{
				float f = ((j < num8) ? (((float)j + num5) * 2f * MathF.PI / (float)num8) : ((float)(j - num8) * (MathF.PI / 2f)));
				Vector3 position2 = origin + new Vector3(Mathf.Sin(f), 0f, Mathf.Cos(f)) * num7;
				if (TryGround(scene, origin, position2, standing, ignoreRoot, options, out position2))
				{
					float sqrMagnitude = (position2 - origin).sqrMagnitude;
					if (!(sqrMagnitude >= num3) && CanOccupyCandidate(scene, origin, position2, standing, moving, ignoreRoot, options))
					{
						result = true;
						num3 = sqrMagnitude;
						position = position2;
					}
				}
			}
		}
		return result;
	}

	private bool CanOccupyCandidate(PhysicsScene scene, Vector3 origin, Vector3 candidate, Capsule standing, Capsule moving, Transform ignoreRoot, Options options)
	{
		float skin = options.contactTolerance ?? 0.005f;
		if (!HasSpace(scene, candidate, standing, ignoreRoot, options.obstacleMask, skin, options))
		{
			return false;
		}
		if (HasClearPath(scene, origin, candidate, moving, ignoreRoot, options))
		{
			return true;
		}
		if (!options.allowStep || Mathf.Abs(candidate.y - origin.y) <= 0.01f)
		{
			return false;
		}
		Vector3 vector = ((candidate.y > origin.y) ? new Vector3(origin.x, candidate.y, origin.z) : new Vector3(candidate.x, origin.y, candidate.z));
		if (HasClearPath(scene, origin, vector, moving, ignoreRoot, options))
		{
			return HasClearPath(scene, vector, candidate, moving, ignoreRoot, options);
		}
		return false;
	}

	private bool TryGround(PhysicsScene scene, Vector3 origin, Vector3 candidate, Capsule standing, Transform ignoreRoot, Options options, out Vector3 position)
	{
		position = candidate;
		float num = Mathf.Max(0f, options.maxHeightDifference);
		float num2 = origin.y + standing.FootOffset;
		Vector3 origin2 = new Vector3(candidate.x, num2 + num + 0.01f, candidate.z);
		int num3 = scene.Raycast(origin2, Vector3.down, _hits, num * 2f + 0.02f, options.groundMask ?? options.obstacleMask, QueryTriggerInteraction.Ignore);
		if (num3 == _hits.Length)
		{
			return false;
		}
		float num4 = float.MaxValue;
		for (int i = 0; i < num3; i++)
		{
			RaycastHit raycastHit = _hits[i];
			if (!Ignored(raycastHit.collider, ignoreRoot, options) && !(raycastHit.distance >= num4) && !(Vector3.Angle(raycastHit.normal, Vector3.up) > options.maxSlopeAngle) && !(Mathf.Abs(raycastHit.point.y - num2) > num + 0.005f))
			{
				num4 = raycastHit.distance;
				position.y = raycastHit.point.y - standing.FootOffset + 0.01f;
			}
		}
		return num4 < float.MaxValue;
	}

	private bool HasSpace(PhysicsScene scene, Vector3 position, Capsule capsule, Transform ignoreRoot, int mask, float skin, Options options)
	{
		int num = scene.OverlapCapsule(position + capsule.top, position + capsule.bottom, Mathf.Max(0.001f, capsule.radius - skin), _overlaps, mask, QueryTriggerInteraction.Ignore);
		if (num == _overlaps.Length)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (!Ignored(_overlaps[i], ignoreRoot, options))
			{
				return false;
			}
		}
		return true;
	}

	private bool HasClearPath(PhysicsScene scene, Vector3 from, Vector3 to, Capsule crawling, Transform ignoreRoot, Options options)
	{
		float valueOrDefault = options.contactTolerance.GetValueOrDefault();
		int partitionMask = options.partitionMask;
		if (!HasSpace(scene, from, crawling, ignoreRoot, partitionMask, valueOrDefault, options) || !HasSpace(scene, to, crawling, ignoreRoot, partitionMask, valueOrDefault, options))
		{
			return false;
		}
		Vector3 vector = to - from;
		if (vector.sqrMagnitude <= 1E-06f)
		{
			return true;
		}
		int num = scene.CapsuleCast(from + crawling.top, from + crawling.bottom, Mathf.Max(0.001f, crawling.radius - valueOrDefault), vector.normalized, _hits, vector.magnitude, partitionMask, QueryTriggerInteraction.Ignore);
		if (num == _hits.Length)
		{
			return false;
		}
		for (int i = 0; i < num; i++)
		{
			if (!Ignored(_hits[i].collider, ignoreRoot, options))
			{
				return false;
			}
		}
		return true;
	}

	private static bool Ignored(Collider collider, Transform ignoreRoot, Options options)
	{
		if (!PlayerMovementProbe.Ignored(collider, ignoreRoot) && (!(options.ignoredMount != null) || !collider.transform.IsChildOf(options.ignoredMount)))
		{
			if (options.body != null)
			{
				return Physics.GetIgnoreCollision(options.body, collider);
			}
			return false;
		}
		return true;
	}
}
