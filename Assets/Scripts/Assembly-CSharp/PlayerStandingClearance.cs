using System;
using UnityEngine;

internal sealed class PlayerStandingClearance
{
	private const float ContactTolerance = 0.002f;

	private const float RestoreRadius = 1f;

	private static readonly int CharacterLayers = LayerMask.GetMask("Player", "PlayerSelf", "HitBox", "HitBox_Self");

	private static readonly int PartitionLayers = LayerMask.GetMask("Wall", "Door");

	private readonly CapsuleCollider capsule;

	private readonly Vector3 standingCenter;

	private readonly int collisionLayer;

	private Collider[] overlaps;

	private PlayerStandUpSolver nearbySolver;

	private int samplePass;

	internal float Height { get; }

	internal void ResetSearch()
	{
		samplePass = 0;
	}

	internal PlayerStandingClearance(CapsuleCollider capsule, int collisionLayer)
	{
		this.capsule = capsule;
		this.collisionLayer = ((collisionLayer >= 0) ? collisionLayer : capsule.gameObject.layer);
		standingCenter = capsule.center;
		Height = capsule.height;
	}

	internal bool TryFit(float scaleRatio, Transform ignoredMount)
	{
		if (this.capsule == null)
		{
			return false;
		}
		Transform transform = this.capsule.transform;
		PhysicsScene physicsScene = transform.gameObject.scene.GetPhysicsScene();
		if (!physicsScene.IsValid())
		{
			return false;
		}
		Physics.SyncTransforms();
		PlayerStandUpSolver.Capsule capsule = Shape(scaleRatio, Height, standingCenter);
		float radius = Mathf.Max(0.001f, capsule.radius - 0.002f);
		if (overlaps == null)
		{
			overlaps = new Collider[16];
		}
		int num;
		while ((num = physicsScene.OverlapCapsule(transform.position + capsule.bottom, transform.position + capsule.top, radius, overlaps, -1, QueryTriggerInteraction.Ignore)) == overlaps.Length)
		{
			if (overlaps.Length >= 256)
			{
				return false;
			}
			Array.Resize(ref overlaps, overlaps.Length * 2);
		}
		for (int i = 0; i < num; i++)
		{
			Collider collider = overlaps[i];
			if (!PlayerMovementProbe.Ignored(collider, transform) && (!(ignoredMount != null) || !collider.transform.IsChildOf(ignoredMount)) && !Physics.GetIgnoreLayerCollision(collisionLayer, collider.gameObject.layer) && !Physics.GetIgnoreCollision(this.capsule, collider))
			{
				return false;
			}
		}
		return true;
	}

	internal bool TryNearby(float scaleRatio, Transform ignoredMount, out Vector3 position)
	{
		position = default;
		if (capsule == null)
		{
			return false;
		}
		Transform transform = capsule.transform;
		PhysicsScene physicsScene = transform.gameObject.scene.GetPhysicsScene();
		if (!physicsScene.IsValid())
		{
			return false;
		}
		Physics.SyncTransforms();
		PlayerStandUpSolver.Capsule standing = Shape(scaleRatio, Height, standingCenter);
		PlayerStandUpSolver.Capsule moving = Shape(1f, capsule.height, capsule.center);
		int num = 0;
		for (int i = 0; i < 32; i++)
		{
			if (!Physics.GetIgnoreLayerCollision(collisionLayer, i))
			{
				num |= 1 << i;
			}
		}
		PlayerStandUpSolver.Options options = new PlayerStandUpSolver.Options
		{
			searchRadius = 1f,
			sampleSpacing = 0.1f,
			maxHeightDifference = Mathf.Clamp(ConfigManager.MovementSetting.maxStepHeight, 0.02f, 0.4f),
			maxSlopeAngle = ConfigManager.MovementSetting.maxWalkableSlopeAngle,
			obstacleMask = num,
			partitionMask = (num | PartitionLayers),
			groundMask = (num & ~CharacterLayers),
			contactTolerance = 0.002f,
			body = capsule,
			ignoredMount = ignoredMount,
			allowStep = true
		};
		if (nearbySolver == null)
		{
			nearbySolver = new PlayerStandUpSolver();
		}
		if (!nearbySolver.TryFindNearby(physicsScene, transform.position, standing, moving, transform, options, out position, includeCardinalDirections: true, samplePass))
		{
			samplePass = (samplePass + 1) % 256;
			return false;
		}
		return true;
	}

	private PlayerStandUpSolver.Capsule Shape(float scaleRatio, float height, Vector3 localCenter)
	{
		Transform transform = capsule.transform;
		Vector3 vector = transform.lossyScale * scaleRatio;
		int direction = capsule.direction;
		float num = capsule.radius * Mathf.Max(Mathf.Abs(vector[(direction + 1) % 3]), Mathf.Abs(vector[(direction + 2) % 3]));
		Vector3 vector2 = transform.TransformVector(localCenter) * scaleRatio;
		Vector3 vector3 = direction switch
		{
			0 => transform.right, 
			1 => transform.up, 
			_ => transform.forward, 
		} * Mathf.Max(0f, height * Mathf.Abs(vector[direction]) * 0.5f - num);
		return new PlayerStandUpSolver.Capsule
		{
			top = vector2 + vector3,
			bottom = vector2 - vector3,
			radius = num
		};
	}
}
