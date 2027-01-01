using System.Threading;
using Cinemachine;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class InputComponent : UnitComponent
{
	public struct GroundHitResult
	{
		public bool hitGround;

		public bool isWalkable;

		public bool isRaycastFallback;

		public Collider collider;

		public Vector3 point;

		public Vector3 normal;

		public Vector3 surfaceNormal;

		public float groundDistance;

		public float raycastDistance;

		public bool isWalkableGround
		{
			get
			{
				if (hitGround)
				{
					return isWalkable;
				}
				return false;
			}
		}

		public float effectiveDistance
		{
			get
			{
				if (!isRaycastFallback)
				{
					return groundDistance;
				}
				return raycastDistance;
			}
		}
	}

	private LocomotionComponent locomotionComp;

	private ForceComponent forceComp;

	private AnimationComponent animComp;

	private PlayerSpeedBoostComponent speedBoost;

	private PlayerClimbComponent _climb;

	private Vector3 _rawInputDir;

	public Vector3 mouseDir;

	private IFsmComponent fsmComp;

	private Transform nodeY;

	private Transform nodeX;

	private Vector3 ownerScreenPivot;

	public CharacterObject character;

	public float speedFac = 1f;

	public float jumpForceFac = 1f;

	private Cinemachine3rdPersonFollow _cmThirdPersonFollow;

	public CapsuleCollider capCollider;

	private Vector3 _currentMoveDirection;

	private const float CrawlSpeedTransitionDuration = 0.2f;

	private float _crawlSpeedTransitionElapsed = 0.2f;

	private float _crawlEntrySpeed;

	private bool _restoreWalkSpeedImmediately;

	private const float JUMP_GROUND_CONSTRAINT_PAUSE = 0.1f;

	private const float LEDGE_FALL_ACCELERATION_DELAY = 0.12f;

	private const float CLIMB_FORWARD_CHECK_DISTANCE = 0.8f;

	private const float CLIMB_UPWARD_CHECK_DISTANCE = 0.8f;

	private const float CLIMB_COOLDOWN = 0.5f;

	private const float groundSnapMinDistance = 0.005f;

	private const float groundSnapMaxDistance = 0.03f;

	private const float groundSnapTargetDistance = 0.01f;

	private const float groundProbeSkin = 0.02f;

	private const float footstepSoundInterval = 0.2f;

	private const float footstepSoundSize = 1.5f;

	private const float footstepSoundDecaySpeed = 4f;

	private const float footstepSoundMinPlanarSpeed = 0.1f;

	private const float SLIDE_COOLDOWN = 0.5f;

	private GroundHitResult _currentGround;

	private bool _isConstrainedToGround = true;

	private bool _wasConstrainedToGround = true;

	private float _groundConstraintPauseTimer;

	private float _fallAccelerationDelayTimer;

	private int _groundProbeMask;

	private int _obstacleProbeMask;

	public bool inJump;

	public bool isRunning;

	private SprintVisualFeedback _sprintVisual;

	private bool blockOneFrame;

	private bool controlLocked;

	private CancellationTokenSource mExpressionOpenCancellation;

	private bool mExpressionNeedsRelease;

	private int mExpressionReleasedFrames;

	private bool _crawlExitJumpConsumed;

	private bool mRadioExerciseJumpConsumed;

	private bool mRadioExerciseJumpReleased;

	private bool reverseDirInput;

	private float _climbCooldownTimer;

	private RaycastHit _pendingClimbHit;

	private bool _hasPendingClimbHit;

	private float _extinguishedFac = 1f;

	public Collider armCollider;

	private Vector3 castOrigin;

	private readonly PlayerStepUpSolver _stepUpSolver = new PlayerStepUpSolver();

	private PlayerStepUpSolver.Traversal _stepUpTraversal;

	private bool _stepUpCrawling;

	private float bodySizeFactor = 1f;

	private readonly PlayerObstacleSlideSolver _wallSlideSolver = new PlayerObstacleSlideSolver();

	private bool _steppedUpThisFixedUpdate;

	private bool _groundMovementProducedUpwardVelocity;

	private float _slideCooldownTimer;

	private float _footstepSoundTimer;

	private float _airPlanarSpeedLimit;

	public Vector3 inputDir
	{
		get
		{
			return Vector3.ClampMagnitude(_rawInputDir, 1f);
		}
		private set
		{
			_rawInputDir = value;
		}
	}

	public float CurrentMoveSpeed => GetCurrentMoveSpeed();

	public float BaseMoveSpeed
	{
		get
		{
			if (base.owner.IsTeacher)
			{
				return SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.TeacherSpeed);
			}
			return SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.StudentSpeed);
		}
	}

	public Camera camera => MonoSingletonT<SceneManager>.Instance.CameraCtr?.MainCamera;

	public GroundHitResult CurrentGround => _currentGround;

	public int CameraObstacleMask => _obstacleProbeMask;

	public bool IsControlLocked => controlLocked;

	public bool IsConstrainedToGround
	{
		get
		{
			if (_isConstrainedToGround)
			{
				return _groundConstraintPauseTimer <= 0f;
			}
			return false;
		}
	}

	public RaycastHit ClimbingWallHit => _pendingClimbHit;

	public bool IsActivelySprinting
	{
		get
		{
			if (!base.owner.isLocalPlayer)
			{
				return false;
			}
			UpdateSprintState();
			Vector3 vector = ((forceComp != null) ? forceComp.Velocity : Vector3.zero);
			vector.y = 0f;
			float visualMinSpeed = ConfigManager.SprintSetting.visualMinSpeed;
			if (isRunning && inputDir.sqrMagnitude > 0.001f)
			{
				return vector.sqrMagnitude > visualMinSpeed * visualMinSpeed;
			}
			return false;
		}
	}

	private BusStudentSlopeSetting BusSlopeSetting
	{
		get
		{
			if (base.owner == null || !base.owner.isLocalPlayer || base.owner.UnitSubType != EUnitSubType.Student || base.owner.LastArrivedFloor != 11)
			{
				return null;
			}
			return ConfigManager.BusStudentSlopeSetting;
		}
	}

	private float MaxWalkableSlopeAngle
	{
		get
		{
			BusStudentSlopeSetting busSlopeSetting = BusSlopeSetting;
			if ((object)busSlopeSetting == null)
			{
				return ConfigManager.MovementSetting.maxWalkableSlopeAngle;
			}
			return Mathf.Clamp(busSlopeSetting.maxWalkableSlopeAngle, 0f, 89.99f);
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
		bodySizeFactor = 1f;
		speedBoost = base.owner.GetComponent<PlayerSpeedBoostComponent>();
		_climb = base.owner.GetComponent<PlayerClimbComponent>();
		locomotionComp = base.owner.GetComponent<LocomotionComponent>();
		forceComp = base.owner.GetComponent<ForceComponent>();
		fsmComp = base.owner.GetComponent<IFsmComponent>();
		animComp = base.owner.GetComponent<AnimationComponent>();
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
			MsgCenter.Register<eCmdType, float>(150, GetAxisInput);
			MonoSingletonT<InputManager>.Instance.UseInputSuspended += OnMovementInputSuspended;
		}
		_groundProbeMask = LayerMask.GetMask("Ground", "Obstacle", "Interaction", "Default", "Water", "key", "Roof", "NoClimbObstacle", "Wall", "Door");
		_obstacleProbeMask = _groundProbeMask;
		_isConstrainedToGround = true;
		_groundConstraintPauseTimer = 0f;
		_fallAccelerationDelayTimer = 0f;
		_currentGround = default;
		_climbCooldownTimer = 0f;
		_hasPendingClimbHit = false;
		_steppedUpThisFixedUpdate = false;
		_groundMovementProducedUpwardVelocity = false;
		controlLocked = false;
		mExpressionNeedsRelease = false;
		mExpressionReleasedFrames = 0;
		_crawlExitJumpConsumed = false;
		mRadioExerciseJumpConsumed = false;
		mRadioExerciseJumpReleased = false;
		_airPlanarSpeedLimit = BaseMoveSpeed;
		isRunning = false;
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (mExpressionOpenCancellation != null && (controlLocked || !Application.isFocused || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput || base.owner == null || !base.owner.isLocalPlayer || base.owner.UnitSubType != EUnitSubType.Student || base.owner.IsDead))
		{
			CancelExpressionWheel();
		}
		UpdateExpressionKeyRelease();
		if (mRadioExerciseJumpConsumed && Application.isFocused && !MonoSingletonT<InputManager>.Instance.RadioExerciseJumpHeld)
		{
			mRadioExerciseJumpReleased = true;
		}
		UpdateSprintState();
		if (base.owner.isLocalPlayer && _sprintVisual == null && base.owner.transform != null)
		{
			GameObject gameObject = new GameObject("Sprint Visual Feedback");
			gameObject.transform.SetParent(base.owner.transform, worldPositionStays: false);
			_sprintVisual = gameObject.AddComponent<SprintVisualFeedback>();
		}
		if (_sprintVisual != null)
		{
			_sprintVisual.Initialize(base.owner, this);
		}
	}

	private void UpdateSprintState()
	{
		if (base.owner.isLocalPlayer)
		{
			isRunning = base.owner.GetComponent<TeacherSprintComponent>()?.CanSprint ?? false;
		}
	}

	public override void OnPassive()
	{
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended -= OnMovementInputSuspended;
		}
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
		speedBoost = null;
		_climb = null;
		CloseExpressionWindow(confirmSelection: false);
		mExpressionNeedsRelease = false;
		mExpressionReleasedFrames = 0;
		isRunning = false;
		if (_sprintVisual != null)
		{
			_sprintVisual.enabled = false;
			Object.Destroy(_sprintVisual.gameObject);
			_sprintVisual = null;
		}
		if (base.owner != null && base.owner.isLocalPlayer)
		{
			SingletonT<SettingManager>.Instance.SetMicroActive(pressed: false);
		}
		SetControlLocked(locked: false);
		MsgCenter.UnRegister(100, this);
		MsgCenter.UnRegister(150, this);
		base.OnPassive();
	}

	private void OnNewSceneStart(ESceneID sceneID)
	{
		_stepUpTraversal = default;
		inputDir = Vector3.zero;
		_currentGround = default;
		_isConstrainedToGround = true;
		_groundConstraintPauseTimer = 0f;
		_fallAccelerationDelayTimer = 0f;
		_climbCooldownTimer = 0f;
		_hasPendingClimbHit = false;
		_steppedUpThisFixedUpdate = false;
		_groundMovementProducedUpwardVelocity = false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
		character = obj.GetComponent<CharacterObject>();
		capCollider = obj.GetComponent<CapsuleCollider>();
		_currentGround = default;
		_isConstrainedToGround = true;
		_groundConstraintPauseTimer = 0f;
		_fallAccelerationDelayTimer = 0f;
		_climbCooldownTimer = 0f;
		_hasPendingClimbHit = false;
		_steppedUpThisFixedUpdate = false;
		_groundMovementProducedUpwardVelocity = false;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		_stepUpTraversal = default;
		_stepUpCrawling = false;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (base.owner == null || !base.owner.isLocalPlayer || base.owner.transform == null)
		{
			_stepUpTraversal = default;
			return;
		}
		if (character == null)
		{
			_stepUpTraversal = default;
			return;
		}
		if (controlLocked)
		{
			ResetMoveDirection();
			return;
		}
		RestoreMovementCollision();
		if (forceComp?.rigidBody == null || forceComp.rigidBody.isKinematic)
		{
			_stepUpTraversal = default;
			_climb?.ReleaseGrip();
			return;
		}
		PlayerClimbComponent climb = _climb;
		if (climb != null && climb.TickMovement(this, forceComp.rigidBody, iDt))
		{
			PauseGroundConstraint(0f);
			_currentGround = default;
			_groundMovementProducedUpwardVelocity = false;
			inJump = false;
			return;
		}
		bool isConstrainedToGround = IsConstrainedToGround;
		if (_groundConstraintPauseTimer > 0f)
		{
			_groundConstraintPauseTimer = Mathf.Max(0f, _groundConstraintPauseTimer - iDt);
		}
		if (_fallAccelerationDelayTimer > 0f)
		{
			_fallAccelerationDelayTimer = Mathf.Max(0f, _fallAccelerationDelayTimer - iDt);
		}
		if (_climbCooldownTimer > 0f)
		{
			_climbCooldownTimer = Mathf.Max(0f, _climbCooldownTimer - iDt);
		}
		if (_slideCooldownTimer > 0f)
		{
			_slideCooldownTimer = Mathf.Max(0f, _slideCooldownTimer - iDt);
		}
		FindGround(out _currentGround);
		_steppedUpThisFixedUpdate = false;
		if (TryStepUp(iDt, isConstrainedToGround))
		{
			CancelCrawlSpeedTransition();
			_climb?.RecoverOnGround(iDt);
			return;
		}
		if (inJump && _currentGround.isWalkable)
		{
			inJump = false;
		}
		if (_groundConstraintPauseTimer <= 0f && forceComp.rigidBody.velocity.y <= 0.01f && _currentGround.isWalkableGround)
		{
			_isConstrainedToGround = true;
			_fallAccelerationDelayTimer = 0f;
		}
		else if (_groundConstraintPauseTimer <= 0f && !_currentGround.isWalkableGround)
		{
			_isConstrainedToGround = false;
			if (isConstrainedToGround)
			{
				_fallAccelerationDelayTimer = 0.12f;
			}
		}
		ClearGroundedUpwardVelocityOnGroundLoss(isConstrainedToGround);
		if (IsConstrainedToGround && _currentGround.isWalkableGround)
		{
			SnapToGround(ref _currentGround, iDt);
			_climb?.RecoverOnGround(iDt);
		}
		ApplyMovementVelocity(iDt);
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (base.owner.isLocalPlayer)
		{
			if (blockOneFrame)
			{
				blockOneFrame = false;
			}
			_wasConstrainedToGround = _isConstrainedToGround;
		}
	}

	public void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		int num;
		if (cmdType == eCmdType.Jump && mRadioExerciseJumpConsumed)
		{
			if (clickType == eClickType.Down)
			{
				num = (mRadioExerciseJumpReleased ? 1 : 0);
				if (num != 0)
				{
					goto IL_0033;
				}
			}
			else
			{
				num = 0;
			}
			if (clickType == eClickType.Release && Application.isFocused && !MonoSingletonT<InputManager>.Instance.RadioExerciseJumpHeld)
			{
				goto IL_0033;
			}
			goto IL_0041;
		}
		goto IL_0044;
		IL_0044:
		if (cmdType == eCmdType.ShowAnimations)
		{
			HandleExpressionInput(clickType);
		}
		else
		{
			if (controlLocked)
			{
				return;
			}
			if (cmdType == eCmdType.Jump || cmdType == eCmdType.Crawl)
			{
				StudentItemUseComponent component = base.owner.GetComponent<StudentItemUseComponent>();
				if (component != null && component.IsSweeping)
				{
					return;
				}
			}
			BeCatchedComponent component2 = base.owner.GetComponent<BeCatchedComponent>();
			if (component2 != null && component2.HandleNpcShieldInput(cmdType, clickType))
			{
				return;
			}
			InputManager instance = MonoSingletonT<InputManager>.Instance;
			if (cmdType == eCmdType.Crawl && clickType == eClickType.Down && instance.ActionFromGamepad(cmdType))
			{
				StudentBedComponent component3 = base.owner.GetComponent<StudentBedComponent>();
				if (component3 != null && component3.HandleInput(eCmdType.Jump, eClickType.Down))
				{
					return;
				}
				StudentSportsComponent component4 = base.owner.GetComponent<StudentSportsComponent>();
				if (component4 != null && component4.HandleInput(eCmdType.Jump, eClickType.Release))
				{
					return;
				}
				if (base.owner.IsSitting)
				{
					LeaveSeat();
					return;
				}
			}
			if (cmdType == eCmdType.Jump && instance.JumpStartedOnGamepad)
			{
				StudentBedComponent component5 = base.owner.GetComponent<StudentBedComponent>();
				if ((component5 != null && component5.HandleInput(eCmdType.Crawl, clickType)) || base.owner.IsSitting || base.owner.GetComponent<StudentSportsComponent>()?.Equipment != null)
				{
					return;
				}
			}
			StudentBedComponent component6 = base.owner.GetComponent<StudentBedComponent>();
			if (component6 != null && component6.HandleInput(cmdType, clickType))
			{
				return;
			}
			StudentSportsComponent component7 = base.owner.GetComponent<StudentSportsComponent>();
			if (component7 != null && component7.HandleInput(cmdType, clickType))
			{
				return;
			}
			if (clickType == eClickType.Down)
			{
				switch (cmdType)
				{
				case eCmdType.Jump:
				case eCmdType.RadioExerciseUp:
				case eCmdType.RadioExerciseDown:
				case eCmdType.RadioExerciseLeft:
				case eCmdType.RadioExerciseRight:
				{
					StudentRadioExerciseComponent component8 = base.owner.GetComponent<StudentRadioExerciseComponent>();
					if (component8 != null && component8.HandleInput(cmdType))
					{
						if (cmdType == eCmdType.Jump)
						{
							mRadioExerciseJumpConsumed = true;
							mRadioExerciseJumpReleased = false;
						}
						return;
					}
					break;
				}
				}
			}
			switch (cmdType)
			{
			case eCmdType.Crawl:
				if (clickType == eClickType.Down)
				{
					base.owner.GetComponent<StudentCrawlComponent>()?.ToggleCrawl();
				}
				break;
			case eCmdType.Jump:
			{
				if (clickType == eClickType.Down)
				{
					_crawlExitJumpConsumed = false;
				}
				if (_crawlExitJumpConsumed)
				{
					if (clickType == eClickType.Release)
					{
						_crawlExitJumpConsumed = false;
					}
					break;
				}
				StudentCrawlComponent component9 = base.owner.GetComponent<StudentCrawlComponent>();
				if (instance.JumpStartedOnGamepad && component9 != null && component9.IsCrawling)
				{
					break;
				}
				if (clickType == eClickType.Down && component9 != null && component9.IsCrawling)
				{
					_crawlExitJumpConsumed = true;
					component9.SetCrawlingFromInput(crawling: false);
					break;
				}
				_climb?.HandleJump(clickType);
				if (clickType == eClickType.Release && base.owner.IsSitting)
				{
					LeaveSeat();
				}
				break;
			}
			case eCmdType.Menu:
				if (clickType == eClickType.Click)
				{
					SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Menu);
					ForceStopMove();
				}
				break;
			}
		}
		return;
		IL_0041:
		if (num == 0)
		{
			return;
		}
		goto IL_0044;
		IL_0033:
		mRadioExerciseJumpConsumed = false;
		mRadioExerciseJumpReleased = false;
		goto IL_0041;
	}

	internal void BlockHeldRadioExerciseJump()
	{
		if (MonoSingletonT<InputManager>.Instance.RadioExerciseJumpHeld)
		{
			mRadioExerciseJumpConsumed = true;
			mRadioExerciseJumpReleased = false;
		}
	}

	private void LeaveSeat()
	{
		base.owner.ExitSitState();
		if (base.owner.isLocalPlayer && base.owner.CurState() != 100)
		{
			MonoSingletonT<InputManager>.Instance.QueueInteractionPulse();
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemDrop_sfx);
		}
	}

	private void HandleExpressionInput(eClickType clickType)
	{
		switch (clickType)
		{
		case eClickType.Click:
		case eClickType.Release:
		{
			Unit unit = base.owner;
			if (unit != null && unit.GetComponent<StudentExpressionComponent>()?.CanOpenWheel() == true && !MonoSingletonT<InputManager>.Instance.IsExpressionPressed)
			{
				mExpressionNeedsRelease = false;
				mExpressionReleasedFrames = 0;
			}
			int confirmSelection;
			if (!controlLocked && !mExpressionNeedsRelease)
			{
				Unit unit2 = base.owner;
				confirmSelection = ((unit2 != null && unit2.GetComponent<StudentExpressionComponent>()?.CanOpenWheel() == true) ? 1 : 0);
			}
			else
			{
				confirmSelection = 0;
			}
			CloseExpressionWindow((byte)confirmSelection != 0);
			break;
		}
		case eClickType.Down:
			if (!mExpressionNeedsRelease && !controlLocked && base.owner != null && base.owner.isLocalPlayer && base.owner.UnitSubType == EUnitSubType.Student && !base.owner.IsDead && mExpressionOpenCancellation == null)
			{
				StudentExpressionComponent component = base.owner.GetComponent<StudentExpressionComponent>();
				if (component != null && component.CanOpenWheel())
				{
					mExpressionOpenCancellation = new CancellationTokenSource();
					OpenExpressionWindowAsync(mExpressionOpenCancellation.Token).SuppressCancellationThrow().Forget();
				}
			}
			break;
		}
	}

	private async UniTask OpenExpressionWindowAsync(CancellationToken cancellationToken)
	{
		while (SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Expression) is UIExpressionView { IsClosing: not false })
		{
			await UniTask.Yield(PlayerLoopTiming.Update, cancellationToken);
		}
		cancellationToken.ThrowIfCancellationRequested();
		if (base.owner != null && base.owner.isLocalPlayer && !controlLocked)
		{
			StudentExpressionComponent component = base.owner.GetComponent<StudentExpressionComponent>();
			if (component != null && component.CanOpenWheel())
			{
				base.owner.GetComponent<MouthItemUseComponent>()?.FinishBalloonForUI();
				await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Expression, null, cancellationToken);
				return;
			}
		}
		CancelExpressionWheel();
	}

	public void CancelExpressionWheel()
	{
		if (base.owner == null || !base.owner.isLocalPlayer)
		{
			return;
		}
		if (mExpressionOpenCancellation != null)
		{
			mExpressionNeedsRelease = true;
			mExpressionReleasedFrames = 0;
			CloseExpressionWindow(confirmSelection: false);
			return;
		}
		UIWindow openUI = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Expression);
		if (openUI != null)
		{
			mExpressionNeedsRelease = true;
			mExpressionReleasedFrames = 0;
			openUI.CloseWindow();
		}
	}

	private void UpdateExpressionKeyRelease()
	{
		if (!mExpressionNeedsRelease || base.owner == null || !base.owner.isLocalPlayer)
		{
			return;
		}
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		if (instance.CanReadExpressionInput)
		{
			StudentExpressionComponent component = base.owner.GetComponent<StudentExpressionComponent>();
			if (component != null && component.CanOpenWheel() && !instance.IsExpressionPressed)
			{
				mExpressionReleasedFrames++;
				if (mExpressionReleasedFrames >= 2)
				{
					mExpressionNeedsRelease = false;
					mExpressionReleasedFrames = 0;
				}
				return;
			}
		}
		mExpressionReleasedFrames = 0;
	}

	private void CloseExpressionWindow(bool confirmSelection)
	{
		if (mExpressionOpenCancellation == null)
		{
			return;
		}
		CancellationTokenSource cancellationTokenSource = mExpressionOpenCancellation;
		mExpressionOpenCancellation = null;
		cancellationTokenSource.Cancel();
		cancellationTokenSource.Dispose();
		UIExpressionView uIExpressionView = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Expression) as UIExpressionView;
		if (!(uIExpressionView == null))
		{
			if (confirmSelection)
			{
				uIExpressionView.ConfirmSelectionAndClose();
			}
			else
			{
				uIExpressionView.CloseWindow();
			}
		}
	}

	public void ChangeRunningState(bool isRunning)
	{
		this.isRunning = isRunning;
	}

	public void GetAxisInput(eCmdType cmdType, float delta)
	{
		if ((base.owner.CurState() == 106 && !IsCameraInput(cmdType)) || (base.owner.IsOnBed && !IsCameraInput(cmdType)) || (controlLocked && !IsCameraInput(cmdType)) || base.owner.IsStun || (uint)(cmdType - 27) > 3u)
		{
			return;
		}
		StudentItemUseComponent component = base.owner.GetComponent<StudentItemUseComponent>();
		if ((component != null && component.IsSweeping) || blockOneFrame)
		{
			return;
		}
		Vector3 vector = MonoSingletonT<InputManager>.Instance.ReadMovementDirection();
		inputDir = (reverseDirInput ? (-vector) : vector);
		if (inputDir != Vector3.zero)
		{
			if (base.owner.CurState() != 1)
			{
				base.owner.ChangeState(EUnitFsmStateType.PlayerMove);
			}
		}
		else if (base.owner.CurState() != 0)
		{
			base.owner.ChangeState(EUnitFsmStateType.PlayerIdle);
		}
	}

	internal void OnBodySizeChanged(float factor)
	{
		bodySizeFactor = factor;
		_stepUpTraversal = default;
	}

	public float GetCurrentMoveSpeed()
	{
		float colaMultiplier;
		return ResolveMoveSpeed(out colaMultiplier);
	}

	private float ResolveMoveSpeed(out float colaMultiplier)
	{
		colaMultiplier = 1f;
		float baseMoveSpeed = BaseMoveSpeed;
		float num = baseMoveSpeed + (speedBoost?.ActiveBonus ?? 0f);
		if (baseMoveSpeed > 0f)
		{
			colaMultiplier = num / baseMoveSpeed;
		}
		float num2 = ((inputDir.z < 0f) ? Mathf.Clamp01(ConfigManager.MovementSetting.backwardFactor) : 1f);
		StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
		if (component != null && component.IsCrawling)
		{
			float currentFloatValue = SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.StudentPFSD);
			return num * currentFloatValue * _extinguishedFac * speedFac * num2;
		}
		float num3 = (isRunning ? Mathf.Max(1f, ConfigManager.MovementSetting.runningFactor) : 1f);
		if (isRunning && base.owner.ID == 1001)
		{
			num3 = 1f + (num3 - 1f) * 0.85f;
		}
		else if (isRunning && base.owner.ID == 1002)
		{
			num3 = 1f + (num3 - 1f) * 1.1f;
		}
		if (isRunning && base.owner.IsTeacher)
		{
			num3 *= LevelBalanceConfig.GetSprintSpeedMultiplier(base.owner);
		}
		float extinguishedFac = _extinguishedFac;
		float num4 = base.owner.GetComponent<PlayerRunwayComponent>()?.MoveSpeedMultiplier ?? 1f;
		return num * num3 * extinguishedFac * speedFac * num4 * num2;
	}

	public void RestoreMovementCollision()
	{
		if (base.owner == null || !base.owner.isLocalPlayer || !base.owner.isActived || base.owner.IsDead || controlLocked || capCollider == null || forceComp?.rigidBody == null || base.owner.IsSitting || base.owner.GetComponent<BeCatchedComponent>()?.catcher != null)
		{
			return;
		}
		int num = base.owner.CurState();
		if (num != 0 && num != 1 && num != 202 && num != 203 && num != 105)
		{
			return;
		}
		MountingPointDataNet? mountingPointDataNet = base.owner.GetData<RoleData>()?.NetData.MountingPointNet;
		if (!mountingPointDataNet.HasValue || !mountingPointDataNet.Value.HaveValue || mountingPointDataNet.Value.MountingUID == 0L)
		{
			if (!capCollider.enabled)
			{
				capCollider.enabled = true;
			}
			if (capCollider.isTrigger)
			{
				capCollider.isTrigger = false;
			}
			Rigidbody rigidBody = forceComp.rigidBody;
			if (!rigidBody.detectCollisions)
			{
				rigidBody.detectCollisions = true;
			}
			if (rigidBody.isKinematic)
			{
				rigidBody.isKinematic = false;
			}
			if (rigidBody.collisionDetectionMode != CollisionDetectionMode.ContinuousDynamic)
			{
				rigidBody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
			}
			if (base.owner.gameObject.layer != LayerMask.NameToLayer("PlayerSelf"))
			{
				base.owner.SetPlayerLayer();
			}
		}
	}

	public void ResetAfterTeleport()
	{
		if (base.owner != null && base.owner.isLocalPlayer)
		{
			RestoreMovementCollision();
			ForceStopMove();
			_currentGround = default;
			_isConstrainedToGround = false;
			_wasConstrainedToGround = false;
			_groundConstraintPauseTimer = 0f;
			_fallAccelerationDelayTimer = 0.12f;
			_climbCooldownTimer = 0f;
			_hasPendingClimbHit = false;
			_steppedUpThisFixedUpdate = false;
			_groundMovementProducedUpwardVelocity = false;
			inJump = false;
		}
	}

	public void ForceStopMove()
	{
		_climb?.ReleaseGrip();
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		_stepUpTraversal = default;
		try
		{
			if (!(character == null))
			{
				ResetMoveDirection();
				if (forceComp != null)
				{
					forceComp.SetVelocity(Vector3.zero);
				}
				blockOneFrame = true;
			}
		}
		catch
		{
		}
	}

	public void SetControlLocked(bool locked)
	{
		controlLocked = locked;
		if (locked)
		{
			base.owner.GetComponent<StudentExpressionComponent>()?.InterruptForStateChange();
			StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
			if (component != null && component.IsCrawling)
			{
				component.SetCrawling(crawling: false);
				component.ApplyCrawling(crawling: false);
			}
			_crawlExitJumpConsumed = false;
			inJump = false;
			ChangeRunningState(isRunning: false);
			ForceStopMove();
		}
		if (base.owner != null && base.owner.isLocalPlayer && MonoSingletonT<InputManager>.Instance != null)
		{
			MonoSingletonT<InputManager>.Instance.SetPlayerInputFrozen(locked);
		}
	}

	public void ResetMoveDirection()
	{
		inputDir = Vector3.zero;
		SetMovementDirection(Vector3.zero);
	}

	private void OnMovementInputSuspended()
	{
		_climb?.ReleaseGrip();
		ResetMoveDirection();
		if (base.owner.CurState() == 1)
		{
			base.owner.ChangeState(EUnitFsmStateType.PlayerIdle);
		}
	}

	private static float ClampAngle(float angle, float minValue, float maxValue)
	{
		angle %= 360f;
		if (angle < -180f)
		{
			angle += 360f;
		}
		else if (angle > 180f)
		{
			angle -= 360f;
		}
		return Mathf.Clamp(angle, minValue, maxValue);
	}

	private bool IsWalkableSurface(Vector3 normal)
	{
		return Vector3.Angle(normal, Vector3.up) <= MaxWalkableSlopeAngle;
	}

	internal bool TryGetCapsuleWorld(out Vector3 point1, out Vector3 point2, out float radius, out Vector3 upAxis)
	{
		point1 = default;
		point2 = default;
		radius = 0f;
		upAxis = Vector3.up;
		if (capCollider == null)
		{
			return false;
		}
		Transform transform = capCollider.transform;
		Vector3 vector = transform.TransformPoint(capCollider.center);
		Vector3 lossyScale = transform.lossyScale;
		float num = Mathf.Abs(lossyScale.x);
		float num2 = Mathf.Abs(lossyScale.y);
		float num3 = Mathf.Abs(lossyScale.z);
		Vector3 vector2;
		float num4;
		float num5;
		switch (capCollider.direction)
		{
		case 0:
			vector2 = transform.right;
			num4 = Mathf.Max(num2, num3);
			num5 = num;
			break;
		case 1:
			vector2 = transform.up;
			num4 = Mathf.Max(num, num3);
			num5 = num2;
			break;
		default:
			vector2 = transform.forward;
			num4 = Mathf.Max(num, num2);
			num5 = num3;
			break;
		}
		float num6 = ((bodySizeFactor < 1f) ? 0.001f : 0.02f);
		radius = Mathf.Max(0.01f, capCollider.radius * num4 - num6);
		float num7 = Mathf.Max(radius * 2f, capCollider.height * num5 - num6 * 2f);
		float num8 = Mathf.Max(0f, num7 * 0.5f - radius);
		upAxis = vector2.normalized;
		point1 = vector + upAxis * num8;
		point2 = vector - upAxis * num8;
		return true;
	}

	private void FindGround(out GroundHitResult groundResult)
	{
		groundResult = default;
		if (!TryGetCapsuleWorld(out var point, out var point2, out var radius, out var upAxis))
		{
			return;
		}
		Vector3 vector = -upAxis;
		Vector3 origin = ((Vector3.Dot(point, vector) > Vector3.Dot(point2, vector)) ? point : point2) + upAxis * radius;
		float distance = ConfigManager.MovementSetting.groundProbeDistance + radius;
		PhysicsScene defaultPhysicsScene = Physics.defaultPhysicsScene;
		bool flag = false;
		if (PlayerMovementProbe.TryCast(defaultPhysicsScene, origin, vector, out var hit, distance, _groundProbeMask, radius))
		{
			groundResult.hitGround = true;
			groundResult.collider = hit.collider;
			groundResult.point = hit.point;
			groundResult.normal = hit.normal;
			groundResult.surfaceNormal = hit.normal;
			groundResult.groundDistance = Mathf.Max(0f, hit.distance - radius);
			groundResult.isWalkable = IsWalkableSurface(hit.normal);
			flag = groundResult.isWalkable;
		}
		if (PlayerMovementProbe.TryCast(defaultPhysicsScene, origin, vector, out var hit2, distance, _groundProbeMask))
		{
			bool flag2 = IsWalkableSurface(hit2.normal);
			if (flag & flag2)
			{
				groundResult.collider = hit2.collider;
				groundResult.point = hit2.point;
				groundResult.surfaceNormal = hit2.normal;
				groundResult.groundDistance = Mathf.Max(0f, hit2.distance - radius);
				groundResult.raycastDistance = groundResult.groundDistance;
			}
			else if (!flag)
			{
				groundResult.hitGround = true;
				groundResult.isWalkable = flag2;
				groundResult.isRaycastFallback = true;
				groundResult.collider = hit2.collider;
				groundResult.point = hit2.point;
				groundResult.normal = hit2.normal;
				groundResult.surfaceNormal = hit2.normal;
				groundResult.raycastDistance = Mathf.Max(0f, hit2.distance - radius);
				groundResult.groundDistance = groundResult.raycastDistance;
			}
		}
	}

	private bool TryGetForwardGroundSupport(Vector3 moveDirection, float sampleDistance, out RaycastHit supportHit)
	{
		supportHit = default;
		if (!_currentGround.hitGround || moveDirection.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		if (((GameRoot.Inst != null) ? ConfigManager.PlayerSetting : null) == null)
		{
			return false;
		}
		float num = Mathf.Max(ConfigManager.MovementSetting.groundProbeDistance + GetMaxStepHeight() + ConfigManager.MovementSetting.stepSkin, ConfigManager.MovementSetting.groundProbeDistance + 0.1f);
		Vector3 origin = _currentGround.point + moveDirection * sampleDistance + Vector3.up * num;
		float distance = num * 2f;
		return PlayerMovementProbe.TryCast(Physics.defaultPhysicsScene, origin, Vector3.down, out supportHit, distance, _groundProbeMask, 0f, base.owner.transform);
	}

	private bool HasStableForwardGroundSupport(Vector3 groundNormal, Vector3 moveDirection, BusStudentSlopeSetting busSettings)
	{
		if (groundNormal.sqrMagnitude <= 0.0001f || groundNormal.y <= 0.0001f)
		{
			return false;
		}
		if (((GameRoot.Inst != null) ? ConfigManager.PlayerSetting : null) == null)
		{
			return false;
		}
		if (Vector3.Angle(groundNormal, Vector3.up) <= Mathf.Clamp(busSettings?.flatGroundMaxAngle ?? 5f, 0f, 89.99f))
		{
			return true;
		}
		float num = Mathf.Max(0.01f, busSettings?.groundSlopeSampleDistance ?? ConfigManager.MovementSetting.groundSlopeSampleDistance);
		if (!TryGetForwardGroundSupport(moveDirection, num, out var supportHit) || !IsWalkableSurface(supportHit.normal))
		{
			return false;
		}
		float num2 = Mathf.Max(0f, busSettings?.groundSlopeNormalTolerance ?? ConfigManager.MovementSetting.groundSlopeNormalTolerance);
		if (Vector3.Angle(groundNormal, supportHit.normal) > num2)
		{
			return false;
		}
		float num3 = (0f - Vector3.Dot(moveDirection * num, groundNormal)) / groundNormal.y;
		float num4 = supportHit.point.y - _currentGround.point.y;
		float num5 = ((busSettings != null) ? Mathf.Max(0f, busSettings.groundSlopeHeightTolerance) : Mathf.Max(0.05f, ConfigManager.MovementSetting.stepSkin * 2f));
		return Mathf.Abs(num4 - num3) <= num5;
	}

	private void ClearGroundedUpwardVelocityOnGroundLoss(bool wasConstrainedToGround)
	{
		if (wasConstrainedToGround && !_isConstrainedToGround && !(_groundConstraintPauseTimer > 0f) && !inJump && _groundMovementProducedUpwardVelocity && !(forceComp?.rigidBody == null))
		{
			Vector3 velocity = forceComp.rigidBody.velocity;
			if (velocity.y > 0f)
			{
				velocity.y = 0f;
				forceComp.SetVelocity(velocity);
			}
			_groundMovementProducedUpwardVelocity = false;
		}
	}

	private float GetMaxStepHeight()
	{
		StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
		if (component == null || !component.IsCrawling)
		{
			return ConfigManager.MovementSetting.maxStepHeight;
		}
		return ConfigManager.MovementSetting.crawlMaxStepHeight;
	}

	private bool TryStepUp(float deltaTime, bool wasConstrainedToGround)
	{
		if (forceComp == null || forceComp.rigidBody == null || inJump || forceComp.rigidBody.isKinematic || _groundConstraintPauseTimer > 0f || forceComp.isFanControlled || base.owner.IsDead || base.owner.IsStun || base.owner.IsSitting || capCollider == null || !capCollider.enabled || capCollider.isTrigger || _currentMoveDirection.sqrMagnitude <= 0.0001f || GameRoot.Inst == null || ConfigManager.PlayerSetting == null)
		{
			_stepUpTraversal = default;
			return false;
		}
		if (!TryGetCapsuleWorld(out var point, out var point2, out var radius, out var upAxis))
		{
			_stepUpTraversal = default;
			return false;
		}
		_ = ConfigManager.PlayerSetting;
		bool flag = base.owner.GetComponent<StudentCrawlComponent>()?.IsCrawling ?? false;
		if (_stepUpTraversal.active && _stepUpCrawling != flag)
		{
			_stepUpTraversal = default;
			return false;
		}
		float num = ((bodySizeFactor < 1f) ? 0.001f : Mathf.Max(0.001f, ConfigManager.MovementSetting.stepSkin));
		float num2 = ResolveMoveSpeed(out var colaMultiplier);
		PlayerStepUpSolver.Options options = new PlayerStepUpSolver.Options
		{
			maxHeight = Mathf.Max(0f, GetMaxStepHeight()) * bodySizeFactor,
			minHeight = Mathf.Max(0f, ConfigManager.MovementSetting.stepMinHeight) * bodySizeFactor,
			skin = num,
			probeDistance = Mathf.Max(ConfigManager.MovementSetting.stepProbeDistance, _currentMoveDirection.magnitude * num2 * deltaTime) + num,
			maxSlopeAngle = MaxWalkableSlopeAngle,
			groundMask = _groundProbeMask,
			obstacleMask = _obstacleProbeMask,
			hasGroundSupport = (wasConstrainedToGround || _currentGround.isWalkableGround)
		};
		Rigidbody rigidBody = forceComp.rigidBody;
		if (!_stepUpTraversal.active)
		{
			if (!_stepUpSolver.TrySolve(Physics.defaultPhysicsScene, point, point2, radius, upAxis, _currentMoveDirection, base.owner.transform, options, out var result))
			{
				return false;
			}
			_stepUpTraversal = PlayerStepUpSolver.BeginTraversal(rigidBody.position, _currentMoveDirection, result);
			_stepUpCrawling = flag;
		}
		float stepUpSpeed = (BusSlopeSetting?.stepUpSpeed ?? ConfigManager.MovementSetting.stepUpSpeed) * colaMultiplier;
		if (!_stepUpSolver.TryAdvance(Physics.defaultPhysicsScene, point, point2, radius, upAxis, rigidBody.position, _currentMoveDirection, num2, stepUpSpeed, deltaTime, base.owner.transform, options, ref _stepUpTraversal, out var displacement))
		{
			return false;
		}
		rigidBody.position += displacement;
		rigidBody.angularVelocity = Vector3.zero;
		forceComp.SetVelocity(Vector3.zero);
		if (rigidBody.useGravity)
		{
			rigidBody.AddForce(-Physics.gravity, ForceMode.Acceleration);
		}
		_steppedUpThisFixedUpdate = true;
		_groundMovementProducedUpwardVelocity = false;
		_isConstrainedToGround = true;
		_fallAccelerationDelayTimer = 0f;
		if (!_stepUpTraversal.active)
		{
			RaycastHit supportHit = _stepUpTraversal.step.supportHit;
			_currentGround = new GroundHitResult
			{
				hitGround = true,
				isWalkable = true,
				collider = supportHit.collider,
				point = supportHit.point,
				normal = supportHit.normal,
				surfaceNormal = supportHit.normal,
				groundDistance = 0.01f,
				raycastDistance = 0.01f
			};
			_stepUpTraversal = default;
		}
		return true;
	}

	private void SnapToGround(ref GroundHitResult groundResult, float iDt)
	{
	}

	private Vector3 ResolveObstacleSlideVelocity(Vector3 targetPlanarVelocity, float deltaTime, bool groundAssist = false)
	{
		if (capCollider == null || forceComp?.rigidBody == null || GameRoot.Inst == null || ConfigManager.PlayerSetting == null)
		{
			return targetPlanarVelocity;
		}
		PlayerSetting playerSetting = ConfigManager.PlayerSetting;
		bool groundAssist2 = groundAssist && _currentMoveDirection.sqrMagnitude > 0.0001f && !inJump && !forceComp.isFanControlled;
		return _wallSlideSolver.Resolve(capCollider, forceComp.rigidBody, targetPlanarVelocity, deltaTime, base.owner.transform, _obstacleProbeMask, MaxWalkableSlopeAngle, playerSetting.wallSlide, groundAssist2, _steppedUpThisFixedUpdate);
	}

	public Vector3 ConstrainCameraPrediction(Vector3 velocity, float deltaTime)
	{
		if (capCollider == null || !capCollider.enabled || capCollider.isTrigger || forceComp?.rigidBody == null || GameRoot.Inst == null || ConfigManager.PlayerSetting == null)
		{
			return Vector3.zero;
		}
		PlayerSetting playerSetting = ConfigManager.PlayerSetting;
		Vector3 vector = _wallSlideSolver.Resolve(capCollider, forceComp.rigidBody, new Vector3(velocity.x, 0f, velocity.z), deltaTime, base.owner.transform, _obstacleProbeMask, MaxWalkableSlopeAngle, playerSetting.wallSlide, groundAssist: false, _steppedUpThisFixedUpdate, predictionOnly: true);
		return new Vector3(vector.x, velocity.y, vector.z);
	}

	public void BeginCrawlSpeedTransition()
	{
		_restoreWalkSpeedImmediately = false;
		CancelCrawlSpeedTransition();
		if (base.owner != null && base.owner.isLocalPlayer && base.owner.IsStudent && !controlLocked && !inJump && IsConstrainedToGround && !(inputDir.sqrMagnitude <= 0.0001f) && !(forceComp?.rigidBody == null) && !forceComp.rigidBody.isKinematic && !forceComp.isFanControlled)
		{
			Vector3 velocity = forceComp.Velocity;
			_crawlEntrySpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
			_crawlSpeedTransitionElapsed = 0f;
		}
	}

	public void CancelCrawlSpeedTransition()
	{
		_crawlSpeedTransitionElapsed = 0.2f;
	}

	public void RestoreWalkSpeedImmediately()
	{
		CancelCrawlSpeedTransition();
		_restoreWalkSpeedImmediately = true;
	}

	private Vector3 BlendMovementVelocity(Vector3 current, Vector3 target, float deltaTime)
	{
		if (_restoreWalkSpeedImmediately)
		{
			_restoreWalkSpeedImmediately = false;
			return target;
		}
		float magnitude = target.magnitude;
		if (_crawlSpeedTransitionElapsed >= 0.2f || magnitude <= 0.0001f || _crawlEntrySpeed <= magnitude)
		{
			CancelCrawlSpeedTransition();
			return BlendPlanarVelocity(current, target, deltaTime);
		}
		_crawlSpeedTransitionElapsed = Mathf.Min(0.2f, _crawlSpeedTransitionElapsed + Mathf.Max(0f, deltaTime));
		float t = Mathf.SmoothStep(0f, 1f, _crawlSpeedTransitionElapsed / 0.2f);
		float num = Mathf.Lerp(_crawlEntrySpeed, magnitude, t);
		return target * (num / magnitude);
	}

	private static Vector3 LimitGroundRiseSpeed(Vector3 velocity, float maxRiseSpeed)
	{
		if (velocity.y > maxRiseSpeed)
		{
			velocity *= maxRiseSpeed / velocity.y;
		}
		return velocity;
	}

	private void ApplyMovementVelocity(float deltaTime)
	{
		if (forceComp == null || forceComp.rigidBody == null || forceComp.rigidBody.isKinematic)
		{
			return;
		}
		Rigidbody rigidBody = forceComp.rigidBody;
		rigidBody.angularVelocity = Vector3.zero;
		Vector3 velocity = rigidBody.velocity;
		if (!IsConstrainedToGround && velocity.y < 0f && _fallAccelerationDelayTimer <= 0f && !base.owner.GetComponent<ForceComponent>().isFanControlled)
		{
			Vector3 force = Vector3.up * (Physics.gravity.y * ConfigManager.MovementSetting.fallGravityMultiplier);
			forceComp.AddForce(force, ForceMode.Acceleration);
		}
		Vector3 vector = new Vector3(velocity.x, 0f, velocity.z);
		Vector3 targetPlanarVelocity = _currentMoveDirection * CurrentMoveSpeed;
		bool num = IsConstrainedToGround && _currentGround.isWalkableGround;
		StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
		if (!num || inJump || forceComp.isFanControlled || component == null || !component.IsCrawling || !component.CanEnterCrawl())
		{
			CancelCrawlSpeedTransition();
		}
		Vector3 target;
		if (num)
		{
			BusStudentSlopeSetting busSlopeSetting = BusSlopeSetting;
			float maxRiseSpeed = Mathf.Max(0f, busSlopeSetting?.maxGroundRiseSpeed ?? ConfigManager.MovementSetting.maxGroundRiseSpeed);
			Vector3 vector2 = ResolveObstacleSlideVelocity(_currentMoveDirection * CurrentMoveSpeed, deltaTime, groundAssist: true);
			if (vector2.sqrMagnitude > 0.0001f)
			{
				Vector3 surfaceNormal = _currentGround.surfaceNormal;
				if (surfaceNormal.y > 0.0001f)
				{
					bool flag = HasStableForwardGroundSupport(moveDirection: vector2.normalized, groundNormal: surfaceNormal, busSettings: busSlopeSetting);
					if (_steppedUpThisFixedUpdate || !flag)
					{
						target = vector2;
					}
					else
					{
						Vector3 vector3 = Vector3.ProjectOnPlane(vector2, surfaceNormal);
						vector3 = ((!(vector3.sqrMagnitude > 0.0001f)) ? vector2 : (vector3.normalized * vector2.magnitude));
						if (busSlopeSetting != null && vector3.y > 0.0001f)
						{
							vector3 *= Mathf.Max(0f, busSlopeSetting.uphillSpeedMultiplier);
						}
						target = LimitGroundRiseSpeed(vector3, maxRiseSpeed);
					}
				}
				else
				{
					target = vector2;
				}
			}
			else
			{
				target = Vector3.zero;
			}
			target = BlendMovementVelocity(vector, target, deltaTime);
			if (busSlopeSetting != null)
			{
				target = LimitGroundRiseSpeed(target, maxRiseSpeed);
			}
			Vector3 targetPlanarVelocity2 = new Vector3(target.x, 0f, target.z);
			Vector3 vector4 = ResolveObstacleSlideVelocity(targetPlanarVelocity2, deltaTime);
			float num2 = ((targetPlanarVelocity2.magnitude > 0.0001f) ? Mathf.Clamp01(vector4.magnitude / targetPlanarVelocity2.magnitude) : 0f);
			target = new Vector3(vector4.x, (target.y > 0f) ? (target.y * num2) : target.y, vector4.z);
		}
		else
		{
			targetPlanarVelocity = ResolveObstacleSlideVelocity(targetPlanarVelocity, deltaTime);
			if (_restoreWalkSpeedImmediately)
			{
				_restoreWalkSpeedImmediately = false;
				vector = targetPlanarVelocity;
			}
			bool num3 = _currentMoveDirection.sqrMagnitude > 0.0001f;
			target = vector;
			if (num3 && targetPlanarVelocity.sqrMagnitude > 0.0001f)
			{
				float num4 = ConfigManager.MovementSetting.airAcceleration * deltaTime;
				float magnitude = targetPlanarVelocity.magnitude;
				Vector3 vector5 = targetPlanarVelocity / magnitude;
				float num5 = magnitude - Vector3.Dot(vector, vector5);
				if (num5 > 0f)
				{
					target += vector5 * Mathf.Min(num5, num4);
				}
				else
				{
					float magnitude2 = vector.magnitude;
					target = Vector3.RotateTowards(maxRadiansDelta: num4 / Mathf.Max(magnitude2, 0.0001f), current: vector, target: vector5 * magnitude2, maxMagnitudeDelta: 0f);
				}
			}
			target = ResolveObstacleSlideVelocity(target, deltaTime);
		}
		if (num)
		{
			_groundMovementProducedUpwardVelocity = target.y > 0.01f;
			forceComp.SetVelocity(target);
		}
		else
		{
			_groundMovementProducedUpwardVelocity = false;
			forceComp.SetVelocity(new Vector3(target.x, velocity.y, target.z));
		}
	}

	public static Vector3 BlendPlanarVelocity(Vector3 current, Vector3 target, float deltaTime)
	{
		float magnitude = current.magnitude;
		float magnitude2 = target.magnitude;
		if (ConfigManager.MovementSetting.velocitySmoothTime <= 0f)
		{
			return target;
		}
		float t = 1f - Mathf.Exp((0f - deltaTime) / ConfigManager.MovementSetting.velocitySmoothTime);
		float num = Mathf.Lerp(magnitude, magnitude2, t);
		if (magnitude2 > 0.0001f)
		{
			return target * (num / magnitude2);
		}
		if (magnitude > 0.0001f)
		{
			return current * (num / magnitude);
		}
		return Vector3.zero;
	}

	public void SetMovementDirection(Vector3 direction, float deltaTime = -1f)
	{
		_currentMoveDirection = Vector3.ProjectOnPlane(direction, Vector3.up);
		if (_currentMoveDirection.sqrMagnitude > 1f)
		{
			_currentMoveDirection.Normalize();
		}
		if (_currentMoveDirection.sqrMagnitude <= 0.0001f)
		{
			_stepUpTraversal = default;
		}
	}

	private bool IsCameraInput(eCmdType cmdType)
	{
		if (cmdType != eCmdType.RotateCameraX)
		{
			return cmdType == eCmdType.RotateCameraY;
		}
		return true;
	}

	public bool CheckIsOnGround()
	{
		if (base.owner.isLocal)
		{
			if (_isConstrainedToGround)
			{
				if (!_stepUpTraversal.active)
				{
					return _currentGround.isWalkableGround;
				}
				return true;
			}
			return false;
		}
		return _currentGround.isWalkableGround;
	}

	public void PauseGroundConstraint(float unconstrainedTime = 0.1f)
	{
		_stepUpTraversal = default;
		_isConstrainedToGround = false;
		_groundConstraintPauseTimer = Mathf.Max(0f, unconstrainedTime);
	}

	public void ReverseDirInput()
	{
		reverseDirInput = true;
	}

	public void ResumeDirInput()
	{
		reverseDirInput = false;
	}
}
