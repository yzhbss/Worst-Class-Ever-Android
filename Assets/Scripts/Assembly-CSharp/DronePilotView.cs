using System;
using System.Collections.Generic;
using System.Threading;
using Cinemachine;
using Cysharp.Threading.Tasks;
using UnityEngine;

internal sealed class DronePilotView : IPlayerInputContext
{
	private const string CameraName = "Drone View";

	private const float TransitionDuration = 0.15f;

	private const float MaxYawLead = 179f;

	private static bool blendOverrideInstalled;

	private static CinemachineCore.GetBlendOverrideDelegate previousBlendOverride;

	private readonly PlayerDroneComponent pilot;

	private readonly CameraComponent bodyCamera;

	private readonly Camera outputCamera;

	private readonly CinemachineVirtualCamera view;

	private readonly CinemachineCollider obstacleAvoidance;

	private readonly Transform collisionTarget;

	private readonly int addedMask;

	private static readonly int CameraMask = -5 & ~LayerMask.GetMask("IngorePhysics", "HitBox", "HitBox_Self");

	private static readonly int CharacterMask = LayerMask.GetMask("Player", "PlayerSelf");

	private float targetYaw;

	private float targetPitch;

	private float shownYaw;

	private float shownPitch;

	private float yawRate;

	private int yawInputDirection;

	private Vector3 followCenter;

	private Vector3 followVelocity;

	private Vector3 previousCenter;

	private Vector3 cameraVelocity;

	private Vector2 cameraTilt;

	private bool followInitialized;

	private bool exitPressed;

	private bool closed;

	private Unit interactionTarget;

	private ulong interactionTargetUID;

	private uint interactionRevision;

	private readonly Action<List<InterectData>> buildInteractionPresentation;

	private UIInterectionView interactionWindow;

	private CancellationTokenSource interactionUIRequest;

	public DronePilotView(PlayerDroneComponent pilot, CameraComponent camera, DroneFlightNet state)
	{
		this.pilot = pilot;
		buildInteractionPresentation = pilot.Interaction.BuildPresentation;
		bodyCamera = camera;
		outputCamera = camera.MainCamera;
		targetYaw = (shownYaw = state.yaw);
		InstallCameraBlend();
		GameObject gameObject = new GameObject("Drone View");
		view = gameObject.AddComponent<CinemachineVirtualCamera>();
		view.m_Lens = camera.VirtualCamera.m_Lens;
		view.m_Lens.NearClipPlane = Mathf.Min(view.m_Lens.NearClipPlane, 0.05f);
		collisionTarget = new GameObject("Drone View Target").transform;
		view.LookAt = collisionTarget;
		obstacleAvoidance = gameObject.AddComponent<CinemachineCollider>();
		obstacleAvoidance.m_CollideAgainst = CameraMask & ~CharacterMask;
		obstacleAvoidance.m_Strategy = CinemachineCollider.ResolutionStrategy.PullCameraForward;
		obstacleAvoidance.m_MinimumDistanceFromTarget = 0.05f;
		obstacleAvoidance.m_MinimumOcclusionTime = 0f;
		obstacleAvoidance.m_DampingWhenOccluded = 0f;
		obstacleAvoidance.m_Damping = 0.28f;
		obstacleAvoidance.m_SmoothingTime = 0.08f;
		PositionCamera(state.position, Vector2.zero, 0f);
		view.Priority = camera.VirtualCamera.Priority + 100;
		addedMask = LayerMask.GetMask("PlayerSelf") & ~outputCamera.cullingMask;
		outputCamera.cullingMask |= addedMask;
		pilot.owner.GetComponent<TargetComponent>()?.ClearSelection();
		MonoSingletonT<InputManager>.Instance.PlayerInputContext = this;
		MonoSingletonT<InputManager>.Instance.UseInputSuspended += OnUseInputSuspended;
	}

	private void OnUseInputSuspended()
	{
		pilot.Interaction.SuspendInput();
	}

	public bool HandleButton(eCmdType command, eClickType click)
	{
		switch (command)
		{
		case eCmdType.Interect1:
			if (!exitPressed)
			{
				pilot.Interaction.HandleButton(click);
			}
			return true;
		case eCmdType.Menu:
		case eCmdType.ShowCursor:
		case eCmdType.UIEscape:
		case eCmdType.UIHorizontal:
		case eCmdType.UIVertical:
		case eCmdType.UISubmit:
		case eCmdType.UITabLeft:
		case eCmdType.UITabRight:
		case eCmdType.MicroActive:
		case eCmdType.UIFastConfirm:
		case eCmdType.UIKeyBindReset:
			return false;
		default:
			if (click == eClickType.Down && ((command == eCmdType.Crawl && MonoSingletonT<InputManager>.Instance.ActionFromGamepad(command)) || (command == eCmdType.ThrowItem && !MonoSingletonT<InputManager>.Instance.ActionFromGamepad(command))))
			{
				exitPressed = true;
			}
			return true;
		}
	}

	public void HandleAxis(eCmdType command, float delta)
	{
		switch (command)
		{
		case eCmdType.RotateCameraX:
		{
			float num = delta * bodyCamera.GetLookSensitivity(command).x;
			if (num != 0f)
			{
				int num2 = ((num > 0f) ? 1 : (-1));
				if (num2 != yawInputDirection)
				{
					targetYaw = shownYaw;
					yawRate = 0f;
					yawInputDirection = num2;
				}
				float value = Mathf.DeltaAngle(shownYaw, targetYaw) + num;
				targetYaw = Mathf.Repeat(shownYaw + Mathf.Clamp(value, -179f, 179f), 360f);
			}
			break;
		}
		case eCmdType.RotateCameraY:
			targetPitch = Mathf.Clamp(targetPitch - delta * bodyCamera.GetLookSensitivity(command).y, -80f, 80f);
			break;
		}
	}

	public void Update(Vector3 position, Vector2 tilt, float dt)
	{
		if (closed)
		{
			return;
		}
		if (view == null || outputCamera == null || exitPressed)
		{
			pilot.RequestExit();
			return;
		}
		float cameraTurnResponse = pilot.Settings.cameraTurnResponse;
		shownYaw = DroneFlight.FollowHeading(shownYaw, targetYaw, ref yawRate, cameraTurnResponse, dt);
		shownPitch = Mathf.Lerp(shownPitch, targetPitch, 1f - Mathf.Exp(-2f * dt / Mathf.Max(0.03f, cameraTurnResponse)));
		PositionCamera(position, tilt, dt);
		pilot.Interaction.TickLocal();
		RefreshInteractionPresentation();
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		Vector3 movement = Vector3.zero;
		if (instance.CanReadGameplayInput)
		{
			movement = instance.ReadMovementDirection();
			movement.y = (instance.ReadContextButton("Jump", "UseItem") ? 1f : 0f) - (instance.ReadContextButton("Crawl", "UseItem2") ? 1f : 0f);
		}
		pilot.SetLocalFlightInput(movement, shownYaw);
	}

	private void RefreshInteractionPresentation()
	{
		DroneInteraction interaction = pilot.Interaction;
		Unit selectedTarget = interaction.SelectedTarget;
		if (selectedTarget != interactionTarget || (selectedTarget?.UID ?? 0) != interactionTargetUID || interactionRevision != interaction.PresentationRevision)
		{
			ClearInteractionPresentation();
			interactionTarget = selectedTarget;
			interactionTargetUID = selectedTarget?.UID ?? 0;
			interactionRevision = interaction.PresentationRevision;
			if (selectedTarget != null)
			{
				interactionUIRequest = new CancellationTokenSource();
				ShowInteraction(selectedTarget, interactionUIRequest.Token).Forget();
			}
		}
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, interaction.IsHolding, interaction.HoldProgress);
	}

	private async UniTask ShowInteraction(Unit target, CancellationToken token)
	{
		UIInterectData data = new UIInterectData
		{
			Target = target,
			InputHandledExternally = true,
			BuildExternalPresentation = buildInteractionPresentation
		};
		(bool, UIWindow) tuple = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, data, token).SuppressCancellationThrow();
		if (!tuple.Item1 && !token.IsCancellationRequested)
		{
			interactionWindow = tuple.Item2 as UIInterectionView;
			interactionWindow?.PresentInteraction(data);
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	private void ClearInteractionPresentation()
	{
		interactionUIRequest?.Cancel();
		interactionUIRequest?.Dispose();
		interactionUIRequest = null;
		if (interactionWindow != null && SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Interection) == interactionWindow)
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
			MsgCenter.Broadcast(310, argument0: false);
		}
		interactionWindow = null;
		interactionTarget = null;
		interactionTargetUID = 0uL;
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
	}

	private void PositionCamera(Vector3 center, Vector2 tilt, float dt)
	{
		DroneSettings settings = pilot.Settings;
		Vector3 speedLimits = pilot.SpeedLimits;
		if (!followInitialized || dt <= 0f || (center - previousCenter).sqrMagnitude > 4f)
		{
			followCenter = (previousCenter = center);
			followVelocity = (cameraVelocity = Vector3.zero);
			cameraTilt = Vector2.zero;
			view.PreviousStateIsValid = false;
			followInitialized = true;
		}
		else
		{
			float t = 1f - Mathf.Exp((0f - dt) / 0.12f);
			Vector3 b = DroneFlight.ClampVelocity((center - previousCenter) / dt, speedLimits);
			cameraVelocity = Vector3.Lerp(cameraVelocity, b, t);
			previousCenter = center;
			followCenter = Vector3.SmoothDamp(followCenter, center, ref followVelocity, Mathf.Max(0.03f, settings.cameraFollowTime), float.PositiveInfinity, dt);
			followCenter = center + Vector3.ClampMagnitude(followCenter - center, Mathf.Max(0f, settings.cameraMaxLag));
			cameraTilt = Vector2.Lerp(cameraTilt, tilt, t);
		}
		float num = Mathf.Clamp01(DroneFlight.NormalizeVelocity(cameraVelocity, speedLimits).magnitude);
		Vector2 vector = new Vector2(Mathf.Max(0.3f, settings.cameraDistance), Mathf.Max(0f, settings.cameraHeight));
		float num2 = vector.magnitude + num * 0.12f;
		float x = Mathf.Clamp(shownPitch + Mathf.Atan2(vector.y, vector.x) * 57.29578f, -65f, 80f);
		Vector3 vector2 = Quaternion.Euler(x, shownYaw, 0f) * Vector3.back;
		float nearClipPlane = view.m_Lens.NearClipPlane;
		float num3 = nearClipPlane * Mathf.Tan(view.m_Lens.FieldOfView * 0.5f * (MathF.PI / 180f));
		float num4 = num3 * outputCamera.aspect;
		float cameraRadius = Mathf.Max(0.09f, Mathf.Sqrt(nearClipPlane * nearClipPlane + num3 * num3 + num4 * num4));
		obstacleAvoidance.m_CameraRadius = cameraRadius;
		Vector3 vector3 = center + Vector3.up * Mathf.Max(0f, settings.cameraAimHeight);
		collisionTarget.position = vector3;
		Vector3 vector4 = followCenter + vector2 * num2;
		Vector3 vector5 = cameraVelocity * Mathf.Max(0f, settings.cameraLookAheadTime);
		vector5.y *= 0.35f;
		vector5 = Vector3.ClampMagnitude(vector5, Mathf.Max(0f, settings.cameraMaxLag));
		Vector3 forward = vector3 + vector5 - vector4;
		Quaternion rotation = ((forward.sqrMagnitude > 1E-06f) ? Quaternion.LookRotation(forward, Vector3.up) : Quaternion.Euler(x, shownYaw, 0f));
		rotation *= Quaternion.Euler(cameraTilt.x * 0.12f, 0f, cameraTilt.y * Mathf.Clamp(settings.cameraRollInfluence, 0f, 0.12f));
		view.transform.SetPositionAndRotation(vector4, rotation);
	}

	public void Close()
	{
		if (closed)
		{
			return;
		}
		closed = true;
		ClearInteractionPresentation();
		pilot.Interaction.Close();
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.UseInputSuspended -= OnUseInputSuspended;
		}
		if (MonoSingletonT<InputManager>.IsSingletonActive() && MonoSingletonT<InputManager>.Instance.PlayerInputContext == this)
		{
			MonoSingletonT<InputManager>.Instance.PlayerInputContext = null;
		}
		if (outputCamera != null)
		{
			outputCamera.cullingMask &= ~addedMask;
		}
		if (view != null)
		{
			if (outputCamera != null)
			{
				view.transform.SetPositionAndRotation(outputCamera.transform.position, outputCamera.transform.rotation);
			}
			if (obstacleAvoidance != null)
			{
				obstacleAvoidance.enabled = false;
			}
			view.LookAt = null;
			view.Follow = null;
			view.Priority = int.MinValue;
			UnityEngine.Object.Destroy(view.gameObject, 0.25f);
		}
		if (collisionTarget != null)
		{
			UnityEngine.Object.Destroy(collisionTarget.gameObject);
		}
	}

	private static void InstallCameraBlend()
	{
		if (!blendOverrideInstalled)
		{
			previousBlendOverride = CinemachineCore.GetBlendOverride;
			CinemachineCore.GetBlendOverride = CameraBlend;
			blendOverrideInstalled = true;
		}
	}

	private static CinemachineBlendDefinition CameraBlend(ICinemachineCamera from, ICinemachineCamera to, CinemachineBlendDefinition blend, MonoBehaviour owner)
	{
		if (from?.Name == "Drone View" || to?.Name == "Drone View")
		{
			return new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 0.15f);
		}
		if (previousBlendOverride == null)
		{
			return blend;
		}
		return previousBlendOverride(from, to, blend, owner);
	}
}
