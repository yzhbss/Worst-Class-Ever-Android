using System;
using UnityEngine;

public sealed class PlayerStepUpSolver
{
	public struct Options
	{
		public float maxHeight;

		public float minHeight;

		public float skin;

		public float probeDistance;

		public float maxSlopeAngle;

		public int groundMask;

		public int obstacleMask;

		public bool hasGroundSupport;
	}

	public struct Result
	{
		public Vector3 displacement;

		public RaycastHit supportHit;

		public Vector3 lift;

		public Vector3 inward;

		public Collider obstacle;
	}

	public struct Traversal
	{
		public bool active;

		public bool lifting;

		public Vector3 expectedPosition;

		public Vector3 liftPosition;

		public Vector3 targetPosition;

		public Vector3 inputDirection;

		public Result step;
	}

	private RaycastHit[] obstacleHits = new RaycastHit[16];

	private RaycastHit[] sweepHits = new RaycastHit[16];

	private Collider[] overlapHits = new Collider[16];

	private static readonly float[] NearbyProbeAngles = new float[7] { 0f, 30f, -30f, 60f, -60f, 85f, -85f };

	private static readonly float[] ThinTopProbeInsets = new float[4] { 0.012f, 0.006f, 0.003f, 0.001f };

	private readonly Vector3[] nearbyWallNormals = new Vector3[7];

	private const int MaxQueryCapacity = 256;

	private const float MinInwardIntent = 0.035f;

	private const float AssistedTangentWeight = 0.35f;

	public static Traversal BeginTraversal(Vector3 position, Vector3 inputDirection, Result step)
	{
		return new Traversal
		{
			active = true,
			lifting = true,
			expectedPosition = position,
			liftPosition = position + step.lift,
			targetPosition = position + step.displacement,
			inputDirection = inputDirection.normalized,
			step = step
		};
	}

	public bool TryAdvance(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 up, Vector3 position, Vector3 inputDirection, float moveSpeed, float stepUpSpeed, float deltaTime, Transform ignoreRoot, Options options, ref Traversal traversal, out Vector3 displacement)
	{
		displacement = Vector3.zero;
		float num = Mathf.Max(0.001f, options.skin);
		if (!traversal.active || deltaTime <= 0f || moveSpeed <= 0f || inputDirection.sqrMagnitude <= 0.0001f || Vector3.Dot(inputDirection.normalized, traversal.inputDirection) < 0.5f || Vector3.Dot(inputDirection.normalized, traversal.step.inward) < 0.035f || (position - traversal.expectedPosition).sqrMagnitude > num * num * 4f)
		{
			traversal = default;
			return false;
		}
		RaycastHit supportHit = traversal.step.supportHit;
		if (supportHit.collider == null || traversal.step.obstacle == null || !PlayerMovementProbe.TryCast(scene, supportHit.point + up * num * 2f, -up, out var hit, num * 4f, options.groundMask) || hit.collider != supportHit.collider || Vector3.Angle(hit.normal, up) > options.maxSlopeAngle || (hit.point - supportHit.point).sqrMagnitude > num * num)
		{
			traversal = default;
			return false;
		}
		Vector3 vector = (traversal.lifting ? traversal.liftPosition : traversal.targetPosition) - position;
		float magnitude = vector.magnitude;
		float num2 = (traversal.lifting ? Mathf.Max(0f, stepUpSpeed) : (moveSpeed * Mathf.Clamp01(inputDirection.magnitude)));
		if (num2 <= 0f || HasOverlap(scene, point1 + vector, point2 + vector, radius, ignoreRoot, options.obstacleMask) || (magnitude > 0.0001f && HasBlockingSweep(scene, point1, point2, radius, vector / magnitude, magnitude, ignoreRoot, options.obstacleMask, traversal.lifting ? traversal.step.obstacle : null)))
		{
			traversal = default;
			return false;
		}
		displacement = Vector3.ClampMagnitude(vector, num2 * deltaTime);
		traversal.expectedPosition = position + displacement;
		if (magnitude <= num2 * deltaTime)
		{
			if (traversal.lifting)
			{
				traversal.lifting = false;
			}
			else
			{
				traversal.active = false;
			}
		}
		return true;
	}

	public bool TrySolve(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 up, Vector3 inputDirection, Transform ignoreRoot, Options options, out Result result)
	{
		result = default;
		Vector3 normalized = Vector3.ProjectOnPlane(inputDirection, up).normalized;
		if (normalized.sqrMagnitude < 0.0001f || radius <= 0f || options.maxHeight <= options.minHeight)
		{
			return false;
		}
		up.Normalize();
		options.skin = Mathf.Max(0.001f, options.skin);
		options.probeDistance = Mathf.Max(0f, options.probeDistance);
		Vector3 vector = ((Vector3.Dot(point1, up) < Vector3.Dot(point2, up)) ? point1 : point2);
		Vector3 vector2 = vector - up * radius;
		if (!options.hasGroundSupport && !HasNearbyFootSupport(scene, vector2, normalized, up, radius, ignoreRoot, options))
		{
			return false;
		}
		Vector3 vector3 = ResolveTallObstacleSlide(scene, point1, point2, vector2, radius, up, normalized, ignoreRoot, options);
		if (vector3.sqrMagnitude < 0.001225f)
		{
			return false;
		}
		normalized = vector3.normalized;
		float num = Mathf.Max(radius * 2f, options.skin * 4f);
		int num2 = CastCapsule(scene, point1 - normalized * num, point2 - normalized * num, radius, normalized, num + options.probeDistance, options.obstacleMask, ref obstacleHits);
		if (num2 < 0)
		{
			return false;
		}
		bool found = false;
		float bestScore = float.PositiveInfinity;
		for (int i = 0; i < num2; i++)
		{
			RaycastHit hit = obstacleHits[i];
			if (!(hit.distance < 0.001f) && !(hit.distance - num < (0f - options.skin) * 2f))
			{
				ConsiderObstacle(scene, point1, point2, radius, up, normalized, vector, vector2, ignoreRoot, options, hit, ref found, ref bestScore, ref result);
			}
		}
		Vector3 origin = vector2 + up * Mathf.Max(0.005f, options.minHeight * 0.5f);
		if (PlayerMovementProbe.TryCast(scene, origin, normalized, out var hit2, radius + options.probeDistance + options.skin, options.obstacleMask))
		{
			ConsiderObstacle(scene, point1, point2, radius, up, normalized, vector, vector2, ignoreRoot, options, hit2, ref found, ref bestScore, ref result);
		}
		if (!found)
		{
			float distance = radius + Mathf.Clamp(options.skin * 2f + 0.01f, 0.025f, 0.06f);
			for (int j = 1; j < NearbyProbeAngles.Length; j++)
			{
				Vector3 direction = Quaternion.AngleAxis(NearbyProbeAngles[j], up) * normalized;
				if (PlayerMovementProbe.TryCast(scene, origin, direction, out var hit3, distance, options.obstacleMask))
				{
					ConsiderObstacle(scene, point1, point2, radius, up, normalized, vector, vector2, ignoreRoot, options, hit3, ref found, ref bestScore, ref result);
				}
			}
		}
		return found;
	}

	private Vector3 ResolveTallObstacleSlide(PhysicsScene scene, Vector3 point1, Vector3 point2, Vector3 foot, float radius, Vector3 up, Vector3 input, Transform ignoreRoot, Options options)
	{
		float num = options.maxHeight + options.skin * 2f;
		float num2 = Mathf.Max(Vector3.Dot(point1 - foot, up), Vector3.Dot(point2 - foot, up)) + radius;
		if (num >= num2 - options.skin)
		{
			return input;
		}
		Vector3 origin = foot + up * num;
		float distance = radius + Mathf.Clamp(options.skin * 2f + 0.01f, 0.025f, 0.06f);
		int num3 = 0;
		for (int i = 0; i < NearbyProbeAngles.Length; i++)
		{
			Vector3 direction = Quaternion.AngleAxis(NearbyProbeAngles[i], up) * input;
			if (!PlayerMovementProbe.TryCast(scene, origin, direction, out var hit, distance, options.obstacleMask) || (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot)) || Mathf.Abs(Vector3.Dot(hit.normal, up)) > 0.35f || Vector3.Angle(hit.normal, up) <= options.maxSlopeAngle)
			{
				continue;
			}
			Vector3 normalized = Vector3.ProjectOnPlane(hit.normal, up).normalized;
			if (Vector3.Dot(input, normalized) >= -0.001f)
			{
				continue;
			}
			bool flag = false;
			for (int j = 0; j < num3; j++)
			{
				if (!(Vector3.Dot(nearbyWallNormals[j], normalized) <= 0.98f))
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				nearbyWallNormals[num3++] = normalized;
			}
		}
		Vector3 vector = input;
		for (int k = 0; k < 3; k++)
		{
			for (int l = 0; l < num3; l++)
			{
				float num4 = Vector3.Dot(vector, nearbyWallNormals[l]);
				if (num4 < 0f)
				{
					vector -= nearbyWallNormals[l] * num4;
				}
			}
		}
		for (int m = 0; m < num3; m++)
		{
			if (Vector3.Dot(vector, nearbyWallNormals[m]) < -0.001f)
			{
				return Vector3.zero;
			}
		}
		return vector;
	}

	private void ConsiderObstacle(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 up, Vector3 input, Vector3 bottom, Vector3 foot, Transform ignoreRoot, Options options, RaycastHit hit, ref bool found, ref float bestScore, ref Result best)
	{
		if (PlayerMovementProbe.Ignored(hit.collider, ignoreRoot) || Vector3.Angle(hit.normal, up) <= options.maxSlopeAngle)
		{
			return;
		}
		Vector3 vector = -Vector3.ProjectOnPlane(hit.normal, up).normalized;
		float num = Vector3.Dot(input, vector);
		if (num < 0.035f)
		{
			return;
		}
		if (!TryCandidate(scene, point1, point2, radius, up, input, vector, bottom, foot, ignoreRoot, options, hit, out var result))
		{
			if (num > 0.98f)
			{
				return;
			}
			Vector3 vector2 = Vector3.ProjectOnPlane(input, vector);
			Vector3 normalized = (vector + vector2 * 0.35f).normalized;
			if (!TryCandidate(scene, point1, point2, radius, up, normalized, vector, bottom, foot, ignoreRoot, options, hit, out result) && !TryCandidate(scene, point1, point2, radius, up, vector, vector, bottom, foot, ignoreRoot, options, hit, out result))
			{
				return;
			}
		}
		float sqrMagnitude = result.displacement.sqrMagnitude;
		if (!(sqrMagnitude >= bestScore))
		{
			bestScore = sqrMagnitude;
			best = result;
			found = true;
		}
	}

	private bool TryCandidate(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 up, Vector3 direction, Vector3 inward, Vector3 bottom, Vector3 foot, Transform ignoreRoot, Options options, RaycastHit obstacle, out Result result)
	{
		result = default;
		float b = Vector3.Dot(direction, inward);
		float num = Vector3.Dot(obstacle.point - bottom, inward);
		float num2 = Mathf.Max(options.skin, (num + options.skin) / Mathf.Max(0.035f, b));
		float num3 = options.probeDistance + radius * 2f + options.skin * 2f;
		if (num2 <= num3 && TryCandidateAtDistance(scene, point1, point2, radius, up, direction, inward, foot, ignoreRoot, options, obstacle, num2, out result))
		{
			return true;
		}
		for (int i = 0; i < ThinTopProbeInsets.Length; i++)
		{
			float num4 = ThinTopProbeInsets[i];
			if (!(num4 >= options.skin))
			{
				float num5 = Mathf.Max(0f, (num + num4) / Mathf.Max(0.035f, b));
				if (!(num5 > num3) && !(Mathf.Abs(num5 - num2) < 0.0001f) && TryCandidateAtDistance(scene, point1, point2, radius, up, direction, inward, foot, ignoreRoot, options, obstacle, num5, out result))
				{
					return true;
				}
			}
		}
		return false;
	}

	private bool TryCandidateAtDistance(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 up, Vector3 direction, Vector3 inward, Vector3 foot, Transform ignoreRoot, Options options, RaycastHit obstacle, float advance, out Result result)
	{
		result = default;
		Vector3 vector = direction * advance;
		Vector3 origin = foot + vector + up * (options.maxHeight + options.skin * 2f);
		if (!PlayerMovementProbe.TryCast(scene, origin, -up, out var hit, options.maxHeight + options.skin * 3f, options.groundMask) || (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot)) || Vector3.Angle(hit.normal, up) > options.maxSlopeAngle)
		{
			return false;
		}
		float num = Vector3.Dot(hit.point - foot, up);
		if (num < options.minHeight || num > options.maxHeight + options.skin)
		{
			return false;
		}
		Vector3 vector2 = up * (num + options.skin);
		Vector3 vector3 = point1 + vector2;
		Vector3 vector4 = point2 + vector2;
		if (HasOverlap(scene, vector3, vector4, radius, ignoreRoot, options.obstacleMask) || HasOverlap(scene, vector3 + vector, vector4 + vector, radius, ignoreRoot, options.obstacleMask) || HasBlockingSweep(scene, point1, point2, radius, up, vector2.magnitude, ignoreRoot, options.obstacleMask, obstacle.collider) || HasBlockingSweep(scene, vector3, vector4, radius, direction, advance, ignoreRoot, options.obstacleMask, null))
		{
			return false;
		}
		result.displacement = vector2 + vector;
		result.supportHit = hit;
		result.lift = vector2;
		result.inward = inward;
		result.obstacle = obstacle.collider;
		return true;
	}

	private bool HasNearbyFootSupport(PhysicsScene scene, Vector3 foot, Vector3 direction, Vector3 up, float radius, Transform ignoreRoot, Options options)
	{
		float num = Mathf.Max(0.04f, options.skin * 2f);
		float num2 = options.maxHeight + options.skin * 2f;
		for (int i = 0; i < 9; i++)
		{
			Vector3 vector = ((i == 0) ? foot : (foot - Quaternion.AngleAxis((float)(i - 1) * 45f, up) * direction * (radius + options.skin * 2f)));
			if (PlayerMovementProbe.TryCast(scene, vector + up * num2, -up, out var hit, num2 + num, options.groundMask) && (ignoreRoot == null || !hit.collider.transform.IsChildOf(ignoreRoot)) && Vector3.Angle(hit.normal, up) <= options.maxSlopeAngle && Mathf.Abs(Vector3.Dot(hit.point - foot, up)) <= num)
			{
				return true;
			}
		}
		return false;
	}

	internal bool HasClearPath(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 displacement, Transform ignoreRoot, int mask)
	{
		float magnitude = displacement.magnitude;
		if (!HasOverlap(scene, point1 + displacement, point2 + displacement, radius, ignoreRoot, mask))
		{
			if (!(magnitude <= 0.0001f))
			{
				return !HasBlockingSweep(scene, point1, point2, radius, displacement / magnitude, magnitude, ignoreRoot, mask, null);
			}
			return true;
		}
		return false;
	}

	private bool HasBlockingSweep(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 direction, float distance, Transform ignoreRoot, int mask, Collider steppingCollider)
	{
		int num = CastCapsule(scene, point1, point2, radius, direction, distance, mask, ref sweepHits);
		if (num < 0)
		{
			return true;
		}
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = sweepHits[i];
			if (!PlayerMovementProbe.Ignored(raycastHit.collider, ignoreRoot) && (!(raycastHit.distance <= 0.001f) || !(raycastHit.collider == steppingCollider)) && Vector3.Dot(raycastHit.normal, direction) < -0.001f)
			{
				return true;
			}
		}
		return false;
	}

	private bool HasOverlap(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Transform ignoreRoot, int mask)
	{
		int num;
		while (true)
		{
			num = scene.OverlapCapsule(point1, point2, radius, overlapHits, mask, QueryTriggerInteraction.Ignore);
			if (num < overlapHits.Length)
			{
				break;
			}
			if (overlapHits.Length >= 256)
			{
				return true;
			}
			Array.Resize(ref overlapHits, overlapHits.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			if (!PlayerMovementProbe.Ignored(overlapHits[i], ignoreRoot))
			{
				return true;
			}
		}
		return false;
	}

	private static int CastCapsule(PhysicsScene scene, Vector3 point1, Vector3 point2, float radius, Vector3 direction, float distance, int mask, ref RaycastHit[] hits)
	{
		while (true)
		{
			int num = scene.CapsuleCast(point1, point2, radius, direction, hits, distance, mask, QueryTriggerInteraction.Ignore);
			if (num < hits.Length)
			{
				return num;
			}
			if (hits.Length >= 256)
			{
				break;
			}
			Array.Resize(ref hits, hits.Length * 2);
		}
		return -1;
	}
}
