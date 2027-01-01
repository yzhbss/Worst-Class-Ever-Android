using System;
using UnityEngine;

public sealed class PlayerObstacleSlideSolver
{
	private const int MaxQueryCapacity = 128;

	private const float ContactReach = 0.015f;

	private readonly Vector3[] planes = new Vector3[12];

	private RaycastHit[] hits = new RaycastHit[16];

	private PlayerWallContacts contactCache;

	private Collider[] overlaps = new Collider[16];

	private int planeCount;

	private CapsuleCollider capsule;

	private Transform ignoreRoot;

	private PlayerWallSlideSettings settings;

	private int obstacleMask;

	private float maxSlope;

	private float skin;

	private float radius;

	private float fullRadius;

	private float deltaTime;

	private Vector3 point1;

	private Vector3 point2;

	private Vector3 capsulePosition;

	private Quaternion capsuleRotation;

	public Vector3 Resolve(CapsuleCollider source, Rigidbody body, Vector3 velocity, float dt, Transform ownerRoot, int mask, float maxSlopeAngle, PlayerWallSlideSettings config, bool groundAssist, bool skipOldContacts, bool predictionOnly = false)
	{
		velocity.y = 0f;
		if (source == null || body == null || config == null || (!predictionOnly && !config.enabled) || velocity.sqrMagnitude < 1E-06f || dt <= 0f)
		{
			return velocity;
		}
		capsule = source;
		settings = config;
		ignoreRoot = ownerRoot;
		obstacleMask = mask;
		maxSlope = maxSlopeAngle;
		deltaTime = dt;
		skin = Mathf.Clamp(ConfigManager.MovementSetting.wallQuerySkin, 0.001f, 0.01f);
		BuildCapsule(body);
		if (contactCache == null || contactCache.gameObject != body.gameObject)
		{
			contactCache = body.GetComponent<PlayerWallContacts>();
			if (contactCache == null && !predictionOnly)
			{
				contactCache = body.gameObject.AddComponent<PlayerWallContacts>();
			}
		}
		planeCount = 0;
		if (!skipOldContacts && contactCache != null && !CollectContactPlanes())
		{
			return Vector3.zero;
		}
		if (predictionOnly)
		{
			Vector3 vector = ClipToPlanes(velocity);
			for (int i = 0; i < 4; i++)
			{
				if (!FindBlockingHit(vector, out var normal, out var distance))
				{
					return vector;
				}
				if (distance > 0.015f)
				{
					float b = vector.magnitude * deltaTime;
					return vector * Mathf.Clamp01(Mathf.Max(0f, distance - skin) / Mathf.Max(0.0001f, b));
				}
				if (!AddPlane(normal))
				{
					return Vector3.zero;
				}
				vector = ClipToPlanes(vector);
			}
			return Vector3.zero;
		}
		for (int j = 0; j < 4; j++)
		{
			Vector3 vector2 = ClipToPlanes(velocity);
			if (groundAssist)
			{
				vector2 = RetainSlideSpeed(vector2, velocity.magnitude);
			}
			if (vector2.sqrMagnitude < 1E-06f)
			{
				return Vector3.zero;
			}
			if (!FindBlockingHit(vector2, out var normal2, out var distance2) || distance2 > 0.015f)
			{
				if (!groundAssist || planeCount <= 0)
				{
					return vector2;
				}
				return AssistCorner(vector2, velocity);
			}
			if (!AddPlane(normal2))
			{
				break;
			}
		}
		Vector3 vector3 = ClipToPlanes(velocity);
		if (groundAssist)
		{
			vector3 = RetainSlideSpeed(vector3, velocity.magnitude);
		}
		if (vector3.sqrMagnitude < 1E-06f)
		{
			return Vector3.zero;
		}
		if (groundAssist)
		{
			vector3 = AssistCorner(vector3, velocity);
		}
		if (FindBlockingHit(vector3, out var _, out var distance3) && distance3 <= 0.015f)
		{
			float b2 = vector3.magnitude * deltaTime;
			vector3 *= Mathf.Clamp01(Mathf.Max(0f, distance3 - skin) / Mathf.Max(0.0001f, b2));
		}
		return vector3;
	}

	private void BuildCapsule(Rigidbody body)
	{
		Transform transform = capsule.transform;
		Vector3 lossyScale = transform.lossyScale;
		lossyScale = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
		Vector3 vector;
		float num;
		float num2;
		if (capsule.direction == 0)
		{
			vector = transform.right;
			num = lossyScale.x;
			num2 = Mathf.Max(lossyScale.y, lossyScale.z);
		}
		else if (capsule.direction == 2)
		{
			vector = transform.forward;
			num = lossyScale.z;
			num2 = Mathf.Max(lossyScale.x, lossyScale.y);
		}
		else
		{
			vector = transform.up;
			num = lossyScale.y;
			num2 = Mathf.Max(lossyScale.x, lossyScale.z);
		}
		Vector3 vector2 = body.position - body.transform.position;
		Vector3 vector3 = transform.TransformPoint(capsule.center) + vector2;
		fullRadius = Mathf.Max(0.01f, capsule.radius * num2);
		radius = Mathf.Max(0.005f, fullRadius - skin);
		float num3 = Mathf.Max(0f, capsule.height * num * 0.5f - fullRadius);
		point1 = vector3 + vector * num3;
		point2 = vector3 - vector * num3;
		capsulePosition = transform.position + vector2;
		capsuleRotation = transform.rotation;
	}

	private bool CollectContactPlanes()
	{
		foreach (PlayerWallContacts.Frame frame in contactCache.Frames)
		{
			if (Time.fixedTime - frame.time > Time.fixedDeltaTime * 1.5f)
			{
				continue;
			}
			if (frame.overflow)
			{
				return false;
			}
			for (int i = 0; i < frame.count; i++)
			{
				ContactPoint contactPoint = frame.points[i];
				Collider collider;
				Vector3 normal;
				if (contactPoint.thisCollider == capsule)
				{
					collider = contactPoint.otherCollider;
					normal = contactPoint.normal;
				}
				else
				{
					if (!(contactPoint.otherCollider == capsule))
					{
						continue;
					}
					collider = contactPoint.thisCollider;
					normal = -contactPoint.normal;
				}
				if (!Ignored(collider) && !(contactPoint.separation > 0.015f))
				{
					Vector3 vector = point2 - point1;
					float num = Mathf.Clamp01(Vector3.Dot(contactPoint.point - point1, vector) / Mathf.Max(1E-06f, vector.sqrMagnitude));
					if (!(Vector3.Distance(contactPoint.point, point1 + vector * num) > fullRadius + 0.015f) && (!SupportsClosestPoint(collider) || !(Vector3.Distance(collider.ClosestPoint(contactPoint.point), contactPoint.point) > 0.015f)) && TrySideNormal(normal, out var planar) && !AddPlane(planar))
					{
						return false;
					}
				}
			}
		}
		return true;
	}

	private Vector3 ClipToPlanes(Vector3 desired)
	{
		if (Feasible(desired))
		{
			return desired;
		}
		Vector3 result = Vector3.zero;
		float num = desired.sqrMagnitude;
		for (int i = 0; i < planeCount; i++)
		{
			Vector3 vector = desired - planes[i] * Vector3.Dot(desired, planes[i]);
			float sqrMagnitude = (vector - desired).sqrMagnitude;
			if (!(sqrMagnitude >= num) && Feasible(vector))
			{
				result = vector;
				num = sqrMagnitude;
			}
		}
		return result;
	}

	private bool Feasible(Vector3 velocity)
	{
		for (int i = 0; i < planeCount; i++)
		{
			if (Vector3.Dot(velocity, planes[i]) < -0.0001f)
			{
				return false;
			}
		}
		return true;
	}

	private bool AddPlane(Vector3 normal)
	{
		for (int i = 0; i < planeCount; i++)
		{
			if (Vector3.Dot(planes[i], normal) > 0.995f)
			{
				return true;
			}
		}
		if (planeCount >= planes.Length)
		{
			return false;
		}
		planes[planeCount++] = normal;
		return true;
	}

	private Vector3 RetainSlideSpeed(Vector3 slide, float inputSpeed)
	{
		float magnitude = slide.magnitude;
		if (magnitude < 0.0001f || inputSpeed < 0.0001f || magnitude >= inputSpeed)
		{
			return slide;
		}
		float num = magnitude / inputSpeed;
		float num2 = Mathf.Clamp(ConfigManager.MovementSetting.wallMinSlideIntent, 0.01f, 0.2f);
		if (num < num2)
		{
			return Vector3.zero;
		}
		float num3 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(num2, 0.25f, num));
		float b = Mathf.Lerp(magnitude, inputSpeed, Mathf.Clamp01(ConfigManager.MovementSetting.wallSpeedRetention) * num3);
		return slide * (Mathf.Min(inputSpeed, b) / magnitude);
	}

	private bool FindBlockingHit(Vector3 velocity, out Vector3 normal, out float distance)
	{
		normal = default;
		distance = float.PositiveInfinity;
		float magnitude = velocity.magnitude;
		if (magnitude < 0.0001f)
		{
			return false;
		}
		Vector3 vector = velocity / magnitude;
		int num = Cast(vector, Mathf.Max(0.015f, magnitude * deltaTime + skin));
		if (num < 0)
		{
			normal = -vector;
			distance = 0f;
			return true;
		}
		for (int i = 0; i < num; i++)
		{
			RaycastHit raycastHit = hits[i];
			if (!Ignored(raycastHit.collider) && !(raycastHit.distance >= distance))
			{
				Vector3 normal2 = raycastHit.normal;
				if ((!(raycastHit.distance <= 0.0001f) || InitialSideNormal(raycastHit.collider, vector, out normal2)) && TrySideNormal(normal2, out var planar) && !(Vector3.Dot(vector, planar) >= -0.001f))
				{
					normal = planar;
					distance = raycastHit.distance;
				}
			}
		}
		return distance < float.PositiveInfinity;
	}

	private bool InitialSideNormal(Collider other, Vector3 direction, out Vector3 normal)
	{
		if (Physics.ComputePenetration(capsule, capsulePosition, capsuleRotation, other, other.transform.position, other.transform.rotation, out var direction2, out var _) && TrySideNormal(direction2, out normal))
		{
			return true;
		}
		normal = default;
		if (!SupportsClosestPoint(other))
		{
			return false;
		}
		float num = float.PositiveInfinity;
		for (int i = 0; i < 3; i++)
		{
			Vector3 vector = i switch
			{
				1 => point2, 
				0 => point1, 
				_ => (point1 + point2) * 0.5f, 
			};
			Vector3 vector2 = vector - other.ClosestPoint(vector);
			float magnitude = vector2.magnitude;
			if (!(magnitude < 0.0001f) && !(magnitude > fullRadius + 0.015f) && !(magnitude >= num) && TrySideNormal(vector2 / magnitude, out var planar) && !(Vector3.Dot(direction, planar) >= -0.001f))
			{
				normal = planar;
				num = magnitude;
			}
		}
		return num < float.PositiveInfinity;
	}

	private static bool SupportsClosestPoint(Collider other)
	{
		if (!(other is BoxCollider) && !(other is SphereCollider) && !(other is CapsuleCollider))
		{
			if (other is MeshCollider meshCollider)
			{
				return meshCollider.convex;
			}
			return false;
		}
		return true;
	}

	private Vector3 AssistCorner(Vector3 slide, Vector3 desired)
	{
		float magnitude = slide.magnitude;
		if (magnitude < 0.0001f || ConfigManager.MovementSetting.wallCornerAssistAngle <= 0f || ConfigManager.MovementSetting.wallMaxCornerCorrection <= 0f)
		{
			return slide;
		}
		float f = Vector3.SignedAngle(slide / magnitude, desired, Vector3.up);
		if (Mathf.Abs(f) < 0.1f)
		{
			return slide;
		}
		float b = Mathf.Min(Mathf.Clamp(ConfigManager.MovementSetting.wallCornerAssistAngle, 0f, 25f), Mathf.Atan2(Mathf.Clamp(ConfigManager.MovementSetting.wallMaxCornerCorrection, 0f, 0.04f), magnitude * deltaTime) * 57.29578f);
		float num = Mathf.Sign(f) * Mathf.Min(Mathf.Abs(f), b);
		for (int i = 0; i < 2; i++)
		{
			Vector3 vector = Quaternion.AngleAxis(num * ((i == 0) ? 1f : 0.5f), Vector3.up) * slide;
			if (Vector3.Dot(vector, desired) > Vector3.Dot(slide, desired) + 0.0001f && PathClear(vector))
			{
				return vector;
			}
		}
		if (PathClear(slide))
		{
			return slide;
		}
		Vector3 vector2 = Quaternion.AngleAxis(0f - num, Vector3.up) * slide;
		if (Vector3.Dot(vector2.normalized, desired.normalized) > 0.05f && Feasible(vector2) && PathClear(vector2))
		{
			return vector2;
		}
		return slide;
	}

	private bool PathClear(Vector3 velocity)
	{
		if (FindBlockingHit(velocity, out var _, out var _))
		{
			return false;
		}
		Vector3 vector = velocity * deltaTime;
		if (vector.magnitude > fullRadius * 4f)
		{
			return false;
		}
		int num = Mathf.Clamp(Mathf.CeilToInt(vector.magnitude / Mathf.Max(0.01f, fullRadius * 0.5f)), 2, 8);
		for (int i = 1; i <= num; i++)
		{
			if (!PoseClear(vector * ((float)i / (float)num)))
			{
				return false;
			}
		}
		return true;
	}

	private bool PoseClear(Vector3 offset)
	{
		int num;
		while (true)
		{
			num = Physics.OverlapCapsuleNonAlloc(point1 + offset, point2 + offset, radius, overlaps, obstacleMask, QueryTriggerInteraction.Ignore);
			if (num < overlaps.Length)
			{
				break;
			}
			if (overlaps.Length >= 128)
			{
				return false;
			}
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = overlaps[i];
			if (!Ignored(collider) && Physics.ComputePenetration(capsule, capsulePosition + offset, capsuleRotation, collider, collider.transform.position, collider.transform.rotation, out var direction, out var distance) && !(Vector3.Angle(direction, Vector3.up) <= maxSlope))
			{
				bool flag = Physics.ComputePenetration(capsule, capsulePosition, capsuleRotation, collider, collider.transform.position, collider.transform.rotation, out var _, out var distance2);
				if (distance > (flag ? distance2 : 0f) + skin)
				{
					return false;
				}
			}
		}
		return true;
	}

	private int Cast(Vector3 direction, float distance)
	{
		while (true)
		{
			int num = Physics.CapsuleCastNonAlloc(point1, point2, radius, direction, hits, distance, obstacleMask, QueryTriggerInteraction.Ignore);
			if (num < hits.Length)
			{
				return num;
			}
			if (hits.Length >= 128)
			{
				break;
			}
			Array.Resize(ref hits, hits.Length * 2);
		}
		return -1;
	}

	private bool TrySideNormal(Vector3 normal, out Vector3 planar)
	{
		planar = default;
		if (normal.y < -0.05f || Vector3.Angle(normal, Vector3.up) <= maxSlope)
		{
			return false;
		}
		planar = Vector3.ProjectOnPlane(normal, Vector3.up).normalized;
		return planar.sqrMagnitude > 0.0001f;
	}

	private bool Ignored(Collider other)
	{
		if (!(other == null) && !other.isTrigger && (obstacleMask & (1 << other.gameObject.layer)) != 0 && !PlayerMovementProbe.Ignored(other, ignoreRoot))
		{
			return Physics.GetIgnoreCollision(capsule, other);
		}
		return true;
	}
}
