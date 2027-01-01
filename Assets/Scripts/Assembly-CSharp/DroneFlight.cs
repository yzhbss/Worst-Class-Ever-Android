using System;
using UnityEngine;
using UnityEngine.SceneManagement;

internal sealed class DroneFlight
{
	private const float Skin = 0.012f;

	private const float LaunchSearchDistance = 3f;

	private const float LaunchSearchStep = 0.5f;

	private const float MaxYawSpeed = 360f;

	private static readonly Vector3[] LaunchDirections = CreateLaunchDirections();

	private readonly SphereSweep sweep = new SphereSweep();

	private readonly Func<Collider, bool> obstacle;

	private readonly Func<Collider, bool> launchObstacle;

	private Collider ownHull;

	private SphereCollider overlapSphere;

	private Scene overlapScene;

	private Vector3 sweepStart;

	private Vector3 sweepDelta;

	private Vector3 sweepDirection;

	private Vector3 overlapNormal;

	private float sweepRadius;

	private Transform pilot;

	private Transform item;

	private Vector3 velocity;

	private Vector3 velocityRate;

	public DroneFlight()
	{
		obstacle = IsObstacle;
		launchObstacle = IsLaunchObstacle;
	}

	private bool IsLaunchObstacle(Collider other)
	{
		if (item != null && other.transform.IsChildOf(item))
		{
			return false;
		}
		if (other.isTrigger)
		{
			return DroneCombat.GetDrone(other) != null;
		}
		return true;
	}

	private bool IsObstacle(Collider other)
	{
		if (other == ownHull)
		{
			return false;
		}
		if (other.isTrigger && DroneCombat.GetDrone(other) == null)
		{
			return false;
		}
		if ((pilot != null && other.transform.IsChildOf(pilot)) || (item != null && other.transform.IsChildOf(item)))
		{
			return false;
		}
		if (ownHull == null || other.bounds.SqrDistance(sweepStart) > sweepRadius * sweepRadius)
		{
			return true;
		}
		PrepareOverlapSphere(sweepRadius);
		if (!SpherePenetration(other, sweepStart, out var normal, out var depth))
		{
			return true;
		}
		if (Vector3.Dot(sweepDirection, normal) < -0.0001f)
		{
			RecordOverlapNormal(normal);
			return true;
		}
		if (other is BoxCollider || other is SphereCollider || other is CapsuleCollider || other is MeshCollider { convex: not false })
		{
			return false;
		}
		int num = Mathf.CeilToInt(sweepDelta.magnitude / Mathf.Max(0.01f, overlapSphere.radius * 0.5f));
		if (num > 8)
		{
			RecordOverlapNormal(-sweepDirection);
			return true;
		}
		for (int i = 1; i <= num; i++)
		{
			Vector3 position = sweepStart + sweepDelta * ((float)i / (float)num);
			if (SpherePenetration(other, position, out var normal2, out var depth2) && (depth2 > depth + 0.0001f || Vector3.Dot(sweepDirection, normal2) < -0.0001f))
			{
				RecordOverlapNormal(normal2);
				return true;
			}
		}
		return false;
	}

	private bool SpherePenetration(Collider other, Vector3 position, out Vector3 normal, out float depth)
	{
		return Physics.ComputePenetration(overlapSphere, position, Quaternion.identity, other, other.transform.position, other.transform.rotation, out normal, out depth);
	}

	private void RecordOverlapNormal(Vector3 normal)
	{
		if (overlapNormal == Vector3.zero || Vector3.Dot(sweepDirection, normal) < Vector3.Dot(sweepDirection, overlapNormal))
		{
			overlapNormal = normal;
		}
	}

	private void PrepareOverlapSphere(float radius)
	{
		if (overlapSphere == null)
		{
			GameObject gameObject = new GameObject("Drone overlap query")
			{
				hideFlags = HideFlags.HideAndDontSave
			};
			overlapScene = UnityEngine.SceneManagement.SceneManager.CreateScene("Drone overlap query " + gameObject.GetInstanceID(), new CreateSceneParameters(LocalPhysicsMode.Physics3D));
			UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(gameObject, overlapScene);
			overlapSphere = gameObject.AddComponent<SphereCollider>();
			overlapSphere.isTrigger = true;
		}
		if (overlapSphere.radius != radius)
		{
			overlapSphere.radius = radius;
		}
	}

	public bool TryLaunch(Unit user, Unit held, float yaw, float radius, out Vector3 position)
	{
		pilot = user.transform;
		item = held.transform;
		Transform partRoot = user.GetPartRoot(EUnitPartType.HitBox_Head);
		Vector3 vector = ((partRoot != null) ? partRoot.position : (user.Position + Vector3.up * (1.2f * pilot.lossyScale.y)));
		Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
		Vector3 vector2 = quaternion * Vector3.forward * 0.48f + Vector3.up * 0.08f;
		position = vector + vector2;
		Physics.SyncTransforms();
		try
		{
			if (CanLaunchAt(vector, position, radius))
			{
				return true;
			}
			Vector3 vector3 = position;
			for (float num = 0.5f; num <= 3f; num += 0.5f)
			{
				Vector3[] launchDirections = LaunchDirections;
				foreach (Vector3 vector4 in launchDirections)
				{
					Vector3 vector5 = vector3 + quaternion * vector4 * num;
					if (CanLaunchAt(vector, vector5, radius))
					{
						position = vector5;
						return true;
					}
				}
			}
			return false;
		}
		finally
		{
			pilot = (item = null);
		}
	}

	private bool CanLaunchAt(Vector3 start, Vector3 candidate, float radius)
	{
		if (!sweep.TryHit(candidate, Vector3.zero, radius + 0.012f, -1, launchObstacle, out var collider, out var position))
		{
			return !sweep.TryHit(start, candidate - start, 0.012f, -1, obstacle, out collider, out position);
		}
		return false;
	}

	private static Vector3[] CreateLaunchDirections()
	{
		Vector3[] array = new Vector3[26];
		int num = 0;
		int[] array2 = new int[3] { 0, 1, -1 };
		int[] array3 = new int[3] { 1, 0, -1 };
		int[] array4 = new int[3] { 0, 1, -1 };
		int[] array5 = array2;
		foreach (int num2 in array5)
		{
			int[] array6 = array3;
			foreach (int num3 in array6)
			{
				int[] array7 = array4;
				foreach (int num4 in array7)
				{
					if (num4 != 0 || num2 != 0 || num3 != 0)
					{
						array[num++] = new Vector3(num4, num2, num3).normalized;
					}
				}
			}
		}
		return array;
	}

	public void ResetMotion()
	{
		velocity = Vector3.zero;
		velocityRate = Vector3.zero;
		ownHull = null;
		sweepStart = (sweepDelta = (sweepDirection = (overlapNormal = Vector3.zero)));
		sweepRadius = 0f;
		if (overlapSphere != null)
		{
			if (Application.isPlaying)
			{
				UnityEngine.Object.Destroy(overlapSphere.gameObject);
			}
			else
			{
				UnityEngine.Object.DestroyImmediate(overlapSphere.gameObject);
			}
			overlapSphere = null;
		}
		if (overlapScene.IsValid())
		{
			UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(overlapScene);
			overlapScene = default;
		}
	}

	public static float FollowHeading(float yaw, float target, ref float rate, float response, float dt)
	{
		if (dt <= 0f)
		{
			return yaw;
		}
		float num = Mathf.SmoothDampAngle(yaw, target, ref rate, Mathf.Max(0.03f, response), 360f, dt);
		if (Mathf.Abs(Mathf.DeltaAngle(num, target)) < 0.01f && Mathf.Abs(rate) < 0.1f)
		{
			rate = 0f;
			return target;
		}
		return Mathf.Repeat(num, 360f);
	}

	public static Vector3 NormalizeVelocity(Vector3 velocity, Vector3 speedLimits)
	{
		return new Vector3(velocity.x / speedLimits.x, velocity.y / speedLimits.y, velocity.z / speedLimits.z);
	}

	private static Vector3 Horizontal(Vector3 value)
	{
		return new Vector3(value.x, 0f, value.z);
	}

	public static Vector3 ClampVelocity(Vector3 velocity, Vector3 speedLimits)
	{
		return Vector3.Scale(Vector3.ClampMagnitude(NormalizeVelocity(velocity, speedLimits), 1f), speedLimits);
	}

	private static float SmoothTime(DroneSettings settings, bool braking)
	{
		return Mathf.Max(0.02f, braking ? settings.brakingTime : settings.accelerationTime) * 0.45f;
	}

	private Vector3 UpdateVelocity(Vector3 target, Vector3 speedLimits, DroneSettings settings, float dt)
	{
		Vector3 vector = Horizontal(velocity);
		Vector3 vector2 = Horizontal(target);
		Vector3 currentVelocity = Horizontal(velocityRate);
		bool braking = vector2.sqrMagnitude < vector.sqrMagnitude * 0.99f || Vector3.Dot(vector, vector2) < 0f;
		Vector3 vector3 = Vector3.SmoothDamp(vector, vector2, ref currentVelocity, SmoothTime(settings, braking), float.PositiveInfinity, dt);
		float currentVelocity2 = velocityRate.y;
		bool braking2 = target.y * target.y < velocity.y * velocity.y * 0.99f || target.y * velocity.y < 0f;
		vector3.y = Mathf.SmoothDamp(velocity.y, target.y, ref currentVelocity2, SmoothTime(settings, braking2), float.PositiveInfinity, dt);
		velocityRate = new Vector3(currentVelocity.x, currentVelocity2, currentVelocity.z);
		return ClampVelocity(vector3, speedLimits);
	}

	public bool Step(DroneComponent drone, ref DroneFlightNet flight, Vector3 input, float heading, DroneSettings cfg, float dt)
	{
		if (dt <= 0f)
		{
			return true;
		}
		float num = Mathf.DeltaAngle(flight.yaw, heading);
		float num2 = 1f - Mathf.Exp(-2f * dt / Mathf.Max(0.03f, cfg.turnResponse));
		float num3 = Mathf.Clamp(num * num2, -360f * dt, 360f * dt);
		flight.yaw = ((Mathf.Abs(num) < 0.01f) ? heading : Mathf.Repeat(flight.yaw + num3, 360f));
		if (velocity == Vector3.zero && input == Vector3.zero)
		{
			velocityRate = Vector3.zero;
			return true;
		}
		Vector3 speedLimits = drone.SpeedLimits;
		Vector3 vector = Quaternion.Euler(0f, flight.yaw, 0f) * Vector3.Scale(input, speedLimits);
		Vector3 vector2 = velocity;
		velocity = UpdateVelocity(vector, speedLimits, cfg, dt);
		if (vector == Vector3.zero && NormalizeVelocity(velocity, speedLimits).sqrMagnitude < 1E-06f && NormalizeVelocity(velocityRate, speedLimits).sqrMagnitude < 0.0001f)
		{
			velocity = (velocityRate = Vector3.zero);
		}
		Vector3 vector3 = (vector2 + velocity) * (0.5f * dt);
		bool result = true;
		for (int i = 0; i < 2; i++)
		{
			if (!(vector3.sqrMagnitude > 1E-12f))
			{
				break;
			}
			Vector3 vector4 = InRange(flight, flight.position + vector3);
			flight.position = SweepTo(drone, flight.position, vector4, out var blocked, out var normal);
			if (!blocked)
			{
				break;
			}
			result = false;
			if (normal == Vector3.zero)
			{
				velocity = (velocityRate = Vector3.zero);
				break;
			}
			velocity -= normal * Mathf.Min(0f, Vector3.Dot(velocity, normal));
			velocityRate -= normal * Mathf.Min(0f, Vector3.Dot(velocityRate, normal));
			vector3 = Vector3.ProjectOnPlane(vector4 - flight.position, normal);
		}
		Vector3 vector5 = flight.position - flight.origin;
		if (vector5.sqrMagnitude >= (flight.range - 0.0001f) * (flight.range - 0.0001f))
		{
			Vector3 normalized = vector5.normalized;
			velocity -= normalized * Mathf.Max(0f, Vector3.Dot(velocity, normalized));
			velocityRate -= normalized * Mathf.Max(0f, Vector3.Dot(velocityRate, normalized));
		}
		velocity = ClampVelocity(velocity, speedLimits);
		return result;
	}

	private static Vector3 InRange(DroneFlightNet flight, Vector3 point)
	{
		return flight.origin + Vector3.ClampMagnitude(point - flight.origin, flight.range);
	}

	public Vector3 Move(DroneComponent drone, DroneFlightNet flight, Vector3 displacement)
	{
		bool blocked;
		Vector3 normal;
		return SweepTo(drone, flight.position, InRange(flight, flight.position + displacement), out blocked, out normal);
	}

	private Vector3 SweepTo(DroneComponent drone, Vector3 start, Vector3 target, out bool blocked, out Vector3 normal)
	{
		Vector3 vector = target - start;
		float magnitude = vector.magnitude;
		normal = Vector3.zero;
		blocked = false;
		if (magnitude < 1E-06f)
		{
			return start;
		}
		Vector3 vector2 = vector / magnitude;
		ownHull = drone.Hull;
		sweepRadius = drone.CollisionRadius;
		sweepStart = start;
		sweepDelta = vector2 * (magnitude + 0.012f);
		sweepDirection = vector2;
		overlapNormal = Vector3.zero;
		blocked = sweep.TryHit(start, sweepDelta, drone.CollisionRadius, -1, obstacle, out var _, out var position, out normal);
		ownHull = null;
		if (!blocked)
		{
			return target;
		}
		if (normal == Vector3.zero)
		{
			normal = overlapNormal;
		}
		float num = Mathf.Clamp(Vector3.Distance(position, start) - 0.012f, 0f, magnitude);
		return start + vector2 * num;
	}
}
