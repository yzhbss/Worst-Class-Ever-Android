using System.Collections.Generic;
using UnityEngine;

public class ForceComponent : UnitComponent
{
	public Rigidbody rigidBody;

	public float originDrag;

	public float originAngularDrag;

	public bool isFanControlled;

	private float forceDuration;

	private Vector3 tempForce;

	private ForceMode tempForceMode;

	private Vector3 tempMovement;

	private bool originGrav = true;

	private float _originMass;

	private bool _originKinematic;

	private ulong ignoredThrowerUID;

	private float throwerCollisionIgnoreRemaining;

	private readonly List<(Collider item, Collider player)> ignoredThrowCollisions = new List<(Collider, Collider)>();

	private static float ThrowerCollisionIgnoreDuration => ConfigManager.GameSetting.ThrowIgnoreThrowerCollisionDuration;

	public Vector3 Velocity => GetVelocity();

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (!(throwerCollisionIgnoreRemaining > 0f))
			{
				return forceDuration > 0f;
			}
			return true;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		RestoreThrowerCollisions();
		RegisterAction();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		RestoreThrowerCollisions();
		UnregisterAction();
	}

	private void RegisterAction()
	{
	}

	private void UnregisterAction()
	{
	}

	private void OnNewSceneStart(ESceneID sceneID)
	{
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		RestoreThrowerCollisions();
		rigidBody = obj.GetComponent<Rigidbody>();
		if (!(rigidBody == null))
		{
			if (base.owner.isPlayer)
			{
				rigidBody.constraints |= RigidbodyConstraints.FreezeRotationX;
				rigidBody.constraints |= RigidbodyConstraints.FreezeRotationZ;
			}
			originDrag = rigidBody.drag;
			originAngularDrag = rigidBody.angularDrag;
			if (base.owner.isPlayer)
			{
				SetKinematic(!base.owner.isLocalPlayer);
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreThrowerCollisions();
		base.OnDisBindObj(obj);
	}

	public void IgnoreThrowerCollisions(Unit thrower)
	{
		if (thrower == null || thrower == base.owner || thrower.transform == null || base.owner.transform == null || ignoredThrowerUID == thrower.UID)
		{
			return;
		}
		RestoreThrowerCollisions();
		ignoredThrowerUID = thrower.UID;
		throwerCollisionIgnoreRemaining = ThrowerCollisionIgnoreDuration;
		Collider[] componentsInChildren = base.owner.transform.GetComponentsInChildren<Collider>(includeInactive: true);
		Collider[] componentsInChildren2 = thrower.transform.GetComponentsInChildren<Collider>(includeInactive: true);
		Collider[] array = componentsInChildren;
		foreach (Collider collider in array)
		{
			Collider[] array2 = componentsInChildren2;
			foreach (Collider collider2 in array2)
			{
				if (!collider2.transform.IsChildOf(base.owner.transform) && !Physics.GetIgnoreCollision(collider, collider2))
				{
					Physics.IgnoreCollision(collider, collider2, ignore: true);
					ignoredThrowCollisions.Add((collider, collider2));
				}
			}
		}
	}

	public bool IsIgnoringThrower(ulong uid)
	{
		if (uid != 0L && ignoredThrowerUID == uid)
		{
			return throwerCollisionIgnoreRemaining > 0f;
		}
		return false;
	}

	public void RestoreThrowerCollisions(bool clearThrower = true)
	{
		foreach (var ignoredThrowCollision in ignoredThrowCollisions)
		{
			if (ignoredThrowCollision.item != null && ignoredThrowCollision.player != null)
			{
				Physics.IgnoreCollision(ignoredThrowCollision.item, ignoredThrowCollision.player, ignore: false);
			}
		}
		ignoredThrowCollisions.Clear();
		throwerCollisionIgnoreRemaining = 0f;
		if (clearThrower)
		{
			ignoredThrowerUID = 0uL;
		}
	}

	public void SetVelocity(Vector3 velocity, bool includeY = true)
	{
		if (!(rigidBody == null) && !rigidBody.isKinematic)
		{
			if (includeY)
			{
				rigidBody.velocity = velocity;
			}
			else
			{
				rigidBody.velocity = new Vector3(velocity.x, rigidBody.velocity.y, velocity.z);
			}
		}
	}

	public void AddForce(Vector3 force, ForceMode forcemode)
	{
		if (!(rigidBody == null))
		{
			rigidBody.AddForce(force, forcemode);
			if (rigidBody.velocity.magnitude > ConfigManager.GameSetting.ThrowMaxSpeed)
			{
				rigidBody.velocity = rigidBody.velocity.normalized * ConfigManager.GameSetting.ThrowMaxSpeed;
			}
		}
	}

	public void AddForceAtPosition(Vector3 force, Vector3 forcePoint, ForceMode forceMode)
	{
		if (!(rigidBody == null))
		{
			rigidBody.AddForceAtPosition(force, forcePoint, forceMode);
		}
	}

	public Vector3 GetVelocity()
	{
		if (rigidBody == null)
		{
			return Vector3.zero;
		}
		return rigidBody.velocity;
	}

	public void AddDurationForce(Vector3 force, ForceMode forceMode, float duration)
	{
		forceDuration = duration;
		tempForce = force;
		tempForceMode = forceMode;
		tempMovement = Vector3.zero;
	}

	public void SetMovementDuration(Vector3 movement, float duration)
	{
		forceDuration = duration;
		tempMovement = movement;
		tempForce = Vector3.zero;
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (throwerCollisionIgnoreRemaining > 0f)
		{
			throwerCollisionIgnoreRemaining -= iDt;
			if (throwerCollisionIgnoreRemaining <= 0f)
			{
				RestoreThrowerCollisions(clearThrower: false);
			}
		}
		if (forceDuration > 0f)
		{
			forceDuration -= iDt;
			if (tempForce != Vector3.zero)
			{
				AddForce(tempForce, tempForceMode);
			}
		}
	}

	public void SetKinematic(bool isKinematic)
	{
		if (!(rigidBody == null))
		{
			rigidBody.isKinematic = isKinematic;
			if (!isKinematic)
			{
				base.owner.MarkStudyItemPhysicsChanged();
			}
		}
	}

	public void SetUseGravity(bool useGravity)
	{
		if (!(rigidBody == null))
		{
			rigidBody.useGravity = useGravity;
		}
	}
}
