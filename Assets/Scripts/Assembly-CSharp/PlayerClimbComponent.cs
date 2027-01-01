using UnityEngine;

public sealed class PlayerClimbComponent : UnitComponent
{
	private const float Skin = 0.035f;

	private readonly PlayerStepUpSolver _clearance = new PlayerStepUpSolver();

	private MountainStaminaComponent _stamina;

	private CameraComponent _camera;

	private ClimbableSurface _surface;

	private Vector3 _wallNormal;

	private Vector3 _liftTarget;

	private Vector3 _standTarget;

	private Collider _topCollider;

	private bool _gripHeld;

	private bool _mantling;

	private bool _lifting;

	public bool IsClimbing { get; private set; }

	public override void OnActive()
	{
		base.OnActive();
		_stamina = base.owner.GetComponent<MountainStaminaComponent>();
		_camera = base.owner.GetComponent<CameraComponent>();
	}

	internal void HandleJump(eClickType phase)
	{
		switch (phase)
		{
		case eClickType.Release:
			ReleaseGrip();
			break;
		case eClickType.Down:
			if (CanControlBody())
			{
				_gripHeld = true;
			}
			break;
		}
	}

	private bool CanControlBody()
	{
		if (!base.IsActive || base.owner == null || !base.owner.isLocalPlayer || !MonoSingletonT<InputManager>.Instance.CanUseItemInput || MonoSingletonT<InputManager>.Instance.FrozedMove || base.owner.IsDead || base.owner.IsStun || base.owner.BodyActionsBlocked)
		{
			return false;
		}
		int num = base.owner.CurState();
		if (num == 0 || num == 1)
		{
			StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
			if (component == null || !component.IsCrawling)
			{
				StudentItemUseComponent component2 = base.owner.GetComponent<StudentItemUseComponent>();
				if (component2 == null)
				{
					return true;
				}
				return !component2.IsSweeping;
			}
		}
		return false;
	}

	internal void RecoverOnGround(float dt)
	{
		if (!IsClimbing && CanControlBody())
		{
			_stamina?.RecoverOnGround(dt);
		}
	}

	internal bool TickMovement(InputComponent input, Rigidbody body, float dt)
	{
		if (!_gripHeld || dt <= 0f)
		{
			return false;
		}
		if (!CanControlBody() || !MonoSingletonT<InputManager>.Instance.ReadActionButton("Jump"))
		{
			ReleaseGrip();
			return false;
		}
		return MoveOnWall(input, body, input.inputDir, dt);
	}

	private bool MoveOnWall(InputComponent input, Rigidbody body, Vector3 move, float dt)
	{
		if (input.capCollider == null || !input.capCollider.enabled || input.capCollider.isTrigger || _stamina == null || !input.TryGetCapsuleWorld(out var point, out var point2, out var radius, out var _) || (IsClimbing && (_surface == null || !_surface.isActiveAndEnabled)))
		{
			ReleaseGrip();
			return false;
		}
		PhysicsScene physicsScene = body.gameObject.scene.GetPhysicsScene();
		int cameraObstacleMask = input.CameraObstacleMask;
		if (!IsClimbing && !_stamina.CanGrip)
		{
			ReleaseGrip();
			return false;
		}
		if (_mantling)
		{
			if (!_stamina.SpendGrip(dt, moving: true) || !AdvanceMantle(physicsScene, body, point, point2, radius, cameraObstacleMask, dt))
			{
				ReleaseGrip();
				return false;
			}
			return true;
		}
		Vector3 vector = (IsClimbing ? (-_wallNormal) : ((_camera != null) ? _camera.TransformInputToCameraSpace(Vector3.forward) : body.transform.forward));
		vector = Vector3.ProjectOnPlane(vector, Vector3.up).normalized;
		Vector3 vector2 = point2 - Vector3.up * radius;
		float num = point.y - vector2.y + radius;
		Vector3 origin = vector2 + Vector3.up * (num * 0.65f);
		float reach = radius + Mathf.Clamp(num * 0.32f, 0.12f, 0.5f);
		if (!FindWall(physicsScene, body.transform, origin, vector, reach, cameraObstacleMask, out var hit) && !FindWall(physicsScene, body.transform, vector2 + Vector3.up * (num * 0.3f), vector, reach, cameraObstacleMask, out hit))
		{
			if (IsClimbing)
			{
				ReleaseGrip();
			}
			return false;
		}
		_surface = hit.collider.GetComponentInParent<ClimbableSurface>();
		_wallNormal = hit.normal;
		IsClimbing = true;
		if (!_stamina.SpendGrip(dt, move.sqrMagnitude > 0.01f))
		{
			ReleaseGrip();
			return false;
		}
		if (move.z > 0.1f && TryBeginMantle(physicsScene, body, point, point2, vector2, radius, num, hit, cameraObstacleMask))
		{
			if (AdvanceMantle(physicsScene, body, point, point2, radius, cameraObstacleMask, dt))
			{
				return true;
			}
			ReleaseGrip();
			return false;
		}
		Vector3 normalized = Vector3.ProjectOnPlane(Vector3.up, _wallNormal).normalized;
		Vector3 normalized2 = Vector3.Cross(normalized, -_wallNormal).normalized;
		Vector3 vector3 = (normalized * move.z + normalized2 * move.x) * _surface.climbSpeed;
		float num2 = Vector3.Dot(_wallNormal, -vector * hit.distance);
		float num3 = Mathf.Clamp((radius + 0.035f - num2) * 8f, 0f - _surface.climbSpeed, _surface.climbSpeed);
		Drive(body, vector3 + _wallNormal * num3);
		return true;
	}

	private static bool FindWall(PhysicsScene scene, Transform player, Vector3 origin, Vector3 facing, float reach, int mask, out RaycastHit hit)
	{
		if (!PlayerMovementProbe.TryCast(scene, origin, facing, out hit, reach, mask, 0f, player) || Mathf.Abs(hit.normal.y) >= 0.6f || Vector3.Dot(hit.normal, -facing) < 0.35f)
		{
			return false;
		}
		ClimbableSurface componentInParent = hit.collider.GetComponentInParent<ClimbableSurface>();
		if (componentInParent != null && componentInParent.isActiveAndEnabled)
		{
			return hit.rigidbody == null;
		}
		return false;
	}

	private bool TryBeginMantle(PhysicsScene scene, Rigidbody body, Vector3 top, Vector3 bottom, Vector3 foot, float radius, float height, RaycastHit wall, int mask)
	{
		Vector3 normalized = Vector3.ProjectOnPlane(-wall.normal, Vector3.up).normalized;
		float num = Vector3.Dot(wall.point - foot, normalized) + radius + 0.07f;
		Vector3 vector = normalized * num;
		float num2 = height * 0.72f;
		Vector3 origin = foot + vector + Vector3.up * (num2 + 0.035f);
		if (!PlayerMovementProbe.TryCast(scene, origin, Vector3.down, out var hit, num2 + 0.07f, mask, 0f, body.transform) || Vector3.Angle(hit.normal, Vector3.up) > ConfigManager.MovementSetting.maxWalkableSlopeAngle || hit.collider.GetComponentInParent<ClimbableSurface>() != _surface)
		{
			return false;
		}
		float num3 = hit.point.y - foot.y;
		if (num3 < -0.035f || num3 > num2)
		{
			return false;
		}
		Vector3 vector2 = Vector3.up * (num3 + 0.07f);
		if (!_clearance.HasClearPath(scene, top, bottom, radius, vector2, body.transform, mask) || !_clearance.HasClearPath(scene, top + vector2, bottom + vector2, radius, vector, body.transform, mask))
		{
			return false;
		}
		_topCollider = hit.collider;
		_liftTarget = body.position + vector2;
		_standTarget = _liftTarget + vector;
		_lifting = true;
		_mantling = true;
		return true;
	}

	private bool AdvanceMantle(PhysicsScene scene, Rigidbody body, Vector3 top, Vector3 bottom, float radius, int mask, float dt)
	{
		if (_topCollider == null || !_topCollider.enabled || !_topCollider.gameObject.activeInHierarchy)
		{
			return false;
		}
		Vector3 vector = (_lifting ? _liftTarget : _standTarget) - body.position;
		if (vector.sqrMagnitude < 0.0001f)
		{
			if (!_lifting)
			{
				body.velocity = Vector3.zero;
				return false;
			}
			_lifting = false;
			vector = _standTarget - body.position;
		}
		Vector3 vector2 = Vector3.ClampMagnitude(vector, _surface.climbSpeed * dt);
		if (!_clearance.HasClearPath(scene, top, bottom, radius, vector2, body.transform, mask))
		{
			return false;
		}
		Drive(body, vector2 / dt);
		return true;
	}

	private static void Drive(Rigidbody body, Vector3 velocity)
	{
		body.velocity = velocity;
		if (body.useGravity)
		{
			body.AddForce(-Physics.gravity, ForceMode.Acceleration);
		}
	}

	internal void ReleaseGrip()
	{
		_gripHeld = false;
		IsClimbing = false;
		_mantling = false;
		_lifting = false;
		_surface = null;
		_topCollider = null;
		_wallNormal = Vector3.zero;
		_liftTarget = Vector3.zero;
		_standTarget = Vector3.zero;
	}

	public override void OnResetData()
	{
		ReleaseGrip();
		base.OnResetData();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ReleaseGrip();
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		ReleaseGrip();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		ReleaseGrip();
		_stamina = null;
		_camera = null;
		base.owner = null;
		base.OnRecycle();
	}
}
