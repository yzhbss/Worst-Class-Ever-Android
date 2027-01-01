using UnityEngine;

public class StudentCrawlComponent : UnitComponent
{
	private const float PostureInputCooldown = 0.1f;

	private float _nextPostureInputTime;

	private RoleData _roleData;

	private bool _canEnterCrawl;

	private CapsuleCollider _capsuleCollider;

	private float _standingColliderHeight;

	private Vector3 _standingColliderCenter;

	private bool _pendingStandCollider;

	private float _standRetryTime;

	private readonly PlayerStandUpSolver _standUpSolver = new PlayerStandUpSolver();

	public bool IsCrawling
	{
		get
		{
			if (_roleData != null)
			{
				return _roleData.NetData.IsCrawling;
			}
			return false;
		}
	}

	private bool ExerciseBlocksCrawl
	{
		get
		{
			StudentRadioExerciseComponent component = base.owner.GetComponent<StudentRadioExerciseComponent>();
			if (component == null || component.Timeline?.IsShowtime != true)
			{
				return base.owner.GetComponent<StudentRadioExercisePoseComponent>()?.IsPlayingTrick(RadioExerciseComponent.ClockTime) ?? false;
			}
			return true;
		}
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		_roleData = owner.GetData<RoleData>();
	}

	public bool CanEnterCrawl()
	{
		if (CanChangePosture())
		{
			return !ExerciseBlocksCrawl;
		}
		return false;
	}

	private bool CanChangePosture()
	{
		if (base.owner == null || !base.owner.isActived || !base.owner.IsStudent || base.owner.IsBeControlled())
		{
			return false;
		}
		InputComponent component = base.owner.GetComponent<InputComponent>();
		if (component != null && !component.IsControlLocked)
		{
			return IsLocomotionState(base.owner.CurState());
		}
		return false;
	}

	public void ToggleCrawl()
	{
		SetCrawlingFromInput(!IsCrawling);
	}

	public void SetCrawlingFromInput(bool crawling)
	{
		if (base.owner != null && base.owner.isLocalPlayer && !(Time.unscaledTime < _nextPostureInputTime))
		{
			bool isCrawling = IsCrawling;
			SetCrawling(crawling);
			if (IsCrawling != isCrawling && IsCrawling == crawling)
			{
				_nextPostureInputTime = Time.unscaledTime + 0.1f;
			}
		}
	}

	public void SetCrawling(bool crawling, bool checkStandUpSpace = true)
	{
		if (base.owner == null || !base.owner.isActived || (!base.owner.isLocalPlayer && !MonoSingletonT<NetManager>.Instance.IsHost()) || (crawling && !CanEnterCrawl()))
		{
			return;
		}
		if (!crawling && IsCrawling && CanEnterCrawl())
		{
			PlayerShrinkComponent component = base.owner.GetComponent<PlayerShrinkComponent>();
			if (component != null && !component.CanStandWhileSmall())
			{
				return;
			}
		}
		bool flag = checkStandUpSpace && !crawling && IsCrawling && CanEnterCrawl();
		Vector3 position = base.owner.Position;
		if (flag && !TryGetStandUpPosition(out position))
		{
			return;
		}
		StudentCrawlRequest_C2S studentCrawlRequest_C2S = new StudentCrawlRequest_C2S
		{
			unitUID = base.owner.UID,
			crawling = crawling,
			hasStandUpPosition = (flag && (position - base.owner.Position).sqrMagnitude > 1E-06f),
			standUpPosition = position
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnStudentCrawlRequest(null, studentCrawlRequest_C2S);
			return;
		}
		if (studentCrawlRequest_C2S.hasStandUpPosition)
		{
			base.owner.ApplyPlayerRelocation(position);
		}
		ApplyCrawling(crawling, smoothCameraTransition: true);
		if (flag)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.ForceSendTransformSync();
		}
		MonoSingletonT<RoomManager>.Instance.SendToServer(studentCrawlRequest_C2S);
	}

	public void ApplyServerCrawling(StudentCrawlResponse_S2C response)
	{
		bool flag = CanEnterCrawl();
		bool flag2 = response.crawling & flag;
		bool flag3 = (response.hasStandUpPosition && !flag2) & flag;
		if (flag3)
		{
			base.owner.ApplyPlayerRelocation(response.standUpPosition);
		}
		if (!base.owner.isLocalPlayer || IsCrawling != flag2 || flag3)
		{
			bool smoothCameraTransition = flag || (IsCrawling && !flag2 && CanChangePosture());
			ApplyCrawling(flag2, smoothCameraTransition);
			if (flag3)
			{
				base.owner.GetComponent<SyncTransformComponet>()?.ForceSendTransformSync();
			}
		}
	}

	public bool TryGetStandUpPosition(out Vector3 position)
	{
		position = base.owner.Position;
		if (base.owner.transform == null || _capsuleCollider == null || _capsuleCollider.direction != 1 || GameRoot.Inst == null || ConfigManager.PlayerSetting == null || _standingColliderHeight <= 0f)
		{
			return false;
		}
		_ = ConfigManager.PlayerSetting;
		Vector3 standingColliderCenter = _standingColliderCenter;
		standingColliderCenter.y = 0.1f;
		PlayerStandUpSolver.Capsule worldCapsule = GetWorldCapsule(_standingColliderHeight, _standingColliderCenter);
		PlayerStandUpSolver.Capsule worldCapsule2 = GetWorldCapsule(0.2f, standingColliderCenter);
		int num = LayerMask.NameToLayer("PlayerSelf");
		if (num < 0)
		{
			num = _capsuleCollider.gameObject.layer;
		}
		int num2 = 0;
		for (int i = 0; i < 32; i++)
		{
			if (!Physics.GetIgnoreLayerCollision(num, i))
			{
				num2 |= 1 << i;
			}
		}
		int mask = LayerMask.GetMask("Wall", "Door");
		PlayerStandUpSolver.Options options = new PlayerStandUpSolver.Options
		{
			searchRadius = ConfigManager.MovementSetting.crawlStandSearchRadius,
			sampleSpacing = ConfigManager.MovementSetting.crawlStandSampleSpacing,
			maxHeightDifference = ConfigManager.MovementSetting.crawlStandMaxHeightDifference,
			maxSlopeAngle = ConfigManager.MovementSetting.maxWalkableSlopeAngle,
			obstacleMask = (num2 | mask),
			partitionMask = mask
		};
		Physics.SyncTransforms();
		return _standUpSolver.TrySolve(Physics.defaultPhysicsScene, base.owner.transform.position, worldCapsule, worldCapsule2, base.owner.transform, options, out position);
	}

	private PlayerStandUpSolver.Capsule GetWorldCapsule(float height, Vector3 center)
	{
		Transform transform = _capsuleCollider.transform;
		Vector3 lossyScale = transform.lossyScale;
		float num = _capsuleCollider.radius * Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.z));
		float num2 = Mathf.Max(0f, height * Mathf.Abs(lossyScale.y) * 0.5f - num);
		Vector3 vector = transform.TransformPoint(center) - base.owner.transform.position;
		return new PlayerStandUpSolver.Capsule
		{
			top = vector + transform.up * num2,
			bottom = vector - transform.up * num2,
			radius = num
		};
	}

	public void ApplyCrawling(bool crawling, bool smoothCameraTransition = false)
	{
		if (_roleData != null)
		{
			bool flag = IsCrawling != crawling;
			if (flag)
			{
				base.owner.GetComponent<StudentExpressionComponent>()?.OnCrawlStateChanged(crawling);
			}
			_roleData.NetData.IsCrawling = crawling;
			ApplyColliderPosture(crawling);
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("IsCrouching", ESyncAnimType.Bool, crawling.ToString());
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("ResetSitStand");
			CameraComponent component = base.owner.GetComponent<CameraComponent>();
			if (!smoothCameraTransition)
			{
				component?.CancelPostureTransition();
			}
			component?.RefreshCameraPos(smoothCameraTransition);
			InputComponent component2 = base.owner.GetComponent<InputComponent>();
			if (!crawling)
			{
				component2?.CancelCrawlSpeedTransition();
			}
			if (flag && !crawling && base.owner.isLocalPlayer && CanChangePosture() && (smoothCameraTransition || ExerciseBlocksCrawl))
			{
				component2?.RestoreWalkSpeedImmediately();
			}
			else if ((flag & crawling & smoothCameraTransition) && base.owner.isLocalPlayer && CanEnterCrawl())
			{
				component2?.BeginCrawlSpeedTransition();
			}
			if (flag && base.owner.isLocalPlayer && base.owner.isActived)
			{
				MsgCenter.Broadcast(2018);
			}
		}
	}

	public void OnMainStateChanged(int state)
	{
		if (IsCrawling && !IsLocomotionState(state))
		{
			ApplyCrawling(crawling: false);
		}
		RefreshCrawlAvailability();
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (_pendingStandCollider && Time.unscaledTime >= _standRetryTime)
		{
			RefreshDeferredStanding();
		}
		RefreshCrawlAvailability();
	}

	internal bool TryStandForExercise()
	{
		if (IsCrawling)
		{
			Unit unit = base.owner;
			if (unit != null && unit.isLocalPlayer && base.owner.isActived && ExerciseBlocksCrawl)
			{
				SetCrawling(crawling: false, checkStandUpSpace: false);
				return true;
			}
		}
		return false;
	}

	private void RefreshCrawlAvailability()
	{
		if (base.owner != null && base.owner.isActived && base.owner.isLocalPlayer)
		{
			bool flag = CanEnterCrawl();
			if (_canEnterCrawl != flag)
			{
				_canEnterCrawl = flag;
				MsgCenter.Broadcast(2019);
			}
		}
	}

	private static bool IsLocomotionState(int state)
	{
		if (state != 0)
		{
			return state == 1;
		}
		return true;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		RestoreCollider();
		_capsuleCollider = obj.GetComponent<CapsuleCollider>();
		if (_capsuleCollider != null)
		{
			_standingColliderHeight = _capsuleCollider.height;
			_standingColliderCenter = _capsuleCollider.center;
		}
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("IsMoving", ESyncAnimType.Bool, (base.owner.CurState() == 1).ToString());
		if (!TryStandForExercise())
		{
			ApplyCrawling(IsCrawling && CanEnterCrawl());
		}
	}

	internal void RefreshDeferredStanding()
	{
		if (_pendingStandCollider)
		{
			ApplyColliderPosture(IsCrawling);
		}
	}

	private void ApplyColliderPosture(bool crawling, bool unbinding = false)
	{
		if (_capsuleCollider == null)
		{
			return;
		}
		if (!unbinding)
		{
			StudentBedComponent component = base.owner.GetComponent<StudentBedComponent>();
			if (component != null && component.ApplyBedCapsule())
			{
				_pendingStandCollider = false;
				return;
			}
		}
		int pendingStandCollider;
		if (!unbinding && !crawling && base.owner.isActived && _capsuleCollider.height < _standingColliderHeight)
		{
			PlayerShrinkComponent component2 = base.owner.GetComponent<PlayerShrinkComponent>();
			pendingStandCollider = ((component2 != null && !component2.CanStandWhileSmall()) ? 1 : 0);
		}
		else
		{
			pendingStandCollider = 0;
		}
		_pendingStandCollider = (byte)pendingStandCollider != 0;
		if (_pendingStandCollider)
		{
			_standRetryTime = Time.unscaledTime + 0.2f;
			return;
		}
		Vector3 standingColliderCenter = _standingColliderCenter;
		if (crawling)
		{
			standingColliderCenter.y = 0.1f;
		}
		_capsuleCollider.height = (crawling ? 0.2f : _standingColliderHeight);
		_capsuleCollider.center = standingColliderCenter;
	}

	private void RestoreCollider()
	{
		_nextPostureInputTime = 0f;
		_standUpSolver.Clear();
		ApplyColliderPosture(crawling: false, unbinding: true);
		_pendingStandCollider = false;
		_capsuleCollider = null;
		_standingColliderHeight = 0f;
		_standingColliderCenter = Vector3.zero;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		RestoreCollider();
	}

	public override void OnResetData()
	{
		base.OnResetData();
		_nextPostureInputTime = 0f;
		if (IsCrawling)
		{
			SetCrawling(crawling: false, checkStandUpSpace: false);
		}
		ApplyCrawling(crawling: false);
	}

	public override void OnPassive()
	{
		base.OnPassive();
		_nextPostureInputTime = 0f;
		ApplyCrawling(crawling: false);
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		RestoreCollider();
		_roleData = null;
		_canEnterCrawl = false;
		base.owner = null;
	}
}
