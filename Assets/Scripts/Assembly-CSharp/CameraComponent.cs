using System;
using System.Collections.Generic;
using System.Globalization;
using Cinemachine;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;
using cfg;
using libx;

public class CameraComponent : UnitComponent
{
	private readonly struct SportsCameraKey
	{
		public readonly float phase;

		public readonly Vector3 position;

		public readonly Vector3 angles;

		public SportsCameraKey(float phase, Vector3 position, Vector3 angles)
		{
			this.phase = phase;
			this.position = position;
			this.angles = angles;
		}
	}

	private const float BananaSlipEnd = 0.18f;

	private const float BananaImpactTime = 0.46f;

	private const float BananaCompressionEnd = 0.5f;

	private const float BananaReboundEnd = 0.57f;

	private const float BananaSettleEnd = 0.76f;

	private const float BananaSitSwayFadeIn = 0.45f;

	private const float BananaRiseDuration = 0.42f;

	private const float BananaLeanBackPitch = -48f;

	private const float BananaBackwardDistance = 0.38f;

	private bool _bananaSlipActive;

	private bool _bananaSlipControlsLocked;

	private Vector3 _bananaStandingLocalPosition;

	private Quaternion _bananaStartViewRotation;

	private Vector3 _bananaSlipForward;

	private float _bananaSeatDrop;

	private float _bananaTime;

	private float _bananaTimeout;

	private float _bananaStunDuration;

	private bool _bananaRising;

	private float _bananaRiseTime;

	private Transform _bananaWrittenAnchor;

	private Vector3 _bananaAnchorPosition;

	private Quaternion _bananaAnchorRotation;

	private Cinemachine3rdPersonFollow _cmThirdPersonFollow;

	private CinemachineVirtualCamera _computerZoomCamera;

	private float _computerZoomBaseFov;

	private float _followDistance = 4.4f;

	private float _followFac = 1f;

	private Vector2 _lookSensitivityMouse = Vector2.one * 1.5f;

	private Vector2 _lookSensitivityController = Vector2.one * 4.444444f;

	private float _cameraTargetYaw;

	private float _cameraTargetPitch;

	private bool _invertLook;

	protected float _followDistanceSmoothVelocity;

	private const float LimitedCameraForwardYaw = 0f;

	private const float BedViewRightTurn = 90f;

	private Transform _bedViewTransitionTarget;

	private Vector3 _bedViewStartPosition;

	private Quaternion _bedViewStartRotation;

	private float _bedViewTransitionTime;

	private bool _bedViewTransitionToLying;

	public bool isSpectatorView;

	public CharacterObject config;

	public Transform headMesh;

	public Transform headForwardTrans;

	public Vector3 tempV31;

	private float _cameraYawOffset;

	private float _teacherWatchYawCenter;

	public Transform cameraPos_Stand;

	public Transform cameraPos_Sit;

	public Transform cameraPos_Sit_NoDrawer;

	public Transform cameraPos_Catch;

	public Transform cameraPos_Crawl;

	private int _modelBindVersion;

	private const float CrawlCameraTransitionDuration = 0.2f;

	private Transform _postureTransitionTarget;

	private Vector3 _postureTransitionOffset;

	private float _postureTransitionTime;

	private const float CameraPredictReconcileDecay = 0.05f;

	private const float CameraCollisionSkin = 0.005f;

	private readonly RaycastHit[] _cameraPredictionHits = new RaycastHit[32];

	private readonly Collider[] _cameraPredictionOverlaps = new Collider[32];

	private int _lastPoseFrame = -1;

	private ForceComponent _forceComp;

	private InputComponent _inputComp;

	private bool _hasPhysicsPoseHistory;

	private Vector3 _currPhysicsPos;

	private Vector3 _predictionVelocity;

	private Vector3 _reconcileOffset;

	private float _lastPhysicsStepTime;

	private Transform _lastSmoothedTarget;

	private bool _hasStandAnchorBase;

	private Vector3 _standAnchorBaseLocalPos;

	private bool _hasSitAnchorBase;

	private Vector3 _sitAnchorBaseLocalPos;

	private bool _hasSitNoDrawerAnchorBase;

	private Vector3 _sitNoDrawerAnchorBaseLocalPos;

	private bool _hasCrawlAnchorBase;

	private Vector3 _crawlAnchorBaseLocalPos;

	private bool _hasTargetAnchorBase;

	private Vector3 _targetAnchorBaseLocalPos;

	private Transform _bodyRenderRoot;

	private BeCatchedComponent _carryComponent;

	private Transform _heldRenderRoot;

	private Vector3 _heldRenderLocalPosition;

	private Vector3 _bodyPredictionOffset;

	private Vector3 _bodyRenderLocalPosition;

	private Transform _renderFollow;

	private Vector3 _renderFollowLocalPosition;

	private bool _bodyRenderOffsetApplied;

	private readonly List<SkinnedMeshRenderer> _revealedBody = new List<SkinnedMeshRenderer>();

	private Camera _bodyVisibilityCamera;

	private int _addedBodyMask;

	private static readonly int SelfBodyMask = LayerMask.GetMask("PlayerSelf");

	public bool teacher_isWatching;

	private const int StunStarsId = 100004;

	private AssetRequest stunStarsAsset;

	private FxInstance stunHitEffect;

	private ulong stunHitEffectUID;

	private bool loadingStunHitEffect;

	private int stunHitEffectVersion;

	private float lastRenderedExerciseBlend;

	private float stunExerciseBlend;

	private float stunViewDuration;

	private float thirdPersonStunElapsed;

	private bool stunFromSlip;

	private bool? thirdPersonAtStunStart;

	private const float RadioExerciseBlendDuration = 0.7f;

	private float _radioExerciseBlend;

	private bool _radioExerciseExiting;

	private float _lastShowtimeSeconds;

	private float _lastShowtimeMusicSeconds;

	private EyeFollowComponent _showtimeEyes;

	private float _lastShowtimeDuration;

	private float _showtimeReturnAt;

	private int _radioExerciseBodyFrame = -1;

	private const int SingleBarUnitID = 3019;

	private const int ParallelBarsUnitID = 3021;

	private const float SportsCameraEnterDuration = 0.32f;

	private const float SportsCameraExitDuration = 0.3f;

	private const float SingleBarCycleDuration = 2.1f;

	private const float ParallelBarsCycleDuration = 2.8f;

	private const float SportsPositionSpring = 20f;

	private const float SportsRotationSpring = 14f;

	private const float SportsHeightSpring = 24f;

	private const float SportsHeightMaxLag = 0.075f;

	private const float SportsSecondaryHeightScale = 0.12f;

	private static readonly SportsCameraKey[] SingleBarCameraKeys = new SportsCameraKey[6]
	{
		new SportsCameraKey(0f, new Vector3(0f, -0.06f, -0.02f), new Vector3(-4f, 0f, 0f)),
		new SportsCameraKey(0.13f, new Vector3(0f, -0.025f, -0.005f), new Vector3(-9f, 0f, -0.4f)),
		new SportsCameraKey(0.39f, new Vector3(0f, 0.38f, 0.08f), new Vector3(-14f, 0f, 0f)),
		new SportsCameraKey(0.55f, new Vector3(0.006f, 0.4f, 0.08f), new Vector3(-11f, 0f, 0.5f)),
		new SportsCameraKey(0.87f, new Vector3(0f, -0.045f, -0.025f), new Vector3(1.5f, 0f, 0f)),
		new SportsCameraKey(1f, new Vector3(0f, -0.06f, -0.02f), new Vector3(-4f, 0f, 0f))
	};

	private static readonly SportsCameraKey[] ParallelBarsCameraKeys = new SportsCameraKey[6]
	{
		new SportsCameraKey(0f, new Vector3(0f, 0.16f, 0.02f), new Vector3(1f, 0f, -0.4f)),
		new SportsCameraKey(0.24f, new Vector3(0.018f, -0.1f, 0.08f), new Vector3(8f, 0f, 1.1f)),
		new SportsCameraKey(0.42f, new Vector3(0f, -0.17f, 0.11f), new Vector3(12f, 0f, 0f)),
		new SportsCameraKey(0.68f, new Vector3(-0.012f, -0.02f, 0.07f), new Vector3(6f, 0f, -0.8f)),
		new SportsCameraKey(0.84f, new Vector3(0f, 0.16f, 0.02f), new Vector3(1f, 0f, -0.4f)),
		new SportsCameraKey(1f, new Vector3(0f, 0.16f, 0.02f), new Vector3(1f, 0f, -0.4f))
	};

	private static readonly SportsCameraKey[] SingleBarMountKeys = new SportsCameraKey[5]
	{
		new SportsCameraKey(0f, Vector3.zero, Vector3.zero),
		new SportsCameraKey(0.16f, new Vector3(0f, -0.035f, 0.015f), new Vector3(-3f, 0f, 0f)),
		new SportsCameraKey(0.52f, new Vector3(0f, 0.045f, 0.055f), new Vector3(-8f, 0f, -0.3f)),
		new SportsCameraKey(0.76f, new Vector3(0f, 0.008f, 0.015f), new Vector3(2.2f, 0f, 0.15f)),
		new SportsCameraKey(1f, Vector3.zero, Vector3.zero)
	};

	private static readonly SportsCameraKey[] ParallelBarsMountKeys = new SportsCameraKey[5]
	{
		new SportsCameraKey(0f, Vector3.zero, Vector3.zero),
		new SportsCameraKey(0.18f, new Vector3(0f, -0.045f, 0.04f), new Vector3(6f, 0f, 0f)),
		new SportsCameraKey(0.54f, new Vector3(0f, 0.035f, 0.025f), new Vector3(-3f, 0f, 0.3f)),
		new SportsCameraKey(0.78f, new Vector3(0f, -0.008f, 0.008f), new Vector3(1.6f, 0f, -0.15f)),
		new SportsCameraKey(1f, Vector3.zero, Vector3.zero)
	};

	private static readonly SportsCameraKey[] SportsDismountKeys = new SportsCameraKey[6]
	{
		new SportsCameraKey(0f, Vector3.zero, Vector3.zero),
		new SportsCameraKey(0.14f, new Vector3(0f, 0.008f, 0.025f), new Vector3(3f, 0f, 0f)),
		new SportsCameraKey(0.52f, new Vector3(0f, -0.01f, 0.055f), new Vector3(5f, 0f, 0f)),
		new SportsCameraKey(0.76f, new Vector3(0f, -0.045f, 0.025f), new Vector3(3.5f, 0f, 0f)),
		new SportsCameraKey(0.9f, new Vector3(0f, 0.009f, 0.006f), new Vector3(-1.2f, 0f, 0f)),
		new SportsCameraKey(1f, Vector3.zero, Vector3.zero)
	};

	private Vector3 _playgroundStandingRootOffset;

	private bool _hasPlaygroundStandingBase;

	private Transform _sportsHeightAnchor;

	private Transform _sportsSecondEye;

	private float _sportsEyeHeightOffset;

	private float _sportsBaseHeight;

	private float _sportsHeightVelocity;

	private bool _sportsHeightReady;

	private Transform _playgroundWrittenAnchor;

	private Vector3 _playgroundAnchorPosition;

	private Quaternion _playgroundAnchorRotation;

	private ulong _sportsCameraEquipmentUID;

	private bool _sportsEntryCaptured;

	private Vector3 _sportsBlendPosition;

	private Quaternion _sportsBlendRotation;

	private float _sportsCameraElapsed;

	private Vector3 _sportsLastPosition;

	private Quaternion _sportsLastRotation;

	private Vector3 _sportsMotionOffset;

	private Vector3 _sportsMotionVelocity;

	private Vector3 _sportsMotionAngles;

	private Vector3 _sportsAngularVelocity;

	private bool _sportsCameraExiting;

	private bool _sportsCameraParallel;

	private float _sportsExitElapsed;

	private const float ShowtimeIntensity = 0.6f;

	private const float ShowtimeDistanceScale = 0.85f;

	private const float TeacherShowtimeDistanceMultiplier = 1.44f;

	private const float ShowtimeSideOrbitScale = 2.25f;

	private const float ShowtimeTurnLead = 0.18f;

	private const float ShowtimeTurnSeconds = 0.32f;

	private static readonly AnimationCurve ShowtimeTurn = new AnimationCurve(new Keyframe(-0.18f, 0f), new Keyframe(0f, 0.09f, 1.05f, 1.05f), new Keyframe(0.32f, 1f));

	private const float ShowtimeReturnSeconds = 0.8f;

	private static readonly AnimationCurve ShowtimeCloseness = new AnimationCurve(new Keyframe(0.025f, 0.6f), new Keyframe(1.375f, 0.28f), new Keyframe(1.847f, 0.36f, 0.34f, 0.34f), new Keyframe(2.351f, 0.72f), new Keyframe(2.821f, 0.66f, -0.23f, -0.23f), new Keyframe(3.721f, 0.23f), new Keyframe(4.659f, 0.29f, 0.16f, 0.16f), new Keyframe(5.637f, 0.68f), new Keyframe(6.529f, 0.34f, -0.43f, -0.43f), new Keyframe(6.995f, 0.2f), new Keyframe(7.467f, 0.84f), new Keyframe(7.933f, 0.77f, -0.25f, -0.25f), new Keyframe(8.869f, 0.31f), new Keyframe(9.345f, 0.34f, 0.14f, 0.14f), new Keyframe(10.527f, 0.7f), new Keyframe(11.215f, 0.21f), new Keyframe(11.921f, 0.26f, 0.15f, 0.15f), new Keyframe(12.657f, 0.55f), new Keyframe(14.025f, 0.38f, -0.12f, -0.12f), new Keyframe(15f, 0.31f));

	private static readonly AnimationCurve ShowtimeSideDegrees = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(1.375f, -7f, -9f, -9f), new Keyframe(2.351f, -18f), new Keyframe(3.721f, -10f, 8f, 8f), new Keyframe(4.659f, 4f, 11f, 11f), new Keyframe(5.637f, 17f), new Keyframe(6.995f, 13f, -6f, -6f), new Keyframe(7.501f, 0f, -12f, -12f), new Keyframe(8.449f, -16f), new Keyframe(9.807f, -6f, 9f, 9f), new Keyframe(10.527f, 9f, 11f, 11f), new Keyframe(11.215f, 15f), new Keyframe(12.657f, 3f, -6f, -6f), new Keyframe(13.553f, -4f), new Keyframe(15f, 0f));

	private static readonly AnimationCurve ShowtimeOpeningArc = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.943f, 32f), new Keyframe(1.847f, 0f));

	private static readonly AnimationCurve ShowtimeDollyStops = BuildShowtimeAccents((0.025f, 0.025f, 0.62f), (0.483f, 0.24f, 0.15f), (0.943f, 0.24f, -0.5f), (1.847f, 0.31f, 0.19f), (2.099f, 0.18f, -0.47f), (2.351f, 0.18f, 0.8f), (2.821f, 0.27f, 0.27f), (3.761f, 0.23f, -0.6f), (4.439f, 0.2f, 0.23f), (4.913f, 0.24f, -0.4f), (5.637f, 0.19f, 0.75f), (6.105f, 0.27f, 0.22f), (6.995f, 0.29f, -0.27f), (7.247f, 0.19f, -0.78f), (7.501f, 0.17f, 0.86f), (7.975f, 0.26f, 0.35f), (8.449f, 0.22f, -0.51f), (9.469f, 0.2f, 0.63f), (9.853f, 0.21f, -0.36f), (10.073f, 0.16f, 0.14f), (10.527f, 0.24f, 0.45f), (11.001f, 0.19f, 0.76f), (11.215f, 0.18f, -0.83f), (11.681f, 0.28f, -0.24f), (12.197f, 0.25f, 0.23f), (12.657f, 0.21f, 0.61f), (13.089f, 0.26f, -0.34f), (13.807f, 0.32f, 0.14f), (14.527f, 0.4f, 0f));

	private static readonly AnimationCurve ShowtimeBankDegrees = BuildShowtimeAccents((0.439f, 0.18f, 13f), (0.915f, 0.28f, 4f), (1.375f, 0.17f, -14f), (1.847f, 0.25f, -3f), (2.557f, 0.22f, -9f), (3.249f, 0.2f, 15f), (3.721f, 0.29f, 3f), (4.183f, 0.19f, -13f), (4.659f, 0.31f, -5f), (5.121f, 0.19f, 14f), (5.593f, 0.27f, 6f), (6.061f, 0.2f, -15f), (6.529f, 0.29f, -3f), (6.995f, 0.24f, 7f), (7.467f, 0.19f, -21f), (7.933f, 0.28f, -6f), (8.403f, 0.21f, 14f), (8.869f, 0.28f, 4f), (9.345f, 0.21f, -12f), (9.807f, 0.27f, -4f), (10.279f, 0.2f, 10f), (10.743f, 0.24f, 3f), (11.215f, 0.21f, 17f), (11.681f, 0.28f, 1f), (12.151f, 0.24f, -10f), (12.619f, 0.28f, -4f), (13.089f, 0.24f, 8f), (13.553f, 0.32f, 2f), (14.495f, 0.4f, 0f));

	private float _showtimeFaceSeconds = -1f;

	private Vector3 _showtimeFaceOffset;

	private Vector3 _showtimeFaceVelocity;

	private int _showtimeFramingFrame = -1;

	private readonly Ray[] _showtimeSightRays = new Ray[6];

	private readonly float[] _showtimeSightDistances = new float[6];

	private readonly List<Renderer> _showtimeCandidateRenderers = new List<Renderer>();

	private readonly List<Renderer> _showtimeHiddenRenderers = new List<Renderer>();

	private float playerSizeFactor = 1f;

	private Transform scaledMouth;

	private Vector3 mouthBasePosition;

	private Vector3 mouthBaseScale;

	private CinemachineVirtualCamera scaledLens;

	private float baseNearClip;

	private const float StunHitSnapEnd = 0.075f;

	private const float StunHitLagEnd = 0.2f;

	private const float StunHitCounterEnd = 0.48f;

	private const float StunHitRecoilEnd = 0.78f;

	private const float StunDizzyAmount = 7.8f;

	private const float StunDizzyScale = 0.575f;

	private bool _stunHitCameraActive;

	private Transform _stunHitCameraTarget;

	private Quaternion _stunHitStartRotation;

	private Quaternion _stunHitBaseRotation;

	private float _stunHitElapsed;

	private float _stunHitDuration;

	private Transform _stunHitWrittenAnchor;

	private Quaternion _stunHitAnchorRotation;

	private Vector3 _stunHitAnchorPosition;

	public Camera MainCamera
	{
		get
		{
			if (MonoSingletonT<SceneManager>.IsSingletonActive())
			{
				return MonoSingletonT<SceneManager>.Instance.CameraCtr?.MainCamera;
			}
			return null;
		}
	}

	public CinemachineVirtualCamera VirtualCamera
	{
		get
		{
			if (MonoSingletonT<SceneManager>.IsSingletonActive())
			{
				return MonoSingletonT<SceneManager>.Instance.CameraCtr?.VirtualCamera;
			}
			return null;
		}
	}

	private static float BedViewTransitionDuration => Mathf.Max(0.01f, ConfigManager.MovementSetting.bedTransitionDuration);

	private static float BedViewMinPitch => Mathf.Clamp(ConfigManager.MovementSetting.bedMinPitch, -89f, 0f);

	private static float BedViewMaxPitch => Mathf.Clamp(ConfigManager.MovementSetting.bedMaxPitch, BedViewMinPitch, 0f);

	private static float BedViewSideLimit => Mathf.Clamp(ConfigManager.MovementSetting.bedSideLimit, 1f, 45f);

	private static float BedViewSoftEdge => Mathf.Clamp(ConfigManager.MovementSetting.bedSoftEdge, 0.1f, 0.95f);

	private static float BedViewRestPitch => Mathf.Clamp(ConfigManager.MovementSetting.bedInitialPitch, BedViewMinPitch, BedViewMaxPitch);

	private static float BedViewArcHeightFactor => Mathf.Clamp01(ConfigManager.MovementSetting.bedArcHeightFactor);

	private static float BedViewMaxArcHeight => Mathf.Max(0f, ConfigManager.MovementSetting.bedMaxArcHeight);

	private static float BedViewRotationLead => Mathf.Clamp(ConfigManager.MovementSetting.bedRotationLead, 0f, 0.24f);

	internal bool IsLocalThirdPersonView
	{
		get
		{
			if (!isSpectatorView)
			{
				Unit unit = base.owner;
				if (unit != null && unit.isLocalPlayer)
				{
					if (!(lastRenderedExerciseBlend > 0f))
					{
						if (_cmThirdPersonFollow != null && _cmThirdPersonFollow.IsValid)
						{
							return _cmThirdPersonFollow.CameraDistance > 0f;
						}
						return false;
					}
					return true;
				}
			}
			return false;
		}
	}

	internal bool UsesThirdPersonStunView => thirdPersonAtStunStart ?? IsLocalThirdPersonView;

	public Vector2 ComputerLookAngles => new Vector2(_cameraYawOffset, _cameraTargetPitch);

	internal static Vector2 ComputerLookHalfAngles => new Vector2(Mathf.Clamp(ConfigManager.PlayerEffectSetting.computerGameLookYaw, 1f, 60f), Mathf.Clamp(ConfigManager.PlayerEffectSetting.computerGameLookPitch, 1f, 60f));

	public float ViewPitch => _cameraTargetPitch;

	internal bool IsRadioExerciseChaseView
	{
		get
		{
			if (_radioExerciseBlend > 0f)
			{
				return base.owner?.IsStudent ?? false;
			}
			return false;
		}
	}

	internal static float ShowtimeReturnDuration
	{
		get
		{
			if (!SettingManager.CameraMotionEnabled)
			{
				return 0.9f;
			}
			return 0.8f;
		}
	}

	public void PlayBananaSlipCamera()
	{
		if (base.owner != null && base.owner.isLocalPlayer && !isSpectatorView && !UsesThirdPersonStunView && !(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			CancelBananaSlipCamera();
			CancelPostureTransition();
			ResetCameraPrediction();
			Transform follow = VirtualCamera.Follow;
			_bananaStandingLocalPosition = base.owner.transform.InverseTransformPoint(follow.position);
			_bananaStartViewRotation = follow.rotation;
			_bananaSlipForward = Vector3.ProjectOnPlane(follow.forward, Vector3.up).normalized;
			if (_bananaSlipForward.sqrMagnitude < 0.001f)
			{
				_bananaSlipForward = Quaternion.Euler(0f, GetMovementBasisYaw(), 0f) * Vector3.forward;
			}
			float num = follow.position.y - base.owner.Position.y;
			float num2 = (base.owner.IsTeacher ? 0.6f : 0.38f);
			_bananaSeatDrop = Mathf.Clamp(num - num2, 0.3f, 1.25f);
			_bananaTime = (_bananaRiseTime = (_bananaStunDuration = 0f));
			_bananaRising = false;
			_bananaTimeout = Mathf.Max(0.76f, base.owner.IsTeacher ? ConfigManager.TeacherSetting.teacherStunDuration : ConfigManager.TeacherSetting.studentStunDuration) + 2f;
			_bananaSlipActive = true;
			_bananaSlipControlsLocked = true;
		}
	}

	private bool ApplyBananaSlipCamera(Transform target, float deltaTime)
	{
		if (!_bananaSlipActive)
		{
			return false;
		}
		if (isSpectatorView || base.owner.IsDead || base.owner.GetComponent<BeCatchedComponent>()?.catcher != null)
		{
			CancelBananaSlipCamera();
			return false;
		}
		float num = Mathf.Max(0f, deltaTime);
		_bananaTime += num;
		bool isStun = base.owner.IsStun;
		float num2 = ((!base.owner.IsTeacher) ? (base.owner.GetComponent<StudentStunComponent>()?.RemainingStunTime ?? 0f) : (base.owner.GetComponent<TeacherStunComponent>()?.RemainingStunTime ?? 0f));
		if (!isStun || _bananaTime >= _bananaTimeout)
		{
			CancelBananaSlipCamera();
			return false;
		}
		if (_bananaStunDuration <= 0f)
		{
			_bananaStunDuration = Mathf.Max(0.001f, _bananaTime + num2);
		}
		if (!_bananaRising && _bananaTime >= 0.76f && num2 <= 0.42f)
		{
			_bananaRising = true;
		}
		_bananaSlipControlsLocked = true;
		EvaluateBananaCameraMotion(Time.time, _bananaTime, num2, _bananaStunDuration, _bananaSeatDrop, _bananaRising, out var offset, out var angles);
		Quaternion quaternion = _bananaStartViewRotation;
		float t = 0f;
		if (_bananaRising)
		{
			_bananaRiseTime = GetBananaRiseTime(num2);
			float num3 = Mathf.Clamp01(_bananaRiseTime / 0.42f);
			quaternion = Quaternion.Euler(_cameraTargetPitch, _cameraTargetYaw, 0f);
			if (!IsCameraLimited())
			{
				Vector3 rotation = base.owner.Rotation;
				rotation.y = _cameraTargetYaw;
				base.owner.SetRotation(rotation);
			}
			t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.42f, _bananaRiseTime));
			if (num3 >= 1f)
			{
				CancelBananaSlipCamera();
				return false;
			}
		}
		Vector3 position = target.position;
		Vector3 obj = base.owner.transform.TransformPoint(_bananaStandingLocalPosition);
		Vector3 a = obj + Vector3.up * offset.y + _bananaSlipForward * offset.z;
		a = Vector3.Lerp(a, position, t);
		Vector3 vector5 = Vector3.Lerp(obj, position, t);
		Vector3 position2 = vector5 + ConstrainCameraOffset(vector5, a - vector5);
		Quaternion rotation2 = quaternion * Quaternion.Euler(angles);
		_bananaWrittenAnchor = target;
		_bananaAnchorPosition = target.localPosition;
		_bananaAnchorRotation = target.localRotation;
		target.position = position2;
		target.rotation = rotation2;
		return true;
	}

	private static void EvaluateBananaCameraMotion(float noiseTime, float elapsed, float remaining, float duration, float drop, bool rising, out Vector3 offset, out Vector3 angles)
	{
		float num = 1f;
		if (rising)
		{
			float num2 = Mathf.Clamp01(GetBananaRiseTime(remaining) / 0.42f);
			num = 1f - Mathf.SmoothStep(0f, 1f, num2);
			offset = new Vector3(0f, 0f - drop, -0.38f) * num;
			angles = new Vector3(Mathf.Sin(num2 * MathF.PI) * 9f, 0f, 0f);
		}
		else
		{
			EvaluateBananaSlipPose(elapsed, drop, out offset, out angles);
		}
		EvaluateBananaSitSway(noiseTime, elapsed, remaining, duration, out var offset2, out var angles2);
		offset += offset2 * num;
		angles += angles2 * num;
	}

	private static void EvaluateBananaSlipPose(float time, float drop, out Vector3 offset, out Vector3 angles)
	{
		float y;
		float z;
		float x;
		float z2;
		if (time < 0.18f)
		{
			float num = Mathf.Clamp01(time / 0.18f);
			float num2 = 1f - Mathf.Pow(1f - num, 3f);
			y = 0.045f * num2;
			z = -0.24f * num2;
			x = -48f * num2;
			z2 = -3f * num2;
		}
		else if (time < 0.46f)
		{
			float num3 = Mathf.Clamp01((time - 0.18f) / 0.28f);
			float t = num3 * num3;
			y = Mathf.Lerp(0.045f, 0f - drop, t);
			z = Mathf.Lerp(-0.24f, -0.38f, Mathf.SmoothStep(0f, 1f, num3));
			x = Mathf.Lerp(-48f, -16f, t);
			z2 = Mathf.Lerp(-3f, -1f, t);
		}
		else if (time < 0.5f)
		{
			float t2 = Mathf.Clamp01((time - 0.46f) / 0.03999999f);
			y = Mathf.Lerp(0f - drop, 0f - drop - 0.025f, t2);
			z = -0.38f;
			x = Mathf.Lerp(-16f, 7f, Mathf.SmoothStep(0f, 1f, t2));
			z2 = Mathf.Lerp(-1f, 0f, t2);
		}
		else if (time < 0.57f)
		{
			float t3 = Mathf.SmoothStep(0f, 1f, (time - 0.5f) / 0.06999999f);
			y = Mathf.Lerp(0f - drop - 0.025f, 0f - drop + 0.035f, t3);
			z = -0.38f;
			x = Mathf.Lerp(7f, -3f, t3);
			z2 = 0f;
		}
		else
		{
			float t4 = Mathf.SmoothStep(0f, 1f, (time - 0.57f) / 0.19f);
			y = Mathf.Lerp(0f - drop + 0.035f, 0f - drop, t4);
			z = -0.38f;
			x = Mathf.Lerp(-3f, 0f, t4);
			z2 = 0f;
		}
		offset = new Vector3(0f, y, z);
		angles = new Vector3(x, 0f, z2);
	}

	private static float GetBananaRiseTime(float remaining)
	{
		return Mathf.Clamp(0.42f - remaining, 0f, 0.42f);
	}

	private static void EvaluateBananaSitSway(float noiseTime, float time, float remaining, float duration, out Vector3 offset, out Vector3 angles)
	{
		if (time <= 0.76f || remaining <= 0f || duration <= 0f)
		{
			offset = (angles = Vector3.zero);
			return;
		}
		float num = time - 0.76f;
		float num2 = Mathf.SmoothStep(0f, 1f, num / 0.45f);
		offset = new Vector3(0f, Mathf.Sin(num * 2.4f) * 0.0025f * num2, 0f);
		angles = EvaluateStunDizzySway(noiseTime, num, remaining, duration) * num2;
	}

	private void RestoreBananaSlipAnchor()
	{
		if (_bananaWrittenAnchor != null)
		{
			_bananaWrittenAnchor.localPosition = _bananaAnchorPosition;
			_bananaWrittenAnchor.localRotation = _bananaAnchorRotation;
		}
		_bananaWrittenAnchor = null;
	}

	public void CancelBananaSlipCamera()
	{
		CancelStunHitCamera();
		RestoreBananaSlipAnchor();
		_bananaSlipActive = false;
		_bananaSlipControlsLocked = false;
		_bananaRising = false;
	}

	internal Vector2 GetLookSensitivity(eCmdType axis)
	{
		if (!MonoSingletonT<InputManager>.Instance.LookAxisFromGamepad(axis))
		{
			return _lookSensitivityMouse;
		}
		return _lookSensitivityController * MonoSingletonT<InputManager>.Instance.GetGamepadLookGain(axis);
	}

	public void ShowStunHitEffect(bool fromSlip = false)
	{
		if (base.owner.isLocalPlayer && base.IsActive && !isSpectatorView)
		{
			bool usesThirdPersonStunView = UsesThirdPersonStunView;
			if (!thirdPersonAtStunStart.HasValue)
			{
				stunExerciseBlend = lastRenderedExerciseBlend;
			}
			thirdPersonAtStunStart = usesThirdPersonStunView;
			stunViewDuration = GetStunHitRemainingTime();
			thirdPersonStunElapsed = 0f;
			stunFromSlip = fromSlip;
			if (usesThirdPersonStunView)
			{
				ConfigManager.CombatFeedbackSetting.stunHit.Play();
			}
			else
			{
				PlayStunHitCamera();
			}
			AttachStunStars(usesThirdPersonStunView);
		}
	}

	private void AttachStunStars(bool thirdPerson)
	{
		if (loadingStunHitEffect || (stunHitEffect != null && stunHitEffect.gameObject.activeInHierarchy && stunHitEffect.OwerUID == base.owner.UID && stunHitEffect.m_uID == stunHitEffectUID))
		{
			return;
		}
		stunHitEffect = null;
		Camera mainCamera = MainCamera;
		if (mainCamera == null)
		{
			return;
		}
		loadingStunHitEffect = true;
		int version = stunHitEffectVersion;
		Transform anchor = mainCamera.transform;
		Vector3 pos = Vector3.forward * Mathf.Max(0.6f, mainCamera.nearClipPlane + 0.05f);
		if (thirdPerson)
		{
			anchor = base.owner.GetPartRoot(EUnitPartType.HeadEffect);
			pos = Vector3.zero;
			if (anchor == null)
			{
				anchor = base.owner.transform;
				pos = Vector3.up;
			}
		}
		SingletonT<FxManager>.Instance.SpawnFx(100004, pos, Vector3.zero, base.owner.UID, anchor, (FxInstance fx) =>
		{
			if (version != stunHitEffectVersion || !base.IsActive || anchor == null)
			{
				SingletonT<FxManager>.Instance.RecycleFx(fx);
			}
			else
			{
				loadingStunHitEffect = false;
				stunHitEffect = fx;
				stunHitEffectUID = fx.m_uID;
				fx.SetStunLifetime(-1f);
				fx.transform.localRotation = Quaternion.identity;
			}
		});
	}

	public void ClearStunHitEffect()
	{
		CancelStunHitCamera();
		stunExerciseBlend = 0f;
		thirdPersonAtStunStart = null;
		ReleaseStunStars();
	}

	private void ReleaseStunStars()
	{
		stunHitEffectVersion++;
		loadingStunHitEffect = false;
		if (stunHitEffect != null && stunHitEffect.OwerUID == base.owner.UID && stunHitEffect.m_uID == stunHitEffectUID)
		{
			SingletonT<FxManager>.Instance.RecycleFx(stunHitEffect);
		}
		stunHitEffect = null;
		stunHitEffectUID = 0uL;
	}

	public override void OnResetData()
	{
		base.OnResetData();
		lastRenderedExerciseBlend = 0f;
		CancelBananaSlipCamera();
		ResetComputerGameFov();
		ClearStunHitEffect();
		isSpectatorView = false;
		RestoreBodyRenderPosition();
		CancelPostureTransition();
		RestoreCameraAnchorBasePositions();
		if (base.owner.IsStudent && cameraPos_Stand != null)
		{
			ChangeFollow(cameraPos_Stand);
		}
		ResetCameraPrediction();
	}

	public override void OnActive()
	{
		base.OnActive();
		lastRenderedExerciseBlend = 0f;
		ClearStunHitEffect();
		isSpectatorView = false;
		RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
		CinemachineCore.CameraUpdatedEvent.AddListener(OnShowtimeCameraUpdated);
		RenderPipelineManager.endCameraRendering += OnEndCameraRendering;
		MsgCenter.Register<eCmdType, float>(150, GetAxisInput);
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
	}

	public override void OnPassive()
	{
		OnPlayerSizeChanged(1f, null, default, smooth: false);
		base.OnPassive();
		CancelBananaSlipCamera();
		ResetComputerGameFov();
		_modelBindVersion++;
		RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
		CinemachineCore.CameraUpdatedEvent.RemoveListener(OnShowtimeCameraUpdated);
		RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
		RestoreBodyRenderPosition();
		CancelPostureTransition();
		RestoreCameraAnchorBasePositions();
		ClearStunHitEffect();
		MsgCenter.UnRegister(150, this);
		MsgCenter.UnRegister(1001, this);
		_forceComp = null;
		_lastSmoothedTarget = null;
		ResetCameraPrediction();
	}

	public override async void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		if (base.owner.isLocalPlayer && stunStarsAsset == null)
		{
			stunStarsAsset = AssetsMgr.LoadAsync<GameObject>(Tables.TbFx.Get(100004).AssetPath);
		}
		CancelBananaSlipCamera();
		ResetComputerGameFov();
		RestoreBodyRenderPosition();
		CancelPostureTransition();
		RestoreCameraAnchorBasePositions();
		int bindVersion = ++_modelBindVersion;
		await UniTask.WaitUntil(() => bindVersion != _modelBindVersion || VirtualCamera != null);
		if (bindVersion != _modelBindVersion || base.owner == null || !base.owner.isActived)
		{
			return;
		}
		_cmThirdPersonFollow = VirtualCamera.GetCinemachineComponent<Cinemachine3rdPersonFollow>();
		if ((bool)_cmThirdPersonFollow)
		{
			_cmThirdPersonFollow.CameraDistance = _followDistance * _followFac;
		}
		config = obj.GetComponent<CharacterObject>();
		Animator componentInChildren = obj.GetComponentInChildren<Animator>(includeInactive: true);
		_bodyRenderRoot = ((componentInChildren != null && componentInChildren.transform != obj.transform) ? componentInChildren.transform : null);
		_carryComponent = base.owner.GetComponent<BeCatchedComponent>();
		headForwardTrans = obj.GetPart(EUnitPartType.HeadPosition);
		if (base.owner.IsStudent)
		{
			cameraPos_Stand = obj.GetPart(EUnitPartType.Part1);
			cameraPos_Sit = obj.GetPart(EUnitPartType.Part2);
			cameraPos_Sit_NoDrawer = obj.GetPart(EUnitPartType.Part6);
			cameraPos_Catch = obj.GetPart(EUnitPartType.Part4);
			cameraPos_Crawl = obj.GetPart(EUnitPartType.Part5);
		}
		_forceComp = base.owner.GetComponent<ForceComponent>();
		_inputComp = base.owner.GetComponent<InputComponent>();
		_lastSmoothedTarget = null;
		ResetCameraPrediction();
		RecordCameraAnchorBasePositions();
		RecordPlaygroundCameraBase();
		RefreshCameraPos();
		if (base.owner.isLocal)
		{
			base.owner.SetPlayerLayer();
		}
		SetFromSetting();
		if (!base.owner.isLocalPlayer || !base.owner.IsStun)
		{
			return;
		}
		bool? flag = thirdPersonAtStunStart;
		if (flag.HasValue)
		{
			bool valueOrDefault = flag == true;
			if (!valueOrDefault && !stunFromSlip && !_stunHitCameraActive)
			{
				PlayStunHitCamera(resume: true);
			}
			AttachStunStars(valueOrDefault);
		}
		else
		{
			ShowStunHitEffect();
		}
	}

	public void ChangeCameraPos(bool isStand)
	{
		if (base.owner.IsStudent)
		{
			Transform transform = (isStand ? cameraPos_Stand : GetSitCameraPos());
			if (VirtualCamera != null && transform != null)
			{
				ChangeFollow(transform);
			}
		}
	}

	private Transform GetSitCameraPos()
	{
		if (base.owner.currentSitUnit?.GetComponent<ToiletComponent>() == null)
		{
			return cameraPos_Sit;
		}
		return cameraPos_Sit_NoDrawer;
	}

	public void RefreshCameraPos(bool smoothCrawlTransition = false)
	{
		if (base.owner == null || !base.owner.isActived || !base.owner.isLocalPlayer || !base.owner.IsStudent || isSpectatorView)
		{
			return;
		}
		int num = base.owner.CurState();
		Transform sitCameraPos = cameraPos_Stand;
		switch (num)
		{
		case 107:
			sitCameraPos = cameraPos_Sit;
			break;
		case 100:
			sitCameraPos = GetSitCameraPos();
			break;
		case 0:
		case 1:
		{
			StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
			if (component != null && component.IsCrawling)
			{
				sitCameraPos = cameraPos_Crawl;
			}
			break;
		}
		}
		if (sitCameraPos != null)
		{
			ChangeFollow(sitCameraPos, smoothCrawlTransition);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		OnPlayerSizeChanged(1f, null, default, smooth: false);
		base.OnDisBindObj(obj);
		lastRenderedExerciseBlend = 0f;
		CancelStunHitCamera();
		ReleaseStunStars();
		CancelBananaSlipCamera();
		ResetComputerGameFov();
		RestoreBodyRenderPosition();
		CancelPostureTransition();
		RestoreCameraAnchorBasePositions();
		_modelBindVersion++;
		if (VirtualCamera != null && (VirtualCamera.Follow == cameraPos_Stand || VirtualCamera.Follow == cameraPos_Sit || VirtualCamera.Follow == cameraPos_Sit_NoDrawer || VirtualCamera.Follow == cameraPos_Crawl || VirtualCamera.Follow == cameraPos_Catch || (config != null && config.TargetObj != null && VirtualCamera.Follow == config.TargetObj.transform)))
		{
			ChangeFollow(null);
		}
		cameraPos_Stand = null;
		cameraPos_Sit = null;
		cameraPos_Sit_NoDrawer = null;
		cameraPos_Catch = null;
		cameraPos_Crawl = null;
		_bodyRenderRoot = null;
		_carryComponent = null;
		_forceComp = null;
		_inputComp = null;
		config = null;
		headForwardTrans = null;
		_hasStandAnchorBase = false;
		_hasSitAnchorBase = false;
		_hasSitNoDrawerAnchorBase = false;
		_hasCrawlAnchorBase = false;
		_hasTargetAnchorBase = false;
		_lastSmoothedTarget = null;
		ResetCameraPrediction();
	}

	public void ChangeCameraRot(Vector3 rotation)
	{
		if ((bool)VirtualCamera && (bool)VirtualCamera.Follow)
		{
			_cameraTargetPitch = rotation.x;
			_cameraTargetYaw = rotation.y + 180f;
		}
	}

	public void ApplyElevatorTransfer(Vector3 positionDelta, float yawDelta)
	{
		CancelBananaSlipCamera();
		CancelPostureTransition();
		ResetCameraPrediction();
		Transform transform = ((VirtualCamera != null) ? VirtualCamera.Follow : null);
		if (transform != null && TryGetCameraAnchorBaseLocalPos(transform, out var baseLocalPos))
		{
			transform.localPosition = baseLocalPos;
		}
		_cameraTargetYaw += yawDelta;
		CinemachineVirtualCamera virtualCamera = VirtualCamera;
		if (!(virtualCamera == null))
		{
			if (virtualCamera.Follow != null)
			{
				virtualCamera.OnTargetObjectWarped(virtualCamera.Follow, positionDelta);
			}
			virtualCamera.PreviousStateIsValid = false;
		}
	}

	public void ChangeToSpectatorView(Unit targetUnit)
	{
		CharacterObject characterObject = targetUnit.model as CharacterObject;
		if (characterObject != null && VirtualCamera != null)
		{
			ChangeFollow(characterObject.TargetObj.transform);
		}
		isSpectatorView = true;
		MsgCenter.Broadcast(MsgID.OnChangeSpectatorState, argument0: true, targetUnit.UID);
	}

	public void ChangeToSelfView()
	{
		CharacterObject characterObject = MonoSingletonT<UnitManager>.Instance.localPlayer.model as CharacterObject;
		if (characterObject != null && VirtualCamera != null)
		{
			ChangeFollow(characterObject.TargetObj.transform);
		}
		isSpectatorView = false;
		RefreshCameraPos();
		MsgCenter.Broadcast(MsgID.OnChangeSpectatorState, argument0: false, 0uL);
	}

	public void ChangeToWatchView(Transform watchPos, Transform headPosition)
	{
		if (!(watchPos == null) && !(headPosition == null) && !(VirtualCamera == null))
		{
			ChangeFollow(watchPos);
			Vector3 vector5 = headPosition.position - watchPos.position;
			if (vector5.sqrMagnitude > Mathf.Epsilon)
			{
				Vector3 vector6 = ((watchPos.parent != null) ? watchPos.parent.InverseTransformDirection(vector5) : vector5);
				float magnitude = new Vector2(vector6.x, vector6.z).magnitude;
				float target = Mathf.Atan2(vector6.x, vector6.z) * 57.29578f;
				float angle = (0f - Mathf.Atan2(vector6.y, magnitude)) * 57.29578f;
				float angle2 = Mathf.Atan2(vector5.x, vector5.z) * 57.29578f;
				_cameraTargetYaw = ClampAngle(angle2, -180f, 180f);
				_cameraTargetPitch = ClampAngle(angle, ConfigManager.MovementSetting.minPitch, ConfigManager.MovementSetting.maxPitch);
				_cameraYawOffset = Mathf.DeltaAngle(0f, target);
				_teacherWatchYawCenter = _cameraYawOffset;
			}
			teacher_isWatching = true;
		}
	}

	public async void ReBindCamera(Camera camera, CinemachineVirtualCamera vCamera)
	{
		if (!(camera != null) && !(vCamera != null))
		{
			return;
		}
		int bindVersion = _modelBindVersion;
		await UniTask.WaitUntil(() => bindVersion != _modelBindVersion || base.owner == null || !base.owner.isActived || base.owner.model != null);
		if (bindVersion == _modelBindVersion && base.owner != null && base.owner.isActived)
		{
			CharacterObject characterObject = base.owner.model as CharacterObject;
			if (characterObject != null && VirtualCamera != null)
			{
				CancelPostureTransition();
				ChangeFollow(characterObject.TargetObj.transform);
				RefreshCameraPos();
			}
		}
	}

	public bool IsCameraLimited()
	{
		if (base.owner.IsStudent)
		{
			int num = base.owner.CurState();
			if (num != 1 && num != 0 && num != 104)
			{
				return num != 202;
			}
			return false;
		}
		return false;
	}

	public bool IsCameraLocked()
	{
		if (_bananaSlipActive && _bananaSlipControlsLocked)
		{
			return true;
		}
		StudentItemUseComponent component = base.owner.GetComponent<StudentItemUseComponent>();
		if (component != null && component.IsItemUseCameraLocked)
		{
			return true;
		}
		if (base.owner.IsStun)
		{
			return true;
		}
		if (base.owner.CurState() == 102)
		{
			return true;
		}
		return false;
	}

	public bool IsMoveHeadState()
	{
		if (!base.owner.IsStudent)
		{
			return false;
		}
		int num = base.owner.CurState();
		if (num == 100 || num == 107)
		{
			return true;
		}
		return false;
	}

	private bool IsComputerGameViewActive(out ComputerStationComponent computer)
	{
		computer = base.owner?.GetComponent<StudentComputerControlComponent>()?.currentComputer;
		if (base.owner != null && base.owner.isLocalPlayer && base.owner.IsStudent && !isSpectatorView && !base.owner.IsStun && base.owner.CurState() == 100 && computer != null && computer.IsActive && computer.config != null && !computer.IsClassScreenLocked && computer.IsGameForeground && base.owner.currentSitUnit != null)
		{
			return computer.chair?.owner == base.owner.currentSitUnit;
		}
		return false;
	}

	public bool TryGetComputerScreenLook(out Vector3 screenCenter, out Vector2 centerAngles)
	{
		screenCenter = Vector3.zero;
		centerAngles = Vector2.zero;
		if (!IsComputerGameViewActive(out var computer) || computer.config.screenRenderer == null)
		{
			return false;
		}
		Vector3 center = computer.config.screenRenderer.bounds.center;
		if (!TryGetSeatedLookAngles(center, out centerAngles))
		{
			return false;
		}
		screenCenter = center;
		return true;
	}

	private bool TryGetSeatedLookAngles(Vector3 target, out Vector2 centerAngles)
	{
		centerAngles = default;
		if (cameraPos_Sit == null || VirtualCamera == null || VirtualCamera.Follow != cameraPos_Sit)
		{
			return false;
		}
		Vector3 vector5 = ((MainCamera != null) ? MainCamera.transform.position : cameraPos_Sit.position);
		Vector3 direction = target - vector5;
		if (direction.sqrMagnitude < 1E-06f)
		{
			return false;
		}
		if (cameraPos_Sit.parent != null)
		{
			direction = cameraPos_Sit.parent.InverseTransformDirection(direction);
		}
		centerAngles = new Vector2(Mathf.Atan2(direction.x, direction.z) * 57.29578f - 0f, (0f - Mathf.Atan2(direction.y, new Vector2(direction.x, direction.z).magnitude)) * 57.29578f);
		return true;
	}

	internal void BlendSeatedLookToward(Vector3 target, float fraction)
	{
		if (TryGetSeatedLookAngles(target, out var centerAngles))
		{
			_cameraYawOffset = Mathf.LerpAngle(_cameraYawOffset, centerAngles.x, fraction);
			float b = Mathf.Clamp(centerAngles.y, ConfigManager.MovementSetting.minPitch, ConfigManager.MovementSetting.maxPitch);
			_cameraTargetPitch = Mathf.Lerp(_cameraTargetPitch, b, fraction);
		}
	}

	private bool TryGetComputerLookCone(out Vector2 center, out Vector2 halfAngles)
	{
		center = Vector2.zero;
		halfAngles = Vector2.one;
		PlayerSetting playerSetting = ConfigManager.PlayerSetting;
		if (playerSetting == null || !playerSetting.computerGameLookLimit || !TryGetComputerScreenLook(out var _, out center))
		{
			return false;
		}
		center.y = Mathf.Clamp(center.y, ConfigManager.MovementSetting.minPitch, ConfigManager.MovementSetting.maxPitch);
		halfAngles = ComputerLookHalfAngles;
		return true;
	}

	private Vector2 GetComputerConeOffset(Vector2 center, Vector2 halfAngles)
	{
		return new Vector2(Mathf.DeltaAngle(center.x, _cameraYawOffset) / halfAngles.x, (_cameraTargetPitch - center.y) / halfAngles.y);
	}

	private void SetComputerConeOffset(Vector2 offset, Vector2 center, Vector2 halfAngles)
	{
		_cameraYawOffset = Mathf.DeltaAngle(0f, center.x + offset.x * halfAngles.x);
		_ = ConfigManager.PlayerSetting;
		_cameraTargetPitch = Mathf.Clamp(center.y + offset.y * halfAngles.y, ConfigManager.MovementSetting.minPitch, ConfigManager.MovementSetting.maxPitch);
	}

	private bool TryApplyComputerConeInput(Vector2 angleDelta)
	{
		if (!TryGetComputerLookCone(out var center, out var halfAngles))
		{
			return false;
		}
		Vector2 computerConeOffset = GetComputerConeOffset(center, halfAngles);
		Vector2 delta = new Vector2(angleDelta.x / halfAngles.x, angleDelta.y / halfAngles.y);
		Vector2 offset = ApplyLookConeInput(computerConeOffset, delta, ConfigManager.PlayerEffectSetting.computerGameLookSoftBoundary);
		SetComputerConeOffset(offset, center, halfAngles);
		return true;
	}

	public static Vector2 ApplyLookConeInput(Vector2 offset, Vector2 delta, float softBoundary)
	{
		float magnitude = offset.magnitude;
		if (magnitude > 1E-05f)
		{
			Vector2 vector5 = offset / magnitude;
			float num = Vector2.Dot(delta, vector5);
			if (num > 0f)
			{
				float num2 = Mathf.Clamp(softBoundary, 0.05f, 1f);
				float t = Mathf.Clamp01((1f - magnitude) / num2);
				float num3 = Mathf.SmoothStep(0f, 1f, t);
				delta -= vector5 * (num * (1f - num3));
			}
		}
		return Vector2.ClampMagnitude(offset + delta, Mathf.Max(1f, magnitude));
	}

	private void UpdateComputerLookCone(float deltaTime)
	{
		if (TryGetComputerLookCone(out var center, out var halfAngles))
		{
			Vector2 computerConeOffset = GetComputerConeOffset(center, halfAngles);
			if (!(computerConeOffset.sqrMagnitude <= 1f))
			{
				Vector2 current = Vector2.Scale(computerConeOffset, halfAngles);
				Vector2 target = Vector2.Scale(computerConeOffset.normalized, halfAngles);
				Vector2 vector5 = Vector2.MoveTowards(current, target, Mathf.Max(1f, ConfigManager.PlayerEffectSetting.computerGameLookReturnSpeed) * Mathf.Max(0f, deltaTime));
				SetComputerConeOffset(new Vector2(vector5.x / halfAngles.x, vector5.y / halfAngles.y), center, halfAngles);
			}
		}
	}

	private void UpdateComputerGameFov(float deltaTime)
	{
		CinemachineVirtualCamera virtualCamera = VirtualCamera;
		if (_computerZoomCamera != null && _computerZoomCamera != virtualCamera)
		{
			ResetComputerGameFov();
		}
		PlayerSetting playerSetting = ConfigManager.PlayerSetting;
		bool flag = playerSetting != null && IsComputerGameViewActive(out var _);
		IAimedMouthItem aimedMouthItem = (flag ? null : base.owner.GetComponent<MouthItemUseComponent>()?.AimedItem);
		bool flag2 = aimedMouthItem?.IsAiming ?? false;
		bool flag3 = flag | flag2;
		if (!(virtualCamera == null) && (flag3 || !(_computerZoomCamera == null)))
		{
			if (_computerZoomCamera == null)
			{
				_computerZoomCamera = virtualCamera;
				_computerZoomBaseFov = virtualCamera.m_Lens.FieldOfView;
			}
			float target = (flag ? Mathf.Clamp(ConfigManager.PlayerEffectSetting.computerGameFov, 1f, 179f) : (flag2 ? Mathf.Min(_computerZoomBaseFov, aimedMouthItem.AimFieldOfView) : _computerZoomBaseFov));
			float b = ((playerSetting == null) ? 90f : (flag3 ? ConfigManager.PlayerEffectSetting.computerGameZoomInSpeed : ConfigManager.PlayerEffectSetting.computerGameZoomOutSpeed));
			if (flag2)
			{
				b = aimedMouthItem.AimTransitionSpeed;
			}
			virtualCamera.m_Lens.FieldOfView = Mathf.MoveTowards(virtualCamera.m_Lens.FieldOfView, target, Mathf.Max(0.1f, b) * Mathf.Max(0f, deltaTime));
			if (!flag3 && Mathf.Approximately(virtualCamera.m_Lens.FieldOfView, _computerZoomBaseFov))
			{
				ResetComputerGameFov();
			}
		}
	}

	private void ResetComputerGameFov()
	{
		if (_computerZoomCamera != null)
		{
			_computerZoomCamera.m_Lens.FieldOfView = _computerZoomBaseFov;
		}
		_computerZoomCamera = null;
		_computerZoomBaseFov = 0f;
	}

	public override void OnLateUpdate(float iDt)
	{
		if (playerSizeFactor != 1f || scaledMouth != null || scaledLens != null)
		{
			RefreshSizeRig();
		}
		base.OnLateUpdate(iDt);
		ApplyCameraPoseLate(iDt);
	}

	public void ApplyCameraPoseLate(float iDt)
	{
		if (_lastPoseFrame == Time.frameCount)
		{
			return;
		}
		_lastPoseFrame = Time.frameCount;
		_radioExerciseBodyFrame = -1;
		RestoreBananaSlipAnchor();
		RestoreStunHitCameraAnchor();
		RestorePlaygroundCameraAnchor();
		RestoreBodyRenderPosition();
		_bodyPredictionOffset = Vector3.zero;
		if (!base.IsActive || base.owner == null || !base.owner.isActived || !base.owner.isLocalPlayer)
		{
			return;
		}
		UpdateComputerGameFov(iDt);
		UpdateComputerLookCone(iDt);
		if (!(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			Transform follow = VirtualCamera.Follow;
			bool flag = ApplyFollowPose(follow, iDt);
			if (_postureTransitionTarget == follow)
			{
				Vector3 position = follow.position;
				ApplyPostureTransition(follow, iDt);
				follow.position = position + ConstrainCameraOffset(position, follow.position - position);
			}
			if (flag)
			{
				ApplySportsCameraHandoff(follow, iDt);
			}
			UpdateRadioExerciseView(flag, follow, iDt);
		}
	}

	private bool ApplyFollowPose(Transform cameraTarget, float iDt)
	{
		if (TryGetCameraAnchorBaseLocalPos(cameraTarget, out var baseLocalPos))
		{
			cameraTarget.localPosition = baseLocalPos;
		}
		if (base.owner.IsStun || base.owner.IsDead || isSpectatorView)
		{
			CancelPlaygroundCamera();
		}
		if (base.owner.IsStun && thirdPersonAtStunStart == true)
		{
			thirdPersonStunElapsed += Mathf.Max(0f, iDt);
			return false;
		}
		bool cameraMotionEnabled = SettingManager.CameraMotionEnabled;
		if (cameraMotionEnabled)
		{
			if (ApplyBananaSlipCamera(cameraTarget, iDt))
			{
				return false;
			}
			if (ApplyStunHitCamera(cameraTarget, iDt))
			{
				return false;
			}
		}
		else
		{
			CancelBananaSlipCamera();
			CancelPlaygroundCamera();
			if (base.owner.IsStun)
			{
				cameraTarget.rotation = Quaternion.Euler(_cameraTargetPitch, GetMovementBasisYaw(), 0f);
				return false;
			}
		}
		TeacherStunComponent component = base.owner.GetComponent<TeacherStunComponent>();
		if (component != null && component.IsStunned)
		{
			return false;
		}
		if (cameraMotionEnabled && ApplySportsEquipmentCamera(cameraTarget, iDt))
		{
			Quaternion rotation = Quaternion.Euler(_cameraTargetPitch, base.owner.Rotation.y + _cameraYawOffset, 0f);
			Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			if ((bool)partRoot)
			{
				Vector3 position = cameraTarget.position;
				Quaternion rotation2 = cameraTarget.rotation;
				partRoot.rotation = rotation;
				cameraTarget.SetPositionAndRotation(position, rotation2);
			}
			base.owner.GetComponent<SyncTransformComponet>()?.TrySendHeadTransformSync(rotation.eulerAngles);
			return false;
		}
		if (IsCameraLimited())
		{
			if (base.owner.IsStun)
			{
				return false;
			}
			if (base.owner.IsFullyLying)
			{
				ClampBedView();
				cameraTarget.rotation = GetBedViewRotation();
			}
			else if (base.owner.IsOnBed)
			{
				cameraTarget.rotation = Quaternion.Euler(_cameraTargetPitch, base.owner.Rotation.y + _cameraYawOffset, 0f);
			}
			else
			{
				cameraTarget.localRotation = Quaternion.Euler(_cameraTargetPitch, 0f + _cameraYawOffset, 0f);
			}
			float bedViewTransitionBlend = GetBedViewTransitionBlend(cameraTarget, iDt);
			if (bedViewTransitionBlend < 1f)
			{
				float num = BedViewRotationLead * 4f * bedViewTransitionBlend * (1f - bedViewTransitionBlend);
				float t = bedViewTransitionBlend + (_bedViewTransitionToLying ? num : (0f - num));
				cameraTarget.rotation = Quaternion.Slerp(_bedViewStartRotation, cameraTarget.rotation, t);
			}
			Transform partRoot2 = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			Quaternion rotation3 = cameraTarget.rotation;
			if (ExamPaperView.TryGetHeadRotation(base.owner, out var rotation4))
			{
				rotation3 = rotation4;
			}
			if ((bool)partRoot2)
			{
				partRoot2.rotation = rotation3;
				cameraTarget.rotation = rotation3;
				base.owner.GetComponent<SyncTransformComponet>()?.TrySendHeadTransformSync(rotation3.eulerAngles);
			}
			if (base.owner.IsFullyLying)
			{
				Transform partRoot3 = base.owner.GetPartRoot(EUnitPartType.Eye_L);
				Transform partRoot4 = base.owner.GetPartRoot(EUnitPartType.Eye_R);
				if (partRoot3 != null && partRoot4 != null)
				{
					cameraTarget.position = (partRoot3.position + partRoot4.position) * 0.5f;
				}
				else if (partRoot2 != null)
				{
					cameraTarget.position = partRoot2.position + partRoot2.up * (0.14f * playerSizeFactor);
				}
			}
			if (bedViewTransitionBlend < 1f)
			{
				Vector3 position2 = cameraTarget.position;
				float num2 = Mathf.Min(BedViewMaxArcHeight, Vector3.Distance(_bedViewStartPosition, position2) * BedViewArcHeightFactor);
				Vector3 vector5 = Vector3.up * (num2 * 4f * bedViewTransitionBlend * (1f - bedViewTransitionBlend));
				Vector3 vector6 = Vector3.Lerp(_bedViewStartPosition, position2, bedViewTransitionBlend) + vector5;
				cameraTarget.position = _bedViewStartPosition + ConstrainCameraOffset(_bedViewStartPosition, vector6 - _bedViewStartPosition);
			}
		}
		else
		{
			Vector3 rotation5 = base.owner.Rotation;
			rotation5.y = _cameraTargetYaw + 0f;
			base.owner.SetRotation(rotation5);
			cameraTarget.localRotation = Quaternion.Euler(_cameraTargetPitch, 0f, 0f);
			Transform partRoot5 = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			if ((bool)partRoot5)
			{
				Quaternion quaternion = (partRoot5.rotation = (ExamPaperView.TryGetHeadRotation(base.owner, out var rotation6) ? rotation6 : cameraTarget.rotation));
				base.owner.GetComponent<SyncTransformComponet>()?.TrySendHeadTransformSync(quaternion.eulerAngles);
			}
			ApplyPredictedCameraTarget(cameraTarget, iDt);
		}
		return true;
	}

	public float GetMovementBasisYaw()
	{
		if (base.owner.IsFullyLying)
		{
			Vector3 vector5 = GetBedViewRotation() * Vector3.forward;
			return Mathf.Atan2(vector5.x, vector5.z) * 57.29578f;
		}
		if (IsCameraLimited())
		{
			return base.owner.Rotation.y + 0f + _cameraYawOffset;
		}
		return _cameraTargetYaw + 0f;
	}

	public Vector3 TransformInputToCameraSpace(Vector3 input)
	{
		if (input.sqrMagnitude <= Mathf.Epsilon)
		{
			return Vector3.zero;
		}
		if (IsRadioExerciseChaseView)
		{
			if (!(_lastShowtimeDuration > 0f))
			{
				StudentRadioExerciseComponent component = base.owner.GetComponent<StudentRadioExerciseComponent>();
				if (component == null || component.Timeline?.IsShowtime != true)
				{
					goto IL_0098;
				}
			}
			Camera mainCamera = MainCamera;
			if (mainCamera != null)
			{
				return Vector3.ProjectOnPlane(input, Vector3.up).relativeTo(mainCamera.transform);
			}
		}
		goto IL_0098;
		IL_0098:
		return Quaternion.Euler(0f, GetMovementBasisYaw(), 0f) * Vector3.ProjectOnPlane(input, Vector3.up);
	}

	private void RestoreCameraAnchorBasePositions()
	{
		if (_hasStandAnchorBase && cameraPos_Stand != null)
		{
			cameraPos_Stand.localPosition = _standAnchorBaseLocalPos;
		}
		if (_hasSitAnchorBase && cameraPos_Sit != null)
		{
			cameraPos_Sit.localPosition = _sitAnchorBaseLocalPos;
		}
		if (_hasSitNoDrawerAnchorBase && cameraPos_Sit_NoDrawer != null)
		{
			cameraPos_Sit_NoDrawer.localPosition = _sitNoDrawerAnchorBaseLocalPos;
		}
		if (_hasCrawlAnchorBase && cameraPos_Crawl != null)
		{
			cameraPos_Crawl.localPosition = _crawlAnchorBaseLocalPos;
		}
		if (_hasTargetAnchorBase && config != null && config.TargetObj != null)
		{
			config.TargetObj.transform.localPosition = _targetAnchorBaseLocalPos;
		}
	}

	private bool IsShowtimeOutput(Camera camera)
	{
		if (_showtimeFramingFrame == Time.frameCount && _lastShowtimeDuration > 0f && base.IsActive && base.owner != null && base.owner.isLocalPlayer && !isSpectatorView && camera != null && camera == MainCamera)
		{
			return CinemachineCore.Instance.IsLive(VirtualCamera);
		}
		return false;
	}

	private void OnShowtimeCameraUpdated(CinemachineBrain brain)
	{
		Camera outputCamera = brain.OutputCamera;
		if (IsShowtimeOutput(outputCamera))
		{
			_showtimeEyes = base.owner.GetComponent<EyeFollowComponent>();
			_showtimeEyes?.ApplyShowtimeGaze(outputCamera.transform.position);
		}
	}

	private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
	{
		ApplyBodyRenderPosition(camera);
		if (IsShowtimeOutput(camera))
		{
			EyeFollowComponent component = base.owner.GetComponent<EyeFollowComponent>();
			if (_showtimeEyes == null || _bodyRenderOffsetApplied)
			{
				_showtimeEyes = component;
				_showtimeEyes?.ApplyShowtimeGaze(camera.transform.position);
			}
			HideShowtimeBlockers(camera, component, MonoSingletonT<UnitManager>.Instance.NpcCharacters);
		}
	}

	private void ApplyBodyRenderPosition(Camera camera)
	{
		if (camera == MainCamera)
		{
			Unit unit = base.owner;
			if (unit != null && unit.isLocalPlayer)
			{
				lastRenderedExerciseBlend = ((_radioExerciseBodyFrame == Time.frameCount && IsRadioExerciseChaseView && !isSpectatorView && CinemachineCore.Instance.IsLive(VirtualCamera)) ? _radioExerciseBlend : 0f);
			}
		}
		if (_radioExerciseBodyFrame == Time.frameCount && IsRadioExerciseChaseView && _bodyVisibilityCamera == null && base.IsActive && base.owner != null && base.owner.isLocalPlayer && !isSpectatorView && camera == MainCamera && CinemachineCore.Instance.IsLive(VirtualCamera))
		{
			_bodyVisibilityCamera = camera;
			_addedBodyMask = SelfBodyMask & ~camera.cullingMask;
			camera.cullingMask |= _addedBodyMask;
			base.owner.RevealLocalBodyForRender(_revealedBody);
		}
		if (base.IsActive && base.owner != null && base.owner.isActived && base.owner.isLocalPlayer && !isSpectatorView && !(camera != MainCamera) && !(_bodyRenderRoot == null) && !_bodyRenderOffsetApplied && _lastPoseFrame == Time.frameCount && !(_bodyPredictionOffset.sqrMagnitude <= 0f))
		{
			_renderFollow = ((VirtualCamera != null) ? VirtualCamera.Follow : null);
			Vector3 position = ((_renderFollow != null) ? _renderFollow.position : Vector3.zero);
			_renderFollowLocalPosition = ((_renderFollow != null) ? _renderFollow.localPosition : Vector3.zero);
			_bodyRenderLocalPosition = _bodyRenderRoot.localPosition;
			_bodyRenderOffsetApplied = true;
			_bodyRenderRoot.position += _bodyPredictionOffset;
			Unit unit2 = _carryComponent?.ShieldTarget;
			Transform transform = unit2?.GetPartRoot(EUnitPartType.RenderRoot);
			if (transform != null && transform != unit2.transform && transform.IsChildOf(base.owner.transform) && !transform.IsChildOf(_bodyRenderRoot))
			{
				_heldRenderRoot = transform;
				_heldRenderLocalPosition = transform.localPosition;
				transform.position += _bodyPredictionOffset;
			}
			if (_renderFollow != null && _renderFollow.IsChildOf(_bodyRenderRoot))
			{
				_renderFollow.position = position;
			}
		}
	}

	private void OnEndCameraRendering(ScriptableRenderContext context, Camera camera)
	{
		if (camera == MainCamera)
		{
			RestoreBodyRenderPosition();
		}
	}

	private void RestoreBodyRenderPosition()
	{
		_showtimeEyes?.RestoreShowtimeGaze();
		_showtimeEyes = null;
		RestoreShowtimeBlockers();
		if (_bodyVisibilityCamera != null)
		{
			_bodyVisibilityCamera.cullingMask &= ~_addedBodyMask;
		}
		_bodyVisibilityCamera = null;
		foreach (SkinnedMeshRenderer item in _revealedBody)
		{
			if (item != null)
			{
				item.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
			}
		}
		_revealedBody.Clear();
		if (_bodyRenderOffsetApplied)
		{
			if (_bodyRenderRoot != null)
			{
				_bodyRenderRoot.localPosition = _bodyRenderLocalPosition;
			}
			if (_heldRenderRoot != null)
			{
				_heldRenderRoot.localPosition = _heldRenderLocalPosition;
			}
			_heldRenderRoot = null;
			if (_renderFollow != null)
			{
				_renderFollow.localPosition = _renderFollowLocalPosition;
			}
			_renderFollow = null;
			_bodyRenderOffsetApplied = false;
		}
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		if (stunStarsAsset != null)
		{
			AssetsMgr.Unload(stunStarsAsset);
			stunStarsAsset = null;
		}
		CancelBananaSlipCamera();
		ResetComputerGameFov();
		_modelBindVersion++;
		RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
		CinemachineCore.CameraUpdatedEvent.RemoveListener(OnShowtimeCameraUpdated);
		RenderPipelineManager.endCameraRendering -= OnEndCameraRendering;
		RestoreBodyRenderPosition();
		CancelPostureTransition();
		RestoreCameraAnchorBasePositions();
		_bodyRenderRoot = null;
		_carryComponent = null;
		_forceComp = null;
		_inputComp = null;
		cameraPos_Stand = null;
		cameraPos_Sit = null;
		cameraPos_Sit_NoDrawer = null;
		cameraPos_Catch = null;
		cameraPos_Crawl = null;
		config = null;
		headForwardTrans = null;
		_hasStandAnchorBase = false;
		_hasSitAnchorBase = false;
		_hasSitNoDrawerAnchorBase = false;
		_hasCrawlAnchorBase = false;
		_hasTargetAnchorBase = false;
		_lastSmoothedTarget = null;
		_lastPoseFrame = -1;
		ResetCameraPrediction();
		base.owner = null;
	}

	private void RecordCameraAnchorBasePositions()
	{
		if (cameraPos_Stand != null)
		{
			_hasStandAnchorBase = true;
			_standAnchorBaseLocalPos = cameraPos_Stand.localPosition;
		}
		if (cameraPos_Sit != null)
		{
			_hasSitAnchorBase = true;
			_sitAnchorBaseLocalPos = cameraPos_Sit.localPosition;
		}
		if (cameraPos_Sit_NoDrawer != null)
		{
			_hasSitNoDrawerAnchorBase = true;
			_sitNoDrawerAnchorBaseLocalPos = cameraPos_Sit_NoDrawer.localPosition;
		}
		if (cameraPos_Crawl != null)
		{
			_hasCrawlAnchorBase = true;
			_crawlAnchorBaseLocalPos = cameraPos_Crawl.localPosition;
		}
		if (config != null && config.TargetObj != null)
		{
			_hasTargetAnchorBase = true;
			_targetAnchorBaseLocalPos = config.TargetObj.transform.localPosition;
		}
	}

	private bool TryGetCameraAnchorBaseLocalPos(Transform cameraTarget, out Vector3 baseLocalPos)
	{
		if (_hasStandAnchorBase && cameraPos_Stand != null && cameraTarget == cameraPos_Stand)
		{
			baseLocalPos = _standAnchorBaseLocalPos;
			return true;
		}
		if (_hasSitAnchorBase && cameraPos_Sit != null && cameraTarget == cameraPos_Sit)
		{
			baseLocalPos = _sitAnchorBaseLocalPos;
			return true;
		}
		if (_hasSitNoDrawerAnchorBase && cameraPos_Sit_NoDrawer != null && cameraTarget == cameraPos_Sit_NoDrawer)
		{
			baseLocalPos = _sitNoDrawerAnchorBaseLocalPos;
			return true;
		}
		if (_hasCrawlAnchorBase && cameraPos_Crawl != null && cameraTarget == cameraPos_Crawl)
		{
			baseLocalPos = _crawlAnchorBaseLocalPos;
			return true;
		}
		if (_hasTargetAnchorBase && config != null && config.TargetObj != null && cameraTarget == config.TargetObj.transform)
		{
			baseLocalPos = _targetAnchorBaseLocalPos;
			return true;
		}
		baseLocalPos = cameraTarget.localPosition;
		return false;
	}

	private void ApplyPredictedCameraTarget(Transform cameraTarget, float iDt)
	{
		if (isSpectatorView || cameraTarget == null)
		{
			ResetCameraPrediction();
			return;
		}
		if (_forceComp == null)
		{
			_forceComp = base.owner.GetComponent<ForceComponent>();
		}
		Rigidbody rigidbody = _forceComp?.rigidBody;
		if (rigidbody == null || rigidbody.isKinematic)
		{
			ResetCameraPrediction();
			return;
		}
		if (_lastSmoothedTarget != cameraTarget)
		{
			_lastSmoothedTarget = cameraTarget;
			ResetCameraPrediction();
		}
		Vector3 position = rigidbody.position;
		if ((base.owner.transform.position - position).sqrMagnitude > 0.01f)
		{
			ResetCameraPrediction();
			return;
		}
		if (!_hasPhysicsPoseHistory)
		{
			_currPhysicsPos = position;
			_predictionVelocity = rigidbody.velocity;
			_lastPhysicsStepTime = Time.fixedTime;
			_reconcileOffset = Vector3.zero;
			_hasPhysicsPoseHistory = true;
		}
		else if (!Mathf.Approximately(Time.fixedTime, _lastPhysicsStepTime))
		{
			float num = Mathf.Max(0.0001f, Time.fixedTime - _lastPhysicsStepTime);
			Vector3 vector5 = _currPhysicsPos + _predictionVelocity * num;
			if ((position - _currPhysicsPos).sqrMagnitude > 4f)
			{
				CancelPostureTransition();
				_currPhysicsPos = position;
				_reconcileOffset = Vector3.zero;
			}
			else
			{
				_currPhysicsPos = position;
				Vector3 vector6 = vector5 - position;
				if (vector6.sqrMagnitude > 4f)
				{
					_reconcileOffset = Vector3.zero;
				}
				else
				{
					_reconcileOffset += vector6;
				}
			}
			_lastPhysicsStepTime = Time.fixedTime;
		}
		_predictionVelocity = ResolvePredictionVelocity(rigidbody.velocity);
		if (_inputComp != null)
		{
			_predictionVelocity = _inputComp.ConstrainCameraPrediction(_predictionVelocity, Time.fixedDeltaTime);
			_reconcileOffset = _inputComp.ConstrainCameraPrediction(_reconcileOffset / Time.fixedDeltaTime, Time.fixedDeltaTime) * Time.fixedDeltaTime;
		}
		if (!TryGetCameraAnchorBaseLocalPos(cameraTarget, out var baseLocalPos))
		{
			_hasPhysicsPoseHistory = false;
			return;
		}
		float num2 = Mathf.Clamp(Time.time - Time.fixedTime, 0f, Mathf.Max(0.0001f, Time.fixedDeltaTime));
		Vector3 vector7 = _currPhysicsPos + _predictionVelocity * num2 + _reconcileOffset - base.owner.transform.position;
		Vector3 obj = vector7;
		if (_inputComp != null)
		{
			vector7 = _inputComp.ConstrainCameraPrediction(vector7 / Time.fixedDeltaTime, Time.fixedDeltaTime) * Time.fixedDeltaTime;
		}
		Transform parent = cameraTarget.parent;
		Vector3 origin = ((parent != null) ? parent.TransformPoint(baseLocalPos) : baseLocalPos);
		vector7 = ConstrainCameraOffset(origin, vector7);
		Vector3 vector8 = obj - vector7;
		if (vector8.sqrMagnitude > 1E-08f)
		{
			Vector3 normalized = vector8.normalized;
			_reconcileOffset -= normalized * Mathf.Max(0f, Vector3.Dot(_reconcileOffset, normalized));
			_predictionVelocity -= normalized * Mathf.Max(0f, Vector3.Dot(_predictionVelocity, normalized));
		}
		_reconcileOffset *= Mathf.Exp((0f - iDt) / 0.05f);
		_bodyPredictionOffset = vector7;
		cameraTarget.localPosition = baseLocalPos + ((parent != null) ? parent.InverseTransformVector(vector7) : vector7);
	}

	private Vector3 ConstrainCameraOffset(Vector3 origin, Vector3 offset)
	{
		if (offset.sqrMagnitude < 1E-08f)
		{
			return offset;
		}
		if (_inputComp == null || MainCamera == null)
		{
			return Vector3.zero;
		}
		Camera mainCamera = MainCamera;
		float num = Mathf.Max(0.001f, mainCamera.nearClipPlane);
		float num2 = num * Mathf.Tan(Mathf.Clamp(mainCamera.fieldOfView, 1f, 170f) * 0.5f * (MathF.PI / 180f));
		float num3 = num2 * mainCamera.aspect;
		float num4 = Mathf.Sqrt(num * num + num2 * num2 + num3 * num3) + 0.005f;
		int cameraObstacleMask = _inputComp.CameraObstacleMask;
		int num5 = Physics.OverlapSphereNonAlloc(origin, num4, _cameraPredictionOverlaps, cameraObstacleMask, QueryTriggerInteraction.Ignore);
		if (num5 >= _cameraPredictionOverlaps.Length)
		{
			return Vector3.zero;
		}
		for (int i = 0; i < num5; i++)
		{
			Collider collider = _cameraPredictionOverlaps[i];
			if (!IgnoreCameraObstacle(collider))
			{
				Vector3 vector5 = origin - collider.ClosestPoint(origin);
				if (vector5.sqrMagnitude < 1E-08f)
				{
					return Vector3.zero;
				}
				Vector3 normalized = vector5.normalized;
				offset -= normalized * Mathf.Min(0f, Vector3.Dot(offset, normalized));
			}
		}
		float num6 = offset.magnitude;
		if (num6 < 0.0001f)
		{
			return Vector3.zero;
		}
		Vector3 vector6 = offset / num6;
		int num7 = Physics.SphereCastNonAlloc(origin, num4, vector6, _cameraPredictionHits, num6 + 0.005f, cameraObstacleMask, QueryTriggerInteraction.Ignore);
		if (num7 >= _cameraPredictionHits.Length)
		{
			return Vector3.zero;
		}
		for (int j = 0; j < num7; j++)
		{
			RaycastHit raycastHit = _cameraPredictionHits[j];
			if (!IgnoreCameraObstacle(raycastHit.collider) && !(raycastHit.distance <= 0f))
			{
				num6 = Mathf.Min(num6, Mathf.Max(0f, raycastHit.distance - 0.005f));
			}
		}
		Vector3 vector7 = vector6 * num6;
		Vector3 vector8 = origin + vector7;
		num5 = Physics.OverlapSphereNonAlloc(vector8, num4, _cameraPredictionOverlaps, cameraObstacleMask, QueryTriggerInteraction.Ignore);
		if (num5 >= _cameraPredictionOverlaps.Length)
		{
			return Vector3.zero;
		}
		for (int k = 0; k < num5; k++)
		{
			Collider collider2 = _cameraPredictionOverlaps[k];
			if (!IgnoreCameraObstacle(collider2))
			{
				float b = Vector3.Distance(origin, collider2.ClosestPoint(origin));
				if (Vector3.Distance(vector8, collider2.ClosestPoint(vector8)) < Mathf.Min(num4, b) - 0.0001f)
				{
					return Vector3.zero;
				}
			}
		}
		return vector7;
	}

	private bool IgnoreCameraObstacle(Collider other)
	{
		if (!PlayerMovementProbe.Ignored(other, base.owner.transform) && !other.isTrigger)
		{
			if (_inputComp.capCollider != null)
			{
				return Physics.GetIgnoreCollision(_inputComp.capCollider, other);
			}
			return false;
		}
		return true;
	}

	private Vector3 ResolvePredictionVelocity(Vector3 measuredVelocity)
	{
		if (_inputComp == null)
		{
			_inputComp = base.owner.GetComponent<InputComponent>();
		}
		if (_inputComp == null || _inputComp.IsControlLocked || !_inputComp.IsConstrainedToGround || !_inputComp.CurrentGround.isWalkableGround)
		{
			return measuredVelocity;
		}
		Vector3 target = Vector3.zero;
		Vector3 inputDir = _inputComp.inputDir;
		if (inputDir.sqrMagnitude > 0.0001f)
		{
			Vector3 vector5 = TransformInputToCameraSpace(inputDir);
			if (vector5.sqrMagnitude > 0.0001f)
			{
				target = vector5 * _inputComp.CurrentMoveSpeed;
			}
		}
		Vector3 vector6 = InputComponent.BlendPlanarVelocity(new Vector3(measuredVelocity.x, 0f, measuredVelocity.z), target, Time.fixedDeltaTime);
		return new Vector3(vector6.x, measuredVelocity.y, vector6.z);
	}

	private void ResetCameraPrediction()
	{
		_hasPhysicsPoseHistory = false;
		_reconcileOffset = Vector3.zero;
		_bodyPredictionOffset = Vector3.zero;
		Array.Clear(_cameraPredictionHits, 0, _cameraPredictionHits.Length);
		Array.Clear(_cameraPredictionOverlaps, 0, _cameraPredictionOverlaps.Length);
	}

	public void GetAxisInput(eCmdType cmdType, float delta)
	{
		if (IsCameraInput(cmdType) && !IsCameraLocked() && !ExamPaperView.TryHandleLookInput(base.owner, cmdType, delta, this))
		{
			switch (cmdType)
			{
			case eCmdType.RotateCameraX:
				UpdateRotateCamera(cmdType, delta);
				break;
			case eCmdType.RotateCameraY:
				UpdateRotateCamera(cmdType, delta);
				break;
			}
		}
	}

	private float GetComputerZoomSensitivityFactor()
	{
		if (_computerZoomCamera == null || _computerZoomCamera != VirtualCamera)
		{
			return 1f;
		}
		return GetZoomSensitivityFactor(_computerZoomCamera.m_Lens.FieldOfView, _computerZoomBaseFov);
	}

	internal static float GetZoomSensitivityFactor(float currentFov, float baseFov)
	{
		float f = Mathf.Clamp(currentFov, 1f, 179f) * 0.5f * (MathF.PI / 180f);
		float f2 = Mathf.Clamp(baseFov, 1f, 179f) * 0.5f * (MathF.PI / 180f);
		return Mathf.Tan(f) / Mathf.Tan(f2);
	}

	public void UpdateRotateCamera(eCmdType dir, float value)
	{
		if (!MonoSingletonT<InputManager>.Instance.isCursorShowing)
		{
			value *= GetComputerZoomSensitivityFactor();
			// 触屏注入的角度已按屏幕尺寸归一化，不再乘鼠标/手柄灵敏度（否则灵敏度过高）
			bool touch = MonoSingletonT<InputManager>.Instance.IsTouchInjectedAxis;
			switch (dir)
			{
			case eCmdType.RotateCameraX:
				AddControlYawInput(touch ? value : value * GetLookSensitivity(dir).x);
				break;
			case eCmdType.RotateCameraY:
				AddControlPitchInput(touch ? (0f - value) : (0f - value) * GetLookSensitivity(dir).y, ConfigManager.MovementSetting.minPitch, ConfigManager.MovementSetting.maxPitch);
				break;
			}
		}
	}

	public void AddControlYawInput(float value, float minValue = -180f, float maxValue = 180f)
	{
		if (value == 0f || TryApplyComputerConeInput(new Vector2(value, 0f)))
		{
			return;
		}
		if (IsCameraLimited() && base.owner.CurState() != 203)
		{
			if (base.owner.IsFullyLying)
			{
				ApplyBedViewInput(new Vector2(value, 0f));
			}
			else
			{
				_cameraYawOffset = ClampAngle(_cameraYawOffset + value, -180f, 180f);
			}
			ClampBedView();
		}
		else if (base.owner.CurState() == 203)
		{
			float value2 = Mathf.DeltaAngle(_teacherWatchYawCenter, _cameraYawOffset + value);
			value2 = Mathf.Clamp(value2, 0f - ConfigManager.TeacherSetting.watchYawLimit, ConfigManager.TeacherSetting.watchYawLimit);
			_cameraYawOffset = _teacherWatchYawCenter + value2;
		}
		else
		{
			_cameraTargetYaw = ClampAngle(_cameraTargetYaw + value, minValue, maxValue);
		}
	}

	public void AddControlPitchInput(float value, float minValue = -80f, float maxValue = 80f)
	{
		if (value == 0f)
		{
			return;
		}
		if (_invertLook)
		{
			value = 0f - value;
		}
		if (!TryApplyComputerConeInput(new Vector2(0f, value)))
		{
			if (base.owner.IsFullyLying)
			{
				ApplyBedViewInput(new Vector2(0f, value));
				return;
			}
			_cameraTargetPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, _cameraTargetPitch) + value, minValue, maxValue);
			ClampBedView();
		}
	}

	public void ClampBedView()
	{
		StudentBedComponent component = base.owner.GetComponent<StudentBedComponent>();
		if (base.owner.IsFullyLying && !(component?.Bed?.Config == null))
		{
			_cameraTargetPitch = Mathf.Clamp(_cameraTargetPitch, BedViewMinPitch, BedViewMaxPitch);
			_cameraYawOffset = Mathf.Clamp(_cameraYawOffset, 0f - BedViewSideLimit, BedViewSideLimit);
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

	private bool IsCameraInput(eCmdType cmdType)
	{
		if (cmdType != eCmdType.RotateCameraX)
		{
			return cmdType == eCmdType.RotateCameraY;
		}
		return true;
	}

	private void SetFromSetting()
	{
		SettingManager instance = SingletonT<SettingManager>.Instance;
		OnSettingChanged(ESettingType.MouseSensitivity, instance.GetSetting(ESettingType.MouseSensitivity));
		OnSettingChanged(ESettingType.ControllerSensitivity, instance.GetSetting(ESettingType.ControllerSensitivity));
	}

	public void OnSettingChanged(ESettingType type, string value)
	{
		switch (type)
		{
		case ESettingType.MouseSensitivity:
		{
			if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2))
			{
				_lookSensitivityMouse = new Vector2(result2, result2);
			}
			break;
		}
		case ESettingType.ControllerSensitivity:
		{
			if (float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				_lookSensitivityController = Vector2.one * (result * 2.9629629f);
			}
			break;
		}
		case ESettingType.FOV:
			break;
		}
	}

	public void TempResizeCamera(float resize)
	{
		if (_cmThirdPersonFollow != null)
		{
			_cmThirdPersonFollow.ShoulderOffset *= resize;
			_followFac *= resize;
		}
	}

	public float GetViewWorldYaw()
	{
		if (base.owner.IsFullyLying)
		{
			return GetMovementBasisYaw();
		}
		if (!(VirtualCamera != null) || !(VirtualCamera.Follow != null))
		{
			return GetMovementBasisYaw();
		}
		return VirtualCamera.Follow.eulerAngles.y;
	}

	public void AlignReleasedView(float worldYaw, bool resetHeadPitch = false)
	{
		if (base.owner == null || !base.owner.isLocalPlayer)
		{
			return;
		}
		_cameraTargetYaw = ClampAngle(worldYaw - 0f, -180f, 180f);
		_cameraYawOffset = 0f;
		if (resetHeadPitch)
		{
			_cameraTargetPitch = 0f;
		}
		if (VirtualCamera != null && VirtualCamera.Follow != null)
		{
			VirtualCamera.Follow.localRotation = Quaternion.Euler(_cameraTargetPitch, 0f, 0f);
		}
		if (resetHeadPitch)
		{
			Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			if (partRoot != null)
			{
				partRoot.rotation = Quaternion.Euler(0f, worldYaw, 0f);
				base.owner.GetComponent<SyncTransformComponet>()?.TrySendHeadTransformSync(partRoot.eulerAngles, force: true);
			}
		}
	}

	public void ResetCameraRotation(bool bedRestView = false)
	{
		if (!_bananaSlipActive)
		{
			_cameraTargetPitch = ((bedRestView && base.owner.IsFullyLying) ? BedViewRestPitch : 0f);
			_cameraYawOffset = 0f;
		}
	}

	public void ChangeFollow(Transform follow, bool smoothCrawlTransition = false)
	{
		if (!(VirtualCamera == null) && !(VirtualCamera.Follow == follow))
		{
			CancelBananaSlipCamera();
			Transform follow2 = VirtualCamera.Follow;
			bool flag = smoothCrawlTransition && follow2 != null && follow != null && ((follow2 == cameraPos_Stand && follow == cameraPos_Crawl) || (follow2 == cameraPos_Crawl && follow == cameraPos_Stand));
			Vector3 vector5 = ((follow2 != null) ? follow2.position : Vector3.zero);
			Quaternion rotation = ((follow2 != null) ? follow2.rotation : Quaternion.identity);
			CancelPostureTransition(flag);
			if (follow2 != null && TryGetCameraAnchorBaseLocalPos(follow2, out var baseLocalPos))
			{
				follow2.localPosition = baseLocalPos;
			}
			VirtualCamera.Follow = follow;
			if (flag && TryGetCameraAnchorBaseLocalPos(follow, out var baseLocalPos2))
			{
				_postureTransitionTarget = follow;
				_postureTransitionOffset = ((follow.parent != null) ? follow.parent.InverseTransformPoint(vector5) : vector5) - baseLocalPos2;
				_postureTransitionTime = 0f;
				follow.localPosition = baseLocalPos2 + _postureTransitionOffset;
				follow.rotation = rotation;
			}
			_lastSmoothedTarget = null;
			ResetCameraPrediction();
		}
	}

	public void CancelPostureTransition()
	{
		CancelPostureTransition(preserveExerciseView: false);
	}

	private void CancelPostureTransition(bool preserveExerciseView)
	{
		CancelPlaygroundCamera();
		if (!preserveExerciseView)
		{
			_radioExerciseBlend = 0f;
			_radioExerciseBodyFrame = -1;
		}
		if (_postureTransitionTarget != null && TryGetCameraAnchorBaseLocalPos(_postureTransitionTarget, out var baseLocalPos))
		{
			_postureTransitionTarget.localPosition = baseLocalPos;
		}
		_postureTransitionTarget = null;
		_postureTransitionOffset = Vector3.zero;
		_postureTransitionTime = 0f;
		_bedViewTransitionTarget = null;
	}

	private void ApplyPostureTransition(Transform target, float deltaTime)
	{
		if (!(_postureTransitionTarget == null) && !(_postureTransitionTarget != target))
		{
			_postureTransitionTime = Mathf.Min(0.2f, _postureTransitionTime + Mathf.Max(0f, deltaTime));
			float num = Mathf.SmoothStep(0f, 1f, _postureTransitionTime / 0.2f);
			target.localPosition += _postureTransitionOffset * (1f - num);
			if (_postureTransitionTime >= 0.2f)
			{
				_postureTransitionTarget = null;
				_postureTransitionOffset = Vector3.zero;
			}
		}
	}

	public void BeginBedViewTransition(bool toLying)
	{
		if (base.owner.isLocalPlayer && !isSpectatorView && !(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			_bedViewTransitionTarget = VirtualCamera.Follow;
			_bedViewStartPosition = _bedViewTransitionTarget.position;
			_bedViewStartRotation = _bedViewTransitionTarget.rotation;
			_bedViewTransitionTime = 0f;
			_bedViewTransitionToLying = toLying;
		}
	}

	private float GetBedViewTransitionBlend(Transform target, float dt)
	{
		if (_bedViewTransitionTarget == null)
		{
			return 1f;
		}
		if (_bedViewTransitionTarget != target || !base.owner.IsOnBed)
		{
			_bedViewTransitionTarget = null;
			return 1f;
		}
		_bedViewTransitionTime += Mathf.Max(0f, dt);
		float num = Mathf.Clamp01(_bedViewTransitionTime / BedViewTransitionDuration);
		if (num >= 1f)
		{
			_bedViewTransitionTarget = null;
		}
		return num * num * (3f - 2f * num);
	}

	private Quaternion GetBedViewRotation()
	{
		return GetBedViewRotation(base.owner.Rotation.y, _cameraTargetPitch - BedViewRestPitch, _cameraYawOffset);
	}

	internal static Quaternion GetBedViewRotation(float bodyYaw, float pitchOffset, float yawOffset)
	{
		float bedViewRestPitch = BedViewRestPitch;
		return Quaternion.Euler(bedViewRestPitch, bodyYaw, 0f) * Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(Mathf.Clamp(pitchOffset, BedViewMinPitch - bedViewRestPitch, BedViewMaxPitch - bedViewRestPitch), Mathf.Clamp(yawOffset, 0f - BedViewSideLimit, BedViewSideLimit), 0f);
	}

	internal static bool TryGetBedViewOffsets(float bodyYaw, Vector3 direction, out Vector2 offsets)
	{
		offsets = default;
		if (direction.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		Vector3 vector5 = Quaternion.Inverse(GetBedViewRotation(bodyYaw, 0f, 0f)) * direction;
		float magnitude = new Vector2(vector5.x, vector5.z).magnitude;
		offsets = new Vector2(0f - Mathf.Atan2(vector5.y, magnitude), Mathf.Atan2(vector5.x, vector5.z)) * 57.29578f;
		float bedViewRestPitch = BedViewRestPitch;
		if (Mathf.Abs(offsets.y) <= BedViewSideLimit && offsets.x >= BedViewMinPitch - bedViewRestPitch)
		{
			return offsets.x <= BedViewMaxPitch - bedViewRestPitch;
		}
		return false;
	}

	private void ApplyBedViewInput(Vector2 delta)
	{
		_cameraYawOffset = ApplyBedViewSoftInput(_cameraYawOffset, delta.x, 0f - BedViewSideLimit, BedViewSideLimit);
		_cameraTargetPitch = ApplyBedViewSoftInput(_cameraTargetPitch, delta.y, BedViewMinPitch, BedViewMaxPitch);
		ClampBedView();
	}

	private static float ApplyBedViewSoftInput(float current, float delta, float min, float max)
	{
		return ApplyViewSoftInput(current, delta, min, max, BedViewSoftEdge);
	}

	public static float ApplyViewSoftInput(float current, float delta, float min, float max, float softEdge)
	{
		current = Mathf.Clamp(current, min, max);
		if (delta == 0f || max - min <= 1E-05f)
		{
			return current;
		}
		float num = Mathf.Sign(delta);
		float num2 = ((num > 0f) ? (max - current) : (current - min));
		float num3 = Mathf.Abs(delta);
		float num4 = Mathf.Max(1E-05f, (max - min) * 0.5f * (1f - Mathf.Clamp(softEdge, 0.1f, 0.95f)));
		float num5 = Mathf.Min(num3, Mathf.Max(0f, num2 - num4));
		num2 -= num5;
		num3 -= num5;
		float num6 = num2 * (1f - Mathf.Exp((0f - num3) / num4));
		return Mathf.Clamp(current + num * (num5 + num6), min, max);
	}

	public void ChangeCameraMaskLayer(LayerMask layer)
	{
		if (!(MainCamera == null))
		{
			MainCamera.cullingMask = layer;
		}
	}

	private void UpdateRadioExerciseView(bool normalPose, Transform follow, float dt)
	{
		if (_radioExerciseBlend <= 0f)
		{
			_lastShowtimeDuration = 0f;
		}
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (current != null || IsRadioExerciseChaseView)
		{
			if (stunExerciseBlend > 0f && base.owner.IsStun && !base.owner.IsDead && !isSpectatorView && current != null && (follow == cameraPos_Stand || follow == cameraPos_Crawl || follow == config?.TargetObj?.transform))
			{
				_radioExerciseBlend = stunExerciseBlend;
				_radioExerciseExiting = false;
			}
			else if (!base.owner.IsStudent || !normalPose || base.owner.IsDead || base.owner.IsStun || isSpectatorView || IsCameraLimited() || (follow != cameraPos_Stand && follow != cameraPos_Crawl && follow != config?.TargetObj?.transform))
			{
				_radioExerciseBlend = 0f;
			}
			else
			{
				bool flag = current?.IsActiveExerciseAreaAt(base.owner.Position) ?? false;
				_radioExerciseExiting = !flag;
				_radioExerciseBlend = Mathf.MoveTowards(_radioExerciseBlend, flag ? 1f : 0f, Mathf.Max(0f, dt) / 0.7f);
			}
		}
	}

	internal void ApplyRadioExerciseFraming(CinemachineVirtualCameraBase vcam, ref CameraState state)
	{
		if (!IsRadioExerciseChaseView || !base.IsActive || _lastPoseFrame != Time.frameCount || vcam != VirtualCamera || vcam.Follow == null)
		{
			return;
		}
		float num = PlaygroundCameraEase(_radioExerciseBlend);
		Vector3 rawPosition = state.RawPosition;
		Vector3 vector5 = (_hasPlaygroundStandingBase ? base.owner.transform.TransformPoint(_playgroundStandingRootOffset) : (base.owner.Position + Vector3.up * (1.7f * playerSizeFactor)));
		float num2 = Mathf.Max(0.5f * playerSizeFactor, vector5.y - base.owner.Position.y);
		vector5 += _bodyPredictionOffset;
		float movementBasisYaw = GetMovementBasisYaw();
		Quaternion rotation = Quaternion.Euler(Mathf.Clamp(ViewPitch + 10f, -35f, 65f), movementBasisYaw, 0f);
		Vector3 offset = (Vector3.up * 0.16f + rotation * (Vector3.right * 0.52f) + rotation * (Vector3.back * 2.4f)) * (num2 * 0.56f);
		RadioExerciseTimeline radioExerciseTimeline = base.owner.GetComponent<StudentRadioExerciseComponent>()?.Timeline;
		double clockTime = RadioExerciseComponent.ClockTime;
		float num3 = (SettingManager.CameraMotionEnabled ? 0.18f : 0f);
		if (radioExerciseTimeline != null && radioExerciseTimeline.IsShowtime && radioExerciseTimeline.ShowtimeEnd > radioExerciseTimeline.ShowtimeMusicStart && clockTime >= radioExerciseTimeline.ShowtimeMusicStart - (double)num3)
		{
			if (_lastShowtimeDuration <= 0f)
			{
				_showtimeFaceSeconds = -1f;
			}
			_lastShowtimeSeconds = (float)(clockTime - radioExerciseTimeline.ShowtimeMusicStart);
			_showtimeReturnAt = (float)(radioExerciseTimeline.ShowtimeReturnAt - radioExerciseTimeline.ShowtimeMusicStart);
			_lastShowtimeMusicSeconds = StudentRadioExercisePoseComponent.ShowtimeSongSeconds(_lastShowtimeSeconds);
			_lastShowtimeDuration = (float)(radioExerciseTimeline.ShowtimeEnd - radioExerciseTimeline.ShowtimeMusicStart);
		}
		else if (!_radioExerciseExiting)
		{
			_lastShowtimeDuration = 0f;
		}
		if (_lastShowtimeDuration > 0f)
		{
			_showtimeFramingFrame = Time.frameCount;
			EyeFollowComponent component = base.owner.GetComponent<EyeFollowComponent>();
			Vector3 showtimeFace = GetShowtimeFace(component, vector5);
			FrameShowtime(_lastShowtimeSeconds, _lastShowtimeDuration, _lastShowtimeMusicSeconds, _showtimeReturnAt, vector5, num2, showtimeFace, state.Lens.FieldOfView, ref offset, ref rotation);
		}
		if (radioExerciseTimeline != null && SettingManager.CameraMotionEnabled && (radioExerciseTimeline.LastSubmitTier != 5 || (radioExerciseTimeline.IsShowtime && clockTime < radioExerciseTimeline.ShowtimeReturnAt)))
		{
			ApplyExerciseSubmitKick((float)(clockTime - radioExerciseTimeline.LastSubmitTime), radioExerciseTimeline.LastSubmitTier, ref offset, ref rotation);
		}
		if (!base.owner.IsStun && radioExerciseTimeline != null && !radioExerciseTimeline.IsShowtime && SettingManager.CameraMotionEnabled)
		{
			float z = base.owner.GetComponent<StudentRadioExercisePoseComponent>()?.GetTrickCameraRoll(clockTime) ?? 0f;
			rotation *= Quaternion.Euler(0f, 0f, z);
		}
		Vector3 vector6 = Vector3.Lerp(rawPosition, vector5, num);
		Vector3 vector7 = ConstrainCameraOffset(vector6 + state.PositionCorrection, offset * num);
		state.PositionCorrection += vector6 - rawPosition + vector7;
		state.OrientationCorrection = Quaternion.Inverse(state.RawOrientation) * Quaternion.Slerp(state.RawOrientation, rotation, num) * state.OrientationCorrection;
		if (vector7.sqrMagnitude > num2 * num2 * 0.16f)
		{
			_radioExerciseBodyFrame = Time.frameCount;
		}
		else
		{
			_radioExerciseBodyFrame = -1;
		}
	}

	private static void ApplyExerciseSubmitKick(float elapsed, int tier, ref Vector3 offset, ref Quaternion rotation)
	{
		if (!(elapsed < 0f) && !float.IsInfinity(elapsed))
		{
			if (tier == 0)
			{
				ApplyExerciseMissKick(elapsed, ref offset, ref rotation);
			}
			else
			{
				ConfigManager.RadioExerciseShakeSetting.ApplyKick(elapsed, tier, ref offset, ref rotation);
			}
		}
	}

	private static void ApplyExerciseMissKick(float elapsed, ref Vector3 offset, ref Quaternion rotation)
	{
		TeacherSlashShake swingShake = ConfigManager.CombatFeedbackSetting.swingShake;
		if (swingShake != null && !(swingShake.duration <= 0f))
		{
			float num = swingShake.duration + 0.16f;
			if (!(elapsed >= num))
			{
				float num2 = Mathf.SmoothStep(0f, 1f, elapsed / 0.025f) * (1f - Mathf.SmoothStep(0f, 1f, elapsed / swingShake.duration));
				Vector2 vector5 = TeacherSwordFeedback.SampleImpactWave(elapsed, swingShake.frequency) * num2;
				float num3 = Mathf.Sin(MathF.PI * elapsed / num);
				offset += rotation * (new Vector3(vector5.x, vector5.y, num3 * num3) * (swingShake.position * 0.45f));
				rotation *= Quaternion.Euler(vector5.x * swingShake.rotation * 0.45f, vector5.y * swingShake.rotation * 0.45f, 0f);
			}
		}
	}

	private void RecordPlaygroundCameraBase()
	{
		_hasPlaygroundStandingBase = base.owner != null && base.owner.transform != null && cameraPos_Stand != null;
		_sportsHeightReady = false;
		_sportsHeightAnchor = (_sportsSecondEye = null);
		if (_hasPlaygroundStandingBase)
		{
			_playgroundStandingRootOffset = base.owner.transform.InverseTransformPoint(cameraPos_Stand.position);
			Transform partRoot = base.owner.GetPartRoot(EUnitPartType.Eye_L);
			Transform partRoot2 = base.owner.GetPartRoot(EUnitPartType.Eye_R);
			if (partRoot != null && partRoot2 != null)
			{
				_sportsHeightAnchor = partRoot;
				_sportsSecondEye = partRoot2;
			}
			else
			{
				_sportsHeightAnchor = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			}
			_sportsEyeHeightOffset = ((_sportsHeightAnchor != null) ? (cameraPos_Stand.position.y - ReadSportsAnchorHeight()) : 0f);
		}
	}

	private float ReadSportsAnchorHeight()
	{
		if (!(_sportsSecondEye != null))
		{
			return _sportsHeightAnchor.position.y;
		}
		return (_sportsHeightAnchor.position.y + _sportsSecondEye.position.y) * 0.5f;
	}

	public void CaptureSportsCameraEntry()
	{
		if (base.owner != null && base.owner.isLocalPlayer && !isSpectatorView && !(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			_sportsBlendPosition = VirtualCamera.Follow.position;
			_sportsBlendRotation = VirtualCamera.Follow.rotation;
			_sportsEntryCaptured = true;
		}
	}

	public void CaptureSportsCameraExit()
	{
		if (base.owner != null && base.owner.isLocalPlayer && !isSpectatorView && !(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			_sportsBlendPosition = VirtualCamera.Follow.position;
			_sportsBlendRotation = VirtualCamera.Follow.rotation;
			_sportsCameraEquipmentUID = 0uL;
			_sportsEntryCaptured = false;
			_sportsCameraExiting = true;
			_sportsExitElapsed = 0f;
			ResetCameraPrediction();
		}
	}

	private bool ApplySportsEquipmentCamera(Transform target, float dt)
	{
		if (!_hasPlaygroundStandingBase || isSpectatorView || base.owner.IsDead || base.owner.IsStun || !base.owner.IsStudent)
		{
			CancelPlaygroundCamera();
			return false;
		}
		SportsEquipmentComponent sportsEquipmentComponent = base.owner.GetComponent<StudentSportsComponent>()?.Equipment;
		bool num = base.owner.CurState() == 106;
		int num2 = sportsEquipmentComponent?.owner.ID ?? 0;
		bool flag = num2 == 3019 || num2 == 3021;
		if (!num || sportsEquipmentComponent == null || !sportsEquipmentComponent.Ready || !flag)
		{
			if (_sportsCameraEquipmentUID != 0L)
			{
				_sportsBlendPosition = _sportsLastPosition;
				_sportsBlendRotation = _sportsLastRotation;
				_sportsExitElapsed = 0f;
				_sportsCameraExiting = base.owner.CurState() == 0 || base.owner.CurState() == 1;
				_sportsCameraEquipmentUID = 0uL;
			}
			_sportsEntryCaptured = false;
			return false;
		}
		bool flag2 = num2 == 3021;
		if (_sportsCameraEquipmentUID != sportsEquipmentComponent.owner.UID)
		{
			if (!_sportsEntryCaptured)
			{
				_sportsBlendPosition = target.position;
				_sportsBlendRotation = target.rotation;
			}
			_sportsEntryCaptured = false;
			_sportsCameraEquipmentUID = sportsEquipmentComponent.owner.UID;
			_sportsCameraParallel = flag2;
			_sportsCameraElapsed = 0f;
			_sportsCameraExiting = false;
			_sportsHeightReady = false;
			EvaluateSportsEquipmentCameraPose(flag2, 0f, out _sportsMotionOffset, out _sportsMotionAngles);
			_sportsMotionVelocity = (_sportsAngularVelocity = Vector3.zero);
		}
		dt = Mathf.Max(0f, dt);
		_sportsCameraElapsed += dt;
		float num3 = (flag2 ? 2.8f : 2.1f);
		float phase = Mathf.Repeat(_sportsCameraElapsed, num3) / num3;
		EvaluateSportsEquipmentCameraPose(flag2, phase, out var position, out var angles);
		angles += EvaluateSportsExertionSway(_sportsCameraElapsed);
		AdvancePlaygroundCameraSpring(ref _sportsMotionOffset, ref _sportsMotionVelocity, position, 20f, dt);
		AdvancePlaygroundCameraSpring(ref _sportsMotionAngles, ref _sportsAngularVelocity, angles, 14f, dt);
		Vector3 vector5 = base.owner.transform.TransformPoint(_playgroundStandingRootOffset);
		if (_sportsHeightAnchor != null)
		{
			float num4 = ReadSportsAnchorHeight() + _sportsEyeHeightOffset;
			if (!_sportsHeightReady)
			{
				_sportsBaseHeight = num4;
				_sportsHeightVelocity = 0f;
				_sportsHeightReady = true;
			}
			FollowSportsCameraHeight(ref _sportsBaseHeight, ref _sportsHeightVelocity, num4, dt);
			vector5.y = _sportsBaseHeight;
		}
		Vector3 sportsMotionOffset = _sportsMotionOffset;
		sportsMotionOffset.y *= 0.12f;
		Quaternion quaternion = Quaternion.Euler(0f, base.owner.Rotation.y, 0f);
		Vector3 b = vector5 + quaternion * sportsMotionOffset;
		Quaternion b2 = Quaternion.Euler(_cameraTargetPitch, base.owner.Rotation.y + _cameraYawOffset, 0f) * Quaternion.Euler(_sportsMotionAngles);
		float progress = Mathf.Clamp01(_sportsCameraElapsed / 0.32f);
		Vector3 vector6 = EvaluateSportsTransitionProgress(entering: true, progress);
		EvaluateSportsTransitionPose(flag2, entering: true, progress, out var position2, out var angles2);
		Vector3 vector7 = Vector3.Lerp(_sportsBlendPosition, b, vector6.x);
		vector7.y = Mathf.Lerp(_sportsBlendPosition.y, b.y, vector6.y);
		vector7 += quaternion * position2;
		Vector3 vector8 = Vector3.Lerp(_sportsBlendPosition, vector5, vector6.x);
		vector8.y = Mathf.Lerp(_sportsBlendPosition.y, vector5.y, vector6.y);
		vector7 = vector8 + ConstrainCameraOffset(vector8, vector7 - vector8);
		Quaternion quaternion2 = Quaternion.Slerp(_sportsBlendRotation, b2, vector6.z) * Quaternion.Euler(angles2);
		WritePlaygroundCameraPose(target, vector7, quaternion2);
		_sportsLastPosition = vector7;
		_sportsLastRotation = quaternion2;
		return true;
	}

	private void ApplySportsCameraHandoff(Transform target, float dt)
	{
		if (!_sportsCameraExiting)
		{
			return;
		}
		int num = base.owner.CurState();
		bool flag = num == 0 || num == 1;
		if (!_hasPlaygroundStandingBase || !flag || !base.owner.IsStudent || base.owner.IsDead || base.owner.IsStun || isSpectatorView || target != cameraPos_Stand)
		{
			_sportsCameraExiting = false;
			return;
		}
		_sportsExitElapsed += Mathf.Max(0f, dt);
		float progress = Mathf.Clamp01(_sportsExitElapsed / 0.3f);
		Vector3 vector5 = EvaluateSportsTransitionProgress(entering: false, progress);
		EvaluateSportsTransitionPose(_sportsCameraParallel, entering: false, progress, out var position, out var angles);
		Vector3 position2 = target.position;
		Vector3 vector6 = Vector3.Lerp(_sportsBlendPosition, position2, vector5.x);
		vector6.y = Mathf.Lerp(_sportsBlendPosition.y, position2.y, vector5.y);
		vector6 += Quaternion.Euler(0f, base.owner.Rotation.y, 0f) * position;
		vector6 = position2 + ConstrainCameraOffset(position2, vector6 - position2);
		Quaternion rotation = Quaternion.Slerp(_sportsBlendRotation, target.rotation, vector5.z) * Quaternion.Euler(angles);
		if (_sportsExitElapsed >= 0.3f)
		{
			_sportsCameraExiting = false;
		}
		WritePlaygroundCameraPose(target, vector6, rotation);
	}

	private static float PlaygroundCameraEase(float value)
	{
		value = Mathf.Clamp01(value);
		return value * value * value * (value * (value * 6f - 15f) + 10f);
	}

	private static Vector3 EvaluateSportsTransitionProgress(bool entering, float progress)
	{
		progress = Mathf.Clamp01(progress);
		if (entering)
		{
			return new Vector3(PlaygroundCameraEase(Mathf.InverseLerp(0.05f, 0.9f, progress)), PlaygroundCameraEase(Mathf.InverseLerp(0.16f, 0.82f, progress)), PlaygroundCameraEase(Mathf.InverseLerp(0.04f, 0.94f, progress)));
		}
		float num = Mathf.InverseLerp(0.08f, 0.72f, progress);
		return new Vector3(PlaygroundCameraEase(progress), num * num, PlaygroundCameraEase(Mathf.InverseLerp(0f, 0.93f, progress)));
	}

	private static void EvaluateSportsTransitionPose(bool parallel, bool entering, float progress, out Vector3 position, out Vector3 angles)
	{
		SportsCameraKey[] array = ((!entering) ? SportsDismountKeys : (parallel ? ParallelBarsMountKeys : SingleBarMountKeys));
		progress = Mathf.Clamp01(progress);
		for (int i = 1; i < array.Length; i++)
		{
			if (!(progress > array[i].phase))
			{
				SportsCameraKey sportsCameraKey = array[i - 1];
				SportsCameraKey sportsCameraKey2 = array[i];
				float t = PlaygroundCameraEase(Mathf.InverseLerp(sportsCameraKey.phase, sportsCameraKey2.phase, progress));
				position = Vector3.Lerp(sportsCameraKey.position, sportsCameraKey2.position, t);
				angles = Vector3.Lerp(sportsCameraKey.angles, sportsCameraKey2.angles, t);
				return;
			}
		}
		position = (angles = Vector3.zero);
	}

	private static void AdvancePlaygroundCameraSpring(ref Vector3 position, ref Vector3 velocity, Vector3 target, float frequency, float dt)
	{
		if (!(dt <= 0f))
		{
			float num = Mathf.Exp((0f - frequency) * dt);
			Vector3 vector5 = position - target;
			Vector3 vector6 = (velocity + vector5 * frequency) * dt;
			position = target + (vector5 + vector6) * num;
			velocity = (velocity - vector6 * frequency) * num;
		}
	}

	private static void FollowSportsCameraHeight(ref float height, ref float velocity, float target, float dt)
	{
		if (!(dt <= 0f))
		{
			Vector3 position = new Vector3(0f, height, 0f);
			Vector3 velocity2 = new Vector3(0f, velocity, 0f);
			AdvancePlaygroundCameraSpring(ref position, ref velocity2, new Vector3(0f, target, 0f), 24f, dt);
			height = Mathf.Clamp(position.y, target - 0.075f, target + 0.075f);
			velocity = velocity2.y;
		}
	}

	private static Vector3 EvaluateSportsExertionSway(float time)
	{
		float num = PlaygroundCameraEase(time / 0.65f);
		return new Vector3((Mathf.PerlinNoise(time * 0.45f, 17.3f) - 0.5f) * 0.25f, 0f, (Mathf.PerlinNoise(29.1f, time * 0.38f) - 0.5f) * 0.2f) * num;
	}

	private static void EvaluateSportsEquipmentCameraPose(bool parallel, float phase, out Vector3 position, out Vector3 angles)
	{
		SportsCameraKey[] array = (parallel ? ParallelBarsCameraKeys : SingleBarCameraKeys);
		phase = Mathf.Repeat(phase, 1f);
		for (int i = 1; i < array.Length; i++)
		{
			if (!(phase > array[i].phase))
			{
				SportsCameraKey sportsCameraKey = array[i - 1];
				SportsCameraKey sportsCameraKey2 = array[i];
				float t = PlaygroundCameraEase(Mathf.InverseLerp(sportsCameraKey.phase, sportsCameraKey2.phase, phase));
				position = Vector3.Lerp(sportsCameraKey.position, sportsCameraKey2.position, t);
				angles = Vector3.Lerp(sportsCameraKey.angles, sportsCameraKey2.angles, t);
				return;
			}
		}
		position = array[0].position;
		angles = array[0].angles;
	}

	private void WritePlaygroundCameraPose(Transform target, Vector3 position, Quaternion rotation)
	{
		_playgroundWrittenAnchor = target;
		_playgroundAnchorPosition = target.localPosition;
		_playgroundAnchorRotation = target.localRotation;
		target.SetPositionAndRotation(position, rotation);
	}

	private void RestorePlaygroundCameraAnchor()
	{
		if (_playgroundWrittenAnchor != null)
		{
			_playgroundWrittenAnchor.localPosition = _playgroundAnchorPosition;
			_playgroundWrittenAnchor.localRotation = _playgroundAnchorRotation;
		}
		_playgroundWrittenAnchor = null;
	}

	private void CancelPlaygroundCamera()
	{
		RestorePlaygroundCameraAnchor();
		_sportsCameraEquipmentUID = 0uL;
		_sportsEntryCaptured = false;
		_sportsCameraExiting = false;
		_sportsCameraElapsed = (_sportsExitElapsed = 0f);
		_sportsMotionOffset = (_sportsMotionVelocity = Vector3.zero);
		_sportsMotionAngles = (_sportsAngularVelocity = Vector3.zero);
		_sportsHeightReady = false;
		_sportsHeightVelocity = 0f;
	}

	private static AnimationCurve BuildShowtimeAccents(params (float hit, float lead, float target)[] cues)
	{
		AnimationCurve animationCurve = new AnimationCurve();
		float num = float.NegativeInfinity;
		float value = 0f;
		for (int i = 0; i < cues.Length; i++)
		{
			(float, float, float) tuple = cues[i];
			float num2 = tuple.Item1 - tuple.Item2;
			if (num2 > num)
			{
				animationCurve.AddKey(new Keyframe(num2, value));
			}
			animationCurve.AddKey(new Keyframe(tuple.Item1, tuple.Item3));
			num = tuple.Item1;
			value = tuple.Item3;
		}
		return animationCurve;
	}

	private Vector3 GetShowtimeFace(EyeFollowComponent eyes, Vector3 fallback)
	{
		if (base.owner.IsTeacher)
		{
			Transform transform = base.owner.GetPartRoot(EUnitPartType.FaceEffect) ?? base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			if (transform != null)
			{
				return transform.position;
			}
		}
		if (!(eyes?.eye_L != null) || !(eyes.eye_R != null))
		{
			return fallback;
		}
		return (eyes.eye_L.position + eyes.eye_R.position) * 0.5f;
	}

	private Vector3 GetTeacherShowtimeChest(Vector3 face)
	{
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		if (!(partRoot != null) || !(partRoot.parent != null))
		{
			return Vector3.Lerp(base.owner.Position, face, 0.73f);
		}
		return Vector3.Lerp(partRoot.parent.position, partRoot.position, 0.5f);
	}

	private void HideShowtimeBlockers(Camera camera, EyeFollowComponent eyes, List<Unit> characters)
	{
		Transform transform = camera.transform;
		Vector3 vector5 = base.owner.Position + (_bodyRenderOffsetApplied ? _bodyPredictionOffset : Vector3.zero);
		Vector3 showtimeFace = GetShowtimeFace(eyes, (cameraPos_Stand != null) ? cameraPos_Stand.position : (vector5 + Vector3.up * playerSizeFactor));
		float num = Mathf.Max(0.5f * playerSizeFactor, Vector3.Distance(showtimeFace, vector5));
		Vector3 vector6 = (base.owner.IsTeacher ? GetTeacherShowtimeChest(showtimeFace) : Vector3.Lerp(vector5, showtimeFace, 0.73f));
		Vector3 vector7 = transform.right * (num * 0.16f);
		int rayCount = 0;
		AddSightRay(showtimeFace);
		AddSightRay(vector6);
		AddSightRay(vector6 - vector7);
		AddSightRay(vector6 + vector7);
		AddSightRay(Vector3.Lerp(vector5, showtimeFace, 0.48f));
		AddSightRay(Vector3.Lerp(vector5, showtimeFace, 0.18f));
		if (rayCount == 0)
		{
			return;
		}
		float num2 = Mathf.Max(Vector3.Distance(transform.position, vector5), Vector3.Distance(transform.position, showtimeFace)) + num;
		foreach (Unit character in characters)
		{
			if (character == base.owner || !character.IsStudent || !character.isActived || character.model == null)
			{
				continue;
			}
			Transform transform2 = character.transform;
			float num3 = num2 + 2f * transform2.lossyScale.magnitude;
			if ((transform2.position - transform.position).sqrMagnitude > num3 * num3)
			{
				continue;
			}
			Collider part = character.GetPartRoot(EUnitPartType.HitBox_Head)?.GetComponent<Collider>();
			Collider collider = character.GetPartRoot(EUnitPartType.HitBox_Body)?.GetComponent<Collider>();
			if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy)
			{
				collider = transform2.GetComponent<CapsuleCollider>();
			}
			if (!BlocksShowtimeView(part, rayCount) && !BlocksShowtimeView(collider, rayCount))
			{
				continue;
			}
			character.model.GetComponentsInChildren(includeInactive: false, _showtimeCandidateRenderers);
			foreach (Renderer showtimeCandidateRenderer in _showtimeCandidateRenderers)
			{
				if (showtimeCandidateRenderer.enabled && !showtimeCandidateRenderer.forceRenderingOff && (camera.cullingMask & (1 << showtimeCandidateRenderer.gameObject.layer)) != 0 && !(showtimeCandidateRenderer.GetComponentInParent<ObjectModel>() != character.model))
				{
					showtimeCandidateRenderer.forceRenderingOff = true;
					_showtimeHiddenRenderers.Add(showtimeCandidateRenderer);
				}
			}
		}
		_showtimeCandidateRenderers.Clear();
		void AddSightRay(Vector3 point)
		{
			Vector3 pos = camera.WorldToViewportPoint(point);
			if (!(pos.z <= camera.nearClipPlane) && !(pos.x < 0f) && !(pos.x > 1f) && !(pos.y < 0f) && !(pos.y > 1f))
			{
				Ray ray = camera.ViewportPointToRay(pos);
				_showtimeSightRays[rayCount] = ray;
				_showtimeSightDistances[rayCount++] = Vector3.Dot(point - ray.origin, ray.direction);
			}
		}
	}

	private bool BlocksShowtimeView(Collider part, int rayCount)
	{
		if (part == null || !part.enabled || !part.gameObject.activeInHierarchy)
		{
			return false;
		}
		for (int i = 0; i < rayCount; i++)
		{
			Ray ray = _showtimeSightRays[i];
			float num = _showtimeSightDistances[i];
			if (!(Vector3.Dot(part.bounds.center - ray.origin, ray.direction) >= num) && (part.Raycast(ray, out var _, num) || part.ClosestPoint(ray.origin) == ray.origin))
			{
				return true;
			}
		}
		return false;
	}

	private void RestoreShowtimeBlockers()
	{
		foreach (Renderer showtimeHiddenRenderer in _showtimeHiddenRenderers)
		{
			if (showtimeHiddenRenderer != null)
			{
				showtimeHiddenRenderer.forceRenderingOff = false;
			}
		}
		_showtimeHiddenRenderers.Clear();
	}

	private void FrameShowtime(float seconds, float duration, float songTime, float returnAt, Vector3 eye, float height, Vector3 face, float verticalFov, ref Vector3 offset, ref Quaternion rotation)
	{
		bool cameraMotionEnabled = SettingManager.CameraMotionEnabled;
		float num = Mathf.Min(cameraMotionEnabled ? 0.32f : 0.65f, duration * 0.5f);
		float num2 = Mathf.Min(ShowtimeReturnDuration, duration - num);
		float num3 = Mathf.Min(seconds, returnAt);
		float num4 = num3 / Mathf.Max(0.001f, num);
		float num5 = (cameraMotionEnabled ? ShowtimeTurn.Evaluate((num3 < 0f) ? num3 : (num4 * 0.32f)) : Mathf.SmoothStep(0f, 1f, num4));
		float num6 = Mathf.Min(duration, returnAt + num2);
		float num7 = Mathf.SmoothStep(0f, 1f, (num6 - seconds) / Mathf.Max(0.001f, num2));
		float num8 = num5 * num7;
		float num9 = (cameraMotionEnabled ? (0.6f * Mathf.SmoothStep(1f, 0f, Mathf.InverseLerp(12.1425f, 15f, songTime))) : 0f);
		float num10 = (cameraMotionEnabled ? ShowtimeCloseness.Evaluate(songTime) : 0.43f);
		float num11 = (cameraMotionEnabled ? (ShowtimeSideDegrees.Evaluate(songTime) * Mathf.Lerp(0.5f, 1f, num9)) : 0f);
		float angle = Mathf.Lerp(num11 * 0.2f, ShowtimeBankDegrees.Evaluate(songTime), num9);
		float num12 = ShowtimeDollyStops.Evaluate(songTime) * num9;
		Vector3 vector5 = Vector3.ProjectOnPlane(offset, Vector3.up);
		Transform transform = base.owner.transform;
		Vector3 vector6 = ((transform != null) ? Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized : Vector3.zero);
		if (vector6.sqrMagnitude < 0.001f)
		{
			vector6 = Vector3.ProjectOnPlane(rotation * Vector3.forward, Vector3.up).normalized;
		}
		float num13 = 180f + Vector3.SignedAngle(-vector5, vector6, Vector3.up);
		float num14 = num11 * 2.25f + (cameraMotionEnabled ? ShowtimeOpeningArc.Evaluate(songTime) : 0f);
		Quaternion quaternion = Quaternion.AngleAxis(((cameraMotionEnabled && returnAt >= num && duration >= 1.12f) ? (num13 * num5 + (360f - num13) * num5 * (1f - num7)) : (num13 * num8)) + num14 * num8, Vector3.up);
		float num15 = Mathf.Min(height * 0.78f, 1.12f * playerSizeFactor);
		float num16 = Mathf.Min(height * 1.58f, 2.95f * playerSizeFactor);
		float num17 = num16 * Mathf.Pow(num15 / num16, Mathf.Lerp(num10, 0.5f, num9)) * Mathf.Pow(2f, 0f - num12);
		float t = (cameraMotionEnabled ? Mathf.InverseLerp(num16, num15, num17) : num10);
		float num18 = height * (Mathf.Lerp(-0.05f, 0.01f, t) - 0.045f * num12);
		float num19 = 0.85f * (base.owner.IsTeacher ? 1.44f : 1f);
		offset = quaternion * vector5.normalized * Mathf.Lerp(vector5.magnitude, num17 * num19, num8) + Vector3.up * Mathf.Lerp(offset.y, num18 * num19, num8);
		if (base.owner.IsTeacher)
		{
			Vector3 teacherShowtimeChest = GetTeacherShowtimeChest(face);
			offset += (teacherShowtimeChest - eye) * num8;
			Quaternion b = Quaternion.LookRotation(teacherShowtimeChest - (eye + offset), Vector3.up);
			b *= Quaternion.AngleAxis(angle, Vector3.forward);
			rotation = Quaternion.Slerp(quaternion * rotation, b, num8);
			return;
		}
		Vector3 vector7 = Vector3.ClampMagnitude(face - eye, height * 0.85f);
		if (_showtimeFaceSeconds < 0f || seconds < _showtimeFaceSeconds)
		{
			_showtimeFaceOffset = vector7;
			_showtimeFaceVelocity = Vector3.zero;
		}
		else
		{
			AdvancePlaygroundCameraSpring(ref _showtimeFaceOffset, ref _showtimeFaceVelocity, vector7, 13f, seconds - _showtimeFaceSeconds);
		}
		_showtimeFaceSeconds = seconds;
		float num20 = Mathf.Lerp(0.14f, 0.32f, t);
		Vector3 vector8 = _showtimeFaceOffset * num20;
		if (cameraMotionEnabled)
		{
			Vector3 vector9 = Vector3.Cross(Vector3.up, vector6);
			vector8 += vector9 * (Vector3.Dot(_showtimeFaceOffset, vector9) * (0.85f - num20));
		}
		offset += vector8 * num8;
		float num21 = Mathf.Max(0f, num12);
		float num22 = Mathf.Lerp(0.58f, 0.84f, t) + 0.06f * num21;
		float num23 = Mathf.Lerp(0.27f, 0.065f, t) - 0.11f * num21;
		Quaternion quaternion2 = Quaternion.LookRotation(eye + _showtimeFaceOffset * num22 - Vector3.up * (height * num23) - (eye + offset), Vector3.up);
		quaternion2 *= Quaternion.AngleAxis(angle, Vector3.forward);
		Vector3 vector10 = eye + _showtimeFaceOffset + Vector3.up * (0.29f * height);
		Vector3 vector11 = Quaternion.Inverse(quaternion2) * (vector10 - (eye + offset));
		float num24 = Mathf.Atan(0.72f * Mathf.Tan(verticalFov * 0.5f * (MathF.PI / 180f)));
		float num25 = Mathf.Max(0f, Mathf.Atan2(vector11.y, vector11.z) - num24);
		quaternion2 *= Quaternion.AngleAxis((0f - num25) * 57.29578f, Vector3.right);
		rotation = Quaternion.Slerp(quaternion * rotation, quaternion2, num8);
	}

	internal void OnPlayerSizeChanged(float factor, Transform eye, Vector3 oldEyePosition, bool smooth)
	{
		playerSizeFactor = factor;
		RefreshSizeRig();
		if (smooth && !(eye == null) && !(eye != VirtualCamera?.Follow) && eye.IsChildOf(base.owner.transform) && TryGetCameraAnchorBaseLocalPos(eye, out var baseLocalPos))
		{
			_postureTransitionTarget = eye;
			_postureTransitionTime = 0f;
			_postureTransitionOffset = ((eye.parent != null) ? eye.parent.InverseTransformPoint(oldEyePosition) : oldEyePosition) - baseLocalPos;
			eye.localPosition = baseLocalPos + _postureTransitionOffset;
		}
	}

	private void RefreshSizeRig()
	{
		CameraCtr cameraCtr = ((playerSizeFactor != 1f && !isSpectatorView && MonoSingletonT<SceneManager>.IsSingletonActive()) ? MonoSingletonT<SceneManager>.Instance.CameraCtr : null);
		Transform transform = ((cameraCtr != null) ? cameraCtr.mousePos : null);
		if (scaledMouth != transform)
		{
			if (scaledMouth != null)
			{
				scaledMouth.localPosition = mouthBasePosition;
				scaledMouth.localScale = mouthBaseScale;
			}
			scaledMouth = transform;
			if (transform != null)
			{
				mouthBasePosition = transform.localPosition;
				mouthBaseScale = transform.localScale;
				transform.localPosition = mouthBasePosition * playerSizeFactor;
				transform.localScale = mouthBaseScale * playerSizeFactor;
			}
		}
		CinemachineVirtualCamera cinemachineVirtualCamera = ((cameraCtr != null) ? cameraCtr.VirtualCamera : null);
		if (!(scaledLens == cinemachineVirtualCamera))
		{
			if (scaledLens != null)
			{
				scaledLens.m_Lens.NearClipPlane = baseNearClip;
			}
			scaledLens = cinemachineVirtualCamera;
			if (cinemachineVirtualCamera != null)
			{
				baseNearClip = cinemachineVirtualCamera.m_Lens.NearClipPlane;
				cinemachineVirtualCamera.m_Lens.NearClipPlane = baseNearClip * playerSizeFactor;
			}
		}
	}

	private void PlayStunHitCamera(bool resume = false)
	{
		if (base.owner != null && base.owner.isLocalPlayer && base.IsActive && base.owner.IsStun && !_bananaSlipActive && !isSpectatorView && !(VirtualCamera == null) && !(VirtualCamera.Follow == null))
		{
			CancelStunHitCamera();
			_stunHitCameraTarget = VirtualCamera.Follow;
			_stunHitStartRotation = _stunHitCameraTarget.rotation;
			_stunHitBaseRotation = ((base.owner.IsStudent && !IsCameraLimited()) ? Quaternion.Euler(_cameraTargetPitch, GetMovementBasisYaw(), 0f) : _stunHitStartRotation);
			_stunHitDuration = Mathf.Max(0.001f, stunViewDuration);
			_stunHitElapsed = (resume ? Mathf.Max(0f, stunViewDuration - GetStunHitRemainingTime()) : 0f);
			_stunHitCameraActive = true;
			if (!resume)
			{
				ConfigManager.CombatFeedbackSetting.stunHit.Play();
			}
		}
	}

	private float GetStunHitRemainingTime()
	{
		if (!base.owner.IsTeacher)
		{
			return base.owner.GetComponent<StudentStunComponent>()?.RemainingStunTime ?? 0f;
		}
		return base.owner.GetComponent<TeacherStunComponent>()?.RemainingStunTime ?? 0f;
	}

	private bool ApplyStunHitCamera(Transform target, float deltaTime)
	{
		if (!_stunHitCameraActive)
		{
			return false;
		}
		if (!base.owner.IsStun || base.owner.IsDead || isSpectatorView || _bananaSlipActive || target != _stunHitCameraTarget || base.owner.GetComponent<BeCatchedComponent>()?.catcher != null)
		{
			CancelStunHitCamera();
			return false;
		}
		_stunHitElapsed += Mathf.Max(0f, deltaTime);
		float stunHitRemainingTime = GetStunHitRemainingTime();
		if (stunHitRemainingTime <= 0f)
		{
			CancelStunHitCamera();
			return false;
		}
		Vector3 euler = EvaluateStunDizzySway(Time.time, _stunHitElapsed, stunHitRemainingTime, _stunHitDuration);
		EvaluateStunHitRecoil(_stunHitElapsed, out var offset, out var angles);
		float num = Mathf.SmoothStep(0f, 1f, stunHitRemainingTime / 0.18f);
		offset *= num;
		angles *= num;
		Quaternion quaternion = Quaternion.Slerp(_stunHitStartRotation, _stunHitBaseRotation, Mathf.SmoothStep(0f, 1f, _stunHitElapsed / 0.12f));
		_stunHitWrittenAnchor = target;
		_stunHitAnchorRotation = target.localRotation;
		_stunHitAnchorPosition = target.localPosition;
		Vector3 position = target.position;
		target.position = position + ConstrainCameraOffset(position, quaternion * offset);
		target.rotation = Quaternion.Euler(euler) * quaternion * Quaternion.Euler(angles);
		return true;
	}

	internal void ApplyThirdPersonStunFeedback(CinemachineVirtualCameraBase vcam, ref CameraState state)
	{
		if (thirdPersonAtStunStart == true && base.IsActive && !isSpectatorView && !base.owner.IsDead && base.owner.IsStun && SettingManager.CameraMotionEnabled && !(vcam != VirtualCamera) && !(vcam.Follow == null))
		{
			float stunHitRemainingTime = GetStunHitRemainingTime();
			EvaluateThirdPersonStunMotion(Time.time, thirdPersonStunElapsed, stunViewDuration, stunHitRemainingTime, stunFromSlip, out var offset, out var angles);
			state.PositionCorrection += ConstrainCameraOffset(state.CorrectedPosition, state.CorrectedOrientation * offset);
			state.OrientationCorrection *= Quaternion.Euler(angles);
		}
	}

	private static void EvaluateThirdPersonStunMotion(float noiseTime, float elapsed, float duration, float remaining, bool fromSlip, out Vector3 offset, out Vector3 angles)
	{
		if (fromSlip)
		{
			bool rising = elapsed >= 0.76f && remaining <= 0.42f;
			EvaluateBananaCameraMotion(noiseTime, elapsed, remaining, duration, 1f, rising, out offset, out angles);
			offset *= 0.18f;
			angles *= 0.3f;
		}
		else
		{
			EvaluateStunHitRecoil(elapsed, out var offset2, out var angles2);
			float num = Mathf.SmoothStep(0f, 1f, remaining / 0.18f);
			offset = offset2 * (1.8f * num);
			Vector3 vector5 = EvaluateStunDizzySway(noiseTime, elapsed, remaining, duration);
			angles = (angles2 * num + vector5) * 0.45f;
		}
	}

	private static Vector3 EvaluateStunDizzySway(float noiseTime, float elapsed, float remaining, float duration)
	{
		if (remaining <= 0f || duration <= 0f)
		{
			return Vector3.zero;
		}
		return SamplePeakPerlinShake(noiseTime, 7.8f, remaining, duration, 0.575f) * Mathf.SmoothStep(0f, 1f, elapsed / 0.15f) * Mathf.SmoothStep(0f, 1f, remaining / 0.18f);
	}

	private static Vector3 SamplePeakPerlinShake(float time, float amount, float remaining, float duration, float scale)
	{
		if (remaining <= 0f || duration <= 0f)
		{
			return Vector3.zero;
		}
		float num = amount * Mathf.Clamp01(remaining / duration);
		return new Vector3((Mathf.PerlinNoise(time * scale, 0f) - 0.5f) * num, (Mathf.PerlinNoise(0f, time * scale) - 0.5f) * num, 0f);
	}

	private static void EvaluateStunHitRecoil(float elapsed, out Vector3 offset, out Vector3 angles)
	{
		if (elapsed <= 0f || elapsed >= 0.78f)
		{
			offset = (angles = Vector3.zero);
		}
		else if (elapsed < 0.075f)
		{
			float num = Mathf.Clamp01(elapsed / 0.075f);
			float num2 = 1f - Mathf.Pow(1f - num, 3f);
			offset = new Vector3(0.025f, -0.025f, -0.075f) * num2;
			angles = new Vector3(-22f, 7f, -12f) * num2;
		}
		else if (elapsed < 0.2f)
		{
			float t = Mathf.SmoothStep(0f, 1f, (elapsed - 0.075f) / 0.125f);
			offset = Vector3.Lerp(new Vector3(0.025f, -0.025f, -0.075f), new Vector3(0.045f, -0.045f, -0.055f), t);
			angles = Vector3.Lerp(new Vector3(-22f, 7f, -12f), new Vector3(-15f, 10f, -16f), t);
		}
		else if (elapsed < 0.48f)
		{
			float t2 = Mathf.SmoothStep(0f, 1f, (elapsed - 0.2f) / 0.27999997f);
			offset = Vector3.Lerp(new Vector3(0.045f, -0.045f, -0.055f), new Vector3(-0.006f, 0.006f, 0.008f), t2);
			angles = Vector3.Lerp(new Vector3(-15f, 10f, -16f), new Vector3(3f, -1.5f, 2.5f), t2);
		}
		else
		{
			float num3 = 1f - Mathf.SmoothStep(0f, 1f, (elapsed - 0.48f) / 0.29999998f);
			offset = new Vector3(-0.006f, 0.006f, 0.008f) * num3;
			angles = new Vector3(3f, -1.5f, 2.5f) * num3;
		}
	}

	private void RestoreStunHitCameraAnchor()
	{
		if (_stunHitWrittenAnchor != null)
		{
			_stunHitWrittenAnchor.localRotation = _stunHitAnchorRotation;
			_stunHitWrittenAnchor.localPosition = _stunHitAnchorPosition;
		}
		_stunHitWrittenAnchor = null;
	}

	private void CancelStunHitCamera()
	{
		RestoreStunHitCameraAnchor();
		_stunHitCameraActive = false;
		_stunHitCameraTarget = null;
		_stunHitElapsed = (_stunHitDuration = 0f);
	}
}
