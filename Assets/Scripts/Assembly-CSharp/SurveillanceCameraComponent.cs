using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class SurveillanceCameraComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IClassroomMechanism
{
	private sealed class SurveillanceLightVisual
	{
		private const double SampleInterval = 0.05;

		private static readonly int BeamDepthId = Shader.PropertyToID("_BeamDepth");

		private static readonly int BeamAppearanceId = Shader.PropertyToID("_BeamAppearance");

		private readonly Transform lens;

		private readonly Transform visualMesh;

		private readonly MeshRenderer visualRenderer;

		private readonly MeshRenderer sourceRenderer;

		private readonly Vector3 beamTip;

		private readonly Vector3 beamLength;

		private readonly MaterialPropertyBlock materialProperties;

		private readonly LevelSceneSetting settings;

		private float appliedFadeFraction = -1f;

		private float appliedOpacity = -1f;

		private double nextSample;

		private SurveillanceLightVisual(Transform lens, MeshRenderer visualRenderer, MeshRenderer sourceRenderer, Vector3 beamTip, Vector3 beamEnd, MaterialPropertyBlock materialProperties)
		{
			this.lens = lens;
			this.visualRenderer = visualRenderer;
			visualMesh = visualRenderer.transform;
			this.sourceRenderer = sourceRenderer;
			this.beamTip = beamTip;
			beamLength = beamEnd - beamTip;
			this.materialProperties = materialProperties;
			if (materialProperties != null)
			{
				settings = ConfigManager.LevelSceneSetting;
				UpdateAppearance();
			}
		}

		public static SurveillanceLightVisual Create(GameObject workLight, Transform lens, Material visualMaterial)
		{
			if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null || workLight == null || GroundMask == 0 || !workLight.TryGetComponent<MeshRenderer>(out var component) || !component.enabled || !workLight.TryGetComponent<MeshFilter>(out var component2))
			{
				return null;
			}
			Mesh sharedMesh = component2.sharedMesh;
			if (sharedMesh == null || !sharedMesh.isReadable)
			{
				return null;
			}
			Transform transform = workLight.transform;
			if (lens.IsChildOf(transform))
			{
				return null;
			}
			Vector3 rhs = transform.localToWorldMatrix.transpose.MultiplyVector(lens.forward);
			float num = float.PositiveInfinity;
			float num2 = float.NegativeInfinity;
			Vector3 vector = default;
			Vector3 beamEnd = default;
			Vector3[] vertices = sharedMesh.vertices;
			foreach (Vector3 vector2 in vertices)
			{
				float num3 = Vector3.Dot(vector2, rhs);
				if (num3 < num)
				{
					num = num3;
					vector = vector2;
				}
				if (num3 > num2)
				{
					num2 = num3;
					beamEnd = vector2;
				}
			}
			float num4 = num2 - num;
			if (num4 <= 0.001f)
			{
				return null;
			}
			GameObject gameObject = new GameObject("Beam Mesh", typeof(MeshFilter), typeof(MeshRenderer));
			gameObject.layer = workLight.layer;
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			gameObject.GetComponent<MeshFilter>().sharedMesh = sharedMesh;
			MeshRenderer component3 = gameObject.GetComponent<MeshRenderer>();
			MaterialPropertyBlock materialPropertyBlock = null;
			if (visualMaterial != null)
			{
				component3.sharedMaterial = visualMaterial;
				materialPropertyBlock = new MaterialPropertyBlock();
				materialPropertyBlock.SetVector(BeamDepthId, new Vector4(rhs.x, rhs.y, rhs.z, 0f - num) / num4);
			}
			else
			{
				component3.sharedMaterials = component.sharedMaterials;
			}
			component3.shadowCastingMode = component.shadowCastingMode;
			component3.receiveShadows = component.receiveShadows;
			component3.lightProbeUsage = component.lightProbeUsage;
			component3.reflectionProbeUsage = component.reflectionProbeUsage;
			component3.probeAnchor = component.probeAnchor;
			component3.allowOcclusionWhenDynamic = component.allowOcclusionWhenDynamic;
			component3.renderingLayerMask = component.renderingLayerMask;
			component3.sortingLayerID = component.sortingLayerID;
			component3.sortingOrder = component.sortingOrder;
			component.enabled = false;
			return new SurveillanceLightVisual(lens, component3, component, vector, beamEnd, materialPropertyBlock);
		}

		public void UpdateLength(double now)
		{
			if (!(now < nextSample) && !(visualMesh == null) && !(lens == null))
			{
				nextSample = now + 0.05;
				UpdateAppearance();
				Transform parent = visualMesh.parent;
				Vector3 position = lens.position;
				Vector3 forward = lens.forward;
				float num = Vector3.Dot(parent.TransformPoint(beamTip) - position, forward);
				float num2 = Vector3.Dot(parent.TransformVector(beamLength), forward);
				float num3 = num + num2;
				float num4 = 1f;
				if (num2 > 0.001f && num3 > 0.001f && Physics.Raycast(position, forward, out var hitInfo, num3, GroundMask, QueryTriggerInteraction.Ignore))
				{
					num4 = Mathf.Clamp01((hitInfo.distance - num) / num2);
				}
				if (!Mathf.Approximately(visualMesh.localScale.z, num4))
				{
					visualMesh.localPosition = beamTip * (1f - num4);
					visualMesh.localScale = Vector3.one * num4;
				}
			}
		}

		private void UpdateAppearance()
		{
			if (!(settings == null))
			{
				float num = Mathf.Clamp(settings.surveillanceBeamFadeFraction, 0.01f, 1f);
				float num2 = Mathf.Clamp01(settings.surveillanceBeamOpacity);
				if (appliedFadeFraction != num || appliedOpacity != num2)
				{
					materialProperties.SetVector(BeamAppearanceId, new Vector4(num, num2, 0f, 0f));
					visualRenderer.SetPropertyBlock(materialProperties);
					appliedFadeFraction = num;
					appliedOpacity = num2;
				}
			}
		}

		public void Release()
		{
			if (visualMesh != null)
			{
				visualMesh.gameObject.SetActive(value: false);
				UnityEngine.Object.Destroy(visualMesh.gameObject);
			}
			if (sourceRenderer != null)
			{
				sourceRenderer.enabled = true;
			}
		}
	}

	private bool alarmSoundPlaying;

	private static readonly int GroundMask = LayerMask.GetMask("Ground");

	private const double AlarmLightInterval = 0.3;

	private const float AlarmTurnSpeed = 120f;

	private const float ReturnTolerance = 1f;

	private Quaternion pausedPatrolRotation;

	private Vector3 initialPivotEulerAngles;

	private double phase;

	private double stateStartTime;

	private double stateEndTime;

	private double nextDetection;

	private double nextStateRequest;

	private bool receivedState;

	private SurveillanceCameraState_S2C? lastPublishedState;

	private bool alarmNotified;

	private SurveillanceCameraState notifiedState;

	private readonly MechanismAvailabilityPulse availabilityPulse = new MechanismAvailabilityPulse();

	private Material appliedMaterial;

	private Renderer[] modelRenderers;

	private Renderer[] workLightRenderers;

	private bool workLightVisible;

	private SurveillanceLightVisual lightVisual;

	private SurveillanceLightTrigger lightTrigger;

	private Vector3 selectedHitPoint;

	private AutoSyncObject yawPivotModel;

	private bool pendingRotationSync;

	private bool stayingAtYawLimit;

	private bool? appliedModelVisible;

	private bool? appliedLightVisible;

	public SurveillanceCameraConfig Config { get; private set; }

	public SurveillanceCameraState State { get; private set; }

	public ulong AlarmTargetUID { get; private set; }

	public float CurrentYaw
	{
		get
		{
			if (!(Config != null) || !(Config.yawPivot != null))
			{
				return 0f;
			}
			return Config.yawPivot.localEulerAngles.y;
		}
	}

	public bool IsActivated
	{
		get
		{
			SurveillanceCameraState state = State;
			return state == SurveillanceCameraState.Scanning || state == SurveillanceCameraState.Alarm || state == SurveillanceCameraState.Cooldown || state == SurveillanceCameraState.Returning;
		}
	}

	private static bool IsAuthority => NetRuntime.IsAuthority;

	private static double Now => Time.timeAsDouble;

	private bool CanMonitor
	{
		get
		{
			if (Config != null && Config.isActiveAndEnabled && MonoSingletonT<ClassroomManager>.Instance != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	public bool CanPreviewAvailability
	{
		get
		{
			if (base.IsActive && Config != null && Config.isActiveAndEnabled)
			{
				return !IsActivated;
			}
			return false;
		}
	}

	public event Action<Unit> ViolationDetected;

	public event Action<ulong> AlarmStarted;

	public event Action AlarmEnded;

	public event Action<SurveillanceCameraState> StateChanged;

	public event Action<bool> WorkLightChanged;

	public void PreviewAvailability()
	{
		availabilityPulse.Preview();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		ReleaseModel();
		Config = obj.GetComponent<SurveillanceCameraConfig>();
		SetWorkLightVisible(working: false);
		if (Config == null)
		{
			return;
		}
		if (Config.yawPivot == null || Config.yawPivot == obj.transform || !Config.yawPivot.IsChildOf(obj.transform) || Config.lens == null || Config.lens == Config.yawPivot || !Config.lens.IsChildOf(Config.yawPivot))
		{
			Debug.LogError("摄像头配置和监控组件属于根 Unit；Yaw Pivot 必须是根节点下的独立摇摆节点，Lens 必须在 Yaw Pivot 下。", obj);
			Config = null;
			return;
		}
		yawPivotModel = Config.yawPivot.GetComponent<AutoSyncObject>();
		if (yawPivotModel == null)
		{
			Debug.LogError("Yaw Pivot 需要 AutoSyncObject，由它对应的 Unit 同步旋转；markUnitID 可以为 0。", obj);
			Config = null;
			return;
		}
		availabilityPulse.Bind(Config.transform);
		lightTrigger = ((Config.workLight != null) ? Config.workLight.GetComponent<SurveillanceLightTrigger>() : null);
		lightVisual = SurveillanceLightVisual.Create(Config.workLight, Config.lens, Config.workLightVisualMaterial);
		workLightRenderers = ((Config.workLight != null) ? Config.workLight.GetComponentsInChildren<Renderer>(includeInactive: true) : null);
		modelRenderers = Config.GetComponentsInChildren<Renderer>(includeInactive: true);
		initialPivotEulerAngles = Config.yawPivot.localEulerAngles;
		ResetState();
		ForceSyncRotation();
	}

	public override void OnActive()
	{
		ResetState();
	}

	private void ResetState()
	{
		SetWorkLightVisible(working: false);
		State = SurveillanceCameraState.Disabled;
		AlarmTargetUID = 0uL;
		stateStartTime = Now;
		stateEndTime = 0.0;
		nextDetection = 0.0;
		stayingAtYawLimit = false;
		if (Config != null && IsAuthority)
		{
			phase = Mathf.Clamp(Config.initialYaw, Config.minYaw, Config.maxYaw) - Config.minYaw;
			ApplyPose(Now);
		}
		UpdateStateNotifications();
	}

	public override void OnUpdate(float iDt)
	{
		if (!base.IsActive || Config == null || Config.yawPivot == null || Config.lens == null)
		{
			return;
		}
		double now = Now;
		if (!IsAuthority)
		{
			if (!receivedState)
			{
				UnitMessageHandler.RequestMechanismState(base.owner.UID, ref nextStateRequest);
			}
			UpdateStateNotifications();
			return;
		}
		if (pendingRotationSync)
		{
			ForceSyncRotation();
		}
		if (!CanMonitor)
		{
			if (State != SurveillanceCameraState.Disabled)
			{
				ResetState();
				PublishState();
				ForceSyncRotation();
			}
			if (availabilityPulse.IsPreviewing || availabilityPulse.IsPlaying)
			{
				UpdateStateNotifications();
			}
			return;
		}
		RefreshMechanismAvailability();
		if (!base.IsActive || Config == null)
		{
			return;
		}
		if (State == SurveillanceCameraState.Alarm)
		{
			Unit student = MonoSingletonT<UnitManager>.Instance?.GetUnitByUID(AlarmTargetUID);
			if (now >= stateEndTime || !IsMonitoredStudent(student) || !IsStudentInBeam(student))
			{
				ChangeState(SurveillanceCameraState.Returning, now, 0.0, 0uL);
			}
			else
			{
				TurnToStudent(student, iDt);
			}
		}
		else if (State == SurveillanceCameraState.Returning)
		{
			Transform yawPivot = Config.yawPivot;
			yawPivot.localRotation = Quaternion.RotateTowards(yawPivot.localRotation, pausedPatrolRotation, 120f * iDt);
			if (Quaternion.Angle(yawPivot.localRotation, pausedPatrolRotation) <= 1f)
			{
				nextDetection = now + (double)ConfigManager.LevelSceneSetting.surveillanceDetectionInterval;
				ChangeState(SurveillanceCameraState.Scanning, now, 0.0, 0uL);
			}
		}
		else if (State == SurveillanceCameraState.Cooldown && now >= stateEndTime)
		{
			nextDetection = now;
			ChangeState(SurveillanceCameraState.Scanning, stateEndTime, 0.0, 0uL);
		}
		if (!base.IsActive || Config == null)
		{
			return;
		}
		ApplyPose(now);
		if (State == SurveillanceCameraState.Scanning && now >= nextDetection)
		{
			nextDetection = now + (double)Mathf.Max(0.02f, ConfigManager.LevelSceneSetting.surveillanceDetectionInterval);
			Unit unit = FindViolation();
			if (unit != null)
			{
				pausedPatrolRotation = Config.yawPivot.localRotation;
				TurnToStudent(unit, iDt);
				ChangeState(SurveillanceCameraState.Alarm, now, ConfigManager.LevelSceneSetting.surveillanceAlarmDuration, unit.UID);
				if (!base.IsActive || Config == null)
				{
					return;
				}
				ViolationDetected?.Invoke(unit);
				if (!base.IsActive || Config == null)
				{
					return;
				}
			}
		}
		UpdateStateNotifications();
	}

	private double PhaseAt(double now)
	{
		if (State == SurveillanceCameraState.Scanning || State == SurveillanceCameraState.Cooldown)
		{
			return phase + Math.Max(0.0, now - stateStartTime) * (double)Mathf.Max(0f, ConfigManager.LevelSceneSetting.surveillanceYawSpeed);
		}
		return phase;
	}

	private static Vector3 GetAlarmAimPoint(Unit student)
	{
		Transform partRoot = student.GetPartRoot(EUnitPartType.HitBox_Body);
		if (partRoot != null)
		{
			return partRoot.position;
		}
		Transform partRoot2 = student.GetPartRoot(EUnitPartType.HeadPosition);
		if (!(partRoot2 != null))
		{
			return student.Position;
		}
		return partRoot2.position;
	}

	private void TurnToStudent(Unit student, float dt)
	{
		Transform yawPivot = Config.yawPivot;
		Transform lens = Config.lens;
		Vector3 toDirection = GetAlarmAimPoint(student) - lens.position;
		if (!(toDirection.sqrMagnitude < 1E-06f))
		{
			Quaternion to = Quaternion.FromToRotation(lens.forward, toDirection) * yawPivot.rotation;
			yawPivot.rotation = Quaternion.RotateTowards(yawPivot.rotation, to, 120f * dt);
		}
	}

	private void ApplyPose(double now)
	{
		if (!IsAuthority || Config == null || Config.yawPivot == null)
		{
			return;
		}
		SurveillanceCameraState state = State;
		if (state != SurveillanceCameraState.Alarm && state != SurveillanceCameraState.Returning)
		{
			double num = Math.Max(0.0, Config.maxYaw - Config.minYaw);
			double num2 = (double)Mathf.Max(0f, ConfigManager.LevelSceneSetting.surveillanceYawSpeed) * (double)Mathf.Max(0f, ConfigManager.LevelSceneSetting.surveillanceYawLimitStayTime);
			double num3 = ((num > 0.0) ? (PhaseAt(now) % (2.0 * (num + num2))) : 0.0);
			bool flag = false;
			float y;
			if (num <= 0.0)
			{
				y = Config.minYaw;
			}
			else if (num3 < num)
			{
				y = Config.minYaw + (float)num3;
			}
			else if (num3 < num + num2)
			{
				y = Config.maxYaw;
				flag = true;
			}
			else if (num3 < 2.0 * num + num2)
			{
				y = Config.maxYaw - (float)(num3 - num - num2);
			}
			else
			{
				y = Config.minYaw;
				flag = true;
			}
			Config.yawPivot.localRotation = Quaternion.Euler(initialPivotEulerAngles.x, y, initialPivotEulerAngles.z);
			bool num4 = flag && !stayingAtYawLimit;
			stayingAtYawLimit = flag;
			if (num4)
			{
				ForceSyncRotation();
			}
		}
	}

	private void ChangeState(SurveillanceCameraState state, double time, double duration, ulong targetUID)
	{
		phase = PhaseAt(time);
		stateStartTime = time;
		stateEndTime = time + duration;
		AlarmTargetUID = targetUID;
		State = state;
		ApplyPose(Now);
		ForceSyncRotation();
		PublishState();
		UpdateStateNotifications();
	}

	private void ForceSyncRotation()
	{
		if (IsAuthority)
		{
			pendingRotationSync = true;
			Unit yawPivotUnit = GetYawPivotUnit();
			if (yawPivotUnit != null && yawPivotUnit.isLocal && NetRuntime.IsConnected)
			{
				yawPivotUnit.GetComponent<SyncTransformComponet>().ForceSendTransformSync();
				pendingRotationSync = false;
			}
		}
	}

	private Unit GetYawPivotUnit()
	{
		if (yawPivotModel == null || MonoSingletonT<UnitManager>.Instance == null)
		{
			return null;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(yawPivotModel.UID);
		if (unitByUID == null || !unitByUID.isActived || unitByUID.model != yawPivotModel || unitByUID.GetComponent<SyncTransformComponet>() == null)
		{
			return null;
		}
		return unitByUID;
	}

	private void PublishState()
	{
		if (!NetRuntime.IsServer || MonoSingletonT<RoomManager>.Instance == null || base.owner == null)
		{
			return;
		}
		SurveillanceCameraState_S2C surveillanceCameraState_S2C = CreateState();
		SurveillanceCameraState_S2C? surveillanceCameraState_S2C2 = lastPublishedState;
		if (surveillanceCameraState_S2C2.HasValue)
		{
			SurveillanceCameraState_S2C valueOrDefault = surveillanceCameraState_S2C2.GetValueOrDefault();
			if (valueOrDefault.unitUID == surveillanceCameraState_S2C.unitUID && valueOrDefault.state == surveillanceCameraState_S2C.state && valueOrDefault.endTime == surveillanceCameraState_S2C.endTime && valueOrDefault.targetUID == surveillanceCameraState_S2C.targetUID)
			{
				return;
			}
		}
		lastPublishedState = surveillanceCameraState_S2C;
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(ToNetworkState(surveillanceCameraState_S2C));
	}

	private SurveillanceCameraState_S2C CreateState()
	{
		return new SurveillanceCameraState_S2C
		{
			unitUID = base.owner.UID,
			state = State,
			endTime = stateEndTime,
			targetUID = AlarmTargetUID
		};
	}

	private static SurveillanceCameraState_S2C ToNetworkState(SurveillanceCameraState_S2C snapshot)
	{
		SurveillanceCameraState state = snapshot.state;
		snapshot.endTime = ((state == SurveillanceCameraState.Alarm || state == SurveillanceCameraState.Cooldown) ? (NetRuntime.SessionTime + (snapshot.endTime - Now)) : 0.0);
		return snapshot;
	}

	internal void SendCurrentState(NetworkConnectionToClient connection)
	{
		if (base.IsActive && Config != null)
		{
			connection.Send(ToNetworkState(CreateState()));
		}
	}

	public void ApplyNetworkState(SurveillanceCameraState_S2C value)
	{
		if (!IsAuthority && base.owner != null && value.unitUID == base.owner.UID && !(Config == null) && base.IsActive)
		{
			receivedState = true;
			State = value.state;
			SurveillanceCameraState state = State;
			stateEndTime = ((state == SurveillanceCameraState.Alarm || state == SurveillanceCameraState.Cooldown) ? (Now + (value.endTime - NetRuntime.SessionTime)) : 0.0);
			AlarmTargetUID = value.targetUID;
			UpdateStateNotifications();
		}
	}

	private void SetModelVisible(bool visible)
	{
		if (modelRenderers == null || appliedModelVisible == visible)
		{
			return;
		}
		appliedModelVisible = visible;
		appliedLightVisible = null;
		Renderer[] array = modelRenderers;
		foreach (Renderer renderer in array)
		{
			if (renderer != null)
			{
				renderer.forceRenderingOff = !visible;
			}
		}
	}

	public void RefreshMechanismAvailability()
	{
		if (IsAuthority && base.IsActive && !(Config == null) && !IsActivated)
		{
			SurveillanceCameraState surveillanceCameraState = ((CanMonitor && MonoSingletonT<ClassroomManager>.Instance.CanUseMechanism) ? SurveillanceCameraState.Available : SurveillanceCameraState.Disabled);
			if (State != surveillanceCameraState)
			{
				ChangeState(surveillanceCameraState, Now, 0.0, 0uL);
			}
		}
	}

	public void ResetMechanismForRound()
	{
		if (IsAuthority)
		{
			ResetState();
			PublishState();
		}
	}

	public bool CanBeSelectedBy(Unit player)
	{
		if (base.IsActive && Config != null && Config.isActiveAndEnabled && State == SurveillanceCameraState.Available && GetYawPivotUnit() != null && player != null && player.isPlayer && player.IsTeacher && player.isActived && !player.IsDead && MonoSingletonT<ClassroomManager>.Instance != null && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return MonoSingletonT<ClassroomManager>.Instance.CanUseMechanism;
		}
		return false;
	}

	public bool CanActivateBy(Unit player, Vector3 hitPoint)
	{
		if (!IsAuthority || !CanBeSelectedBy(player) || base.owner.transform == null || player.transform == null)
		{
			return false;
		}
		if (float.IsNaN(hitPoint.x) || float.IsNaN(hitPoint.y) || float.IsNaN(hitPoint.z) || float.IsInfinity(hitPoint.x) || float.IsInfinity(hitPoint.y) || float.IsInfinity(hitPoint.z))
		{
			return false;
		}
		Transform partRoot = player.GetPartRoot(EUnitPartType.HeadPosition);
		Vector3 vector = ((partRoot != null) ? partRoot.position : (player.Position + Vector3.up * 1.6f));
		Vector3 vector2 = hitPoint - vector;
		float magnitude = vector2.magnitude;
		Vector3 vector3 = hitPoint - player.Position;
		vector3.y = 0f;
		if (magnitude < 0.001f || magnitude > ConfigManager.LevelInteractionSetting.rayDistance + 0.5f || vector3.magnitude > ConfigManager.LevelInteractionSetting.teacherDistance + 0.5f)
		{
			return false;
		}
		RaycastHit[] array = Physics.RaycastAll(vector, vector2 / magnitude, magnitude + 0.2f, player.IsTeacher ? ConstantDefine.InteractionLayerMask_Teacher : ConstantDefine.InteractionLayerMask_Student, QueryTriggerInteraction.UseGlobal);
		float num = float.MaxValue;
		Transform transform = null;
		RaycastHit[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			RaycastHit raycastHit = array2[i];
			if (!raycastHit.collider.transform.IsChildOf(player.transform) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				transform = raycastHit.collider.transform;
			}
		}
		if (transform != null)
		{
			return transform.IsChildOf(base.owner.transform);
		}
		return false;
	}

	public void ActivateMechanism(Unit teacher)
	{
		if (IsAuthority && State == SurveillanceCameraState.Available)
		{
			ChangeState(SurveillanceCameraState.Scanning, Now, 0.0, 0uL);
		}
	}

	public bool TryDebugActivate(Unit teacher)
	{
		if (!NetRuntime.IsServer || !CanPreviewAvailability || !CanMonitor)
		{
			return false;
		}
		ChangeState(SurveillanceCameraState.Scanning, Now, 0.0, 0uL);
		return true;
	}

	public void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance?.localPlayer))
		{
			interectDatas.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Unit_Interact_Enable")));
		}
	}

	public void Interect(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType == eCmdType.Interect1 && clickType == eClickType.Down && CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance?.localPlayer) && MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var hit) == base.owner)
		{
			selectedHitPoint = hit.point;
			ActivateSurveillanceCamera_C2S activateSurveillanceCamera_C2S = new ActivateSurveillanceCamera_C2S
			{
				cameraUID = base.owner.UID,
				hitPoint = selectedHitPoint
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().OnActivateSurveillanceCamera(connectByPlayerUID, activateSurveillanceCamera_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(activateSurveillanceCamera_C2S);
			}
		}
	}

	public void OnSelect(Unit from, RaycastHit hit)
	{
		if (CanBeSelectedBy(from))
		{
			selectedHitPoint = hit.point;
			if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
			{
				SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
				{
					Target = base.owner
				}).Forget();
				MsgCenter.Broadcast(310, argument0: true);
			}
		}
	}

	public void OnDisSelect()
	{
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		}
	}

	public void OnUse(bool use, bool result)
	{
	}

	private Unit FindViolation()
	{
		if (MonoSingletonT<UnitManager>.Instance == null || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return null;
		}
		Unit best = null;
		float bestDot = -1f;
		float bestDistance = float.MaxValue;
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (!IsMonitoredStudent(player))
			{
				continue;
			}
			if (!HasViolatingItem(player))
			{
				bool num;
				if (!MonoSingletonT<ClassroomManager>.Instance.IsRadioExerciseClass)
				{
					StudentComputerExpressionComponent component = player.GetComponent<StudentComputerExpressionComponent>();
					if (component == null)
					{
						continue;
					}
					num = component.IsPlayingGame;
				}
				else
				{
					StudentRadioExercisePoseComponent component2 = player.GetComponent<StudentRadioExercisePoseComponent>();
					if (component2 == null)
					{
						continue;
					}
					num = component2.TryGetActiveTrick(out var _, out var _);
				}
				if (!num)
				{
					continue;
				}
			}
			CheckStudentInBeam(player, ref best, ref bestDot, ref bestDistance);
		}
		return best;
	}

	private bool IsStudentInBeam(Unit student)
	{
		Unit best = null;
		float bestDot = -1f;
		float bestDistance = float.MaxValue;
		CheckStudentInBeam(student, ref best, ref bestDot, ref bestDistance);
		return best != null;
	}

	private void CheckStudentInBeam(Unit student, ref Unit best, ref float bestDot, ref float bestDistance)
	{
		if (lightTrigger != null)
		{
			CheckLightContact(student, EUnitPartType.HitBox_Head, ref best, ref bestDot, ref bestDistance);
			CheckLightContact(student, EUnitPartType.HitBox_Body, ref best, ref bestDot, ref bestDistance);
			return;
		}
		Transform partRoot = student.GetPartRoot(EUnitPartType.HeadPosition);
		Vector3 vector = ((partRoot != null) ? partRoot.position : (student.Position + Vector3.up * 1.4f));
		ConsiderTargetPoint(student, vector, ref best, ref bestDot, ref bestDistance);
		ConsiderTargetPoint(student, Vector3.Lerp(student.Position, vector, 0.7f), ref best, ref bestDot, ref bestDistance);
	}

	private void CheckLightContact(Unit student, EUnitPartType part, ref Unit best, ref float bestDot, ref float bestDistance)
	{
		if (lightTrigger.TryGetContactPoint(student.GetPartRoot(part), Config.lens.position, out var point))
		{
			ConsiderTargetPoint(student, point, ref best, ref bestDot, ref bestDistance);
		}
	}

	private void ConsiderTargetPoint(Unit student, Vector3 position, ref Unit best, ref float bestDot, ref float bestDistance)
	{
		Vector3 position2 = Config.lens.position;
		Vector3 vector = position - position2;
		float magnitude = vector.magnitude;
		float num = ((magnitude < 0.0001f) ? 1f : Vector3.Dot(Config.lens.forward, vector / magnitude));
		if ((!(lightTrigger == null) || (!(magnitude > ConfigManager.LevelSceneSetting.surveillanceDetectionDistance) && !(num < Mathf.Cos(ConfigManager.LevelSceneSetting.surveillanceFieldOfView * 0.5f * (MathF.PI / 180f))))) && (best == null || num > bestDot || (num == bestDot && (magnitude < bestDistance || (magnitude == bestDistance && student.UID < best.UID)))) && (!(magnitude > 0f) || !Physics.Raycast(position2, vector / magnitude, magnitude, GroundMask, QueryTriggerInteraction.Ignore)))
		{
			best = student;
			bestDot = num;
			bestDistance = magnitude;
		}
	}

	private static bool IsMonitoredStudent(Unit student)
	{
		if (student != null && student.isActived && !student.IsDead && student.transform != null && student.gameObject.activeInHierarchy && student.isPlayer)
		{
			return student.UnitSubType == EUnitSubType.Student;
		}
		return false;
	}

	private static bool HasViolatingItem(Unit student)
	{
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(student.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit = mountedUnits[i];
			if (unit == null || !unit.isActived || unit.IsDead || unit.UnitType != EUnitType.StudentTrickItem)
			{
				continue;
			}
			EUnitSubType unitSubType = unit.UnitSubType;
			if (unitSubType == EUnitSubType.Book || unitSubType == EUnitSubType.Pen)
			{
				continue;
			}
			RoleData data = unit.GetData<RoleData>();
			if (data == null)
			{
				continue;
			}
			MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
			if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != student.UID)
			{
				continue;
			}
			EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
			if (mountingPoint != EUnitPartType.HandPosition && mountingPoint != EUnitPartType.Mouth)
			{
				continue;
			}
			if (mountingPointNet.MountingPoint == EUnitPartType.Mouth)
			{
				if (unit.GetComponent<BubbleGumComponent>() == null)
				{
					continue;
				}
				MouthItemUseComponent component = student.GetComponent<MouthItemUseComponent>();
				if (component != null && component.BalloonAvailable)
				{
					continue;
				}
			}
			return true;
		}
		return false;
	}

	private void SetWorkLightVisible(bool working, bool lightOn = true)
	{
		if (Config == null || Config.workLight == null)
		{
			return;
		}
		GameObject workLight = Config.workLight;
		if (Config.transform.IsChildOf(workLight.transform) || (Config.yawPivot != null && Config.yawPivot.IsChildOf(workLight.transform)))
		{
			return;
		}
		if (lightTrigger != null)
		{
			lightTrigger.SetDetecting(working && IsAuthority);
		}
		if (workLight.activeSelf != working)
		{
			workLight.SetActive(working);
		}
		bool flag = working & lightOn;
		if (flag)
		{
			lightVisual?.UpdateLength(Now);
		}
		if (workLightRenderers != null && appliedLightVisible != flag)
		{
			appliedLightVisible = flag;
			Renderer[] array = workLightRenderers;
			foreach (Renderer renderer in array)
			{
				if (renderer != null)
				{
					renderer.forceRenderingOff = !flag;
				}
			}
		}
		if (workLightVisible != flag)
		{
			workLightVisible = flag;
			WorkLightChanged?.Invoke(flag);
		}
	}

	private void ApplyCameraMaterial(bool working)
	{
		if (Config == null || Config.rendererList == null)
		{
			return;
		}
		Material material = (working ? Config.originalMaterial : Config.ghostMaterial);
		if (material == null || appliedMaterial == material)
		{
			return;
		}
		foreach (Renderer renderer in Config.rendererList)
		{
			if (!(renderer == null))
			{
				Material[] sharedMaterials = renderer.sharedMaterials;
				for (int i = 0; i < sharedMaterials.Length; i++)
				{
					sharedMaterials[i] = material;
				}
				renderer.sharedMaterials = sharedMaterials;
			}
		}
		appliedMaterial = material;
	}

	private void UpdateStateNotifications()
	{
		bool flag = base.IsActive && Config != null && Config.isActiveAndEnabled && IsActivated;
		bool flag2 = flag || CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance?.localPlayer) || (availabilityPulse.IsPreviewing && CanPreviewAvailability);
		availabilityPulse.Update(flag2 && !flag);
		SetModelVisible(flag2);
		TargetComponent targetComponent = MonoSingletonT<UnitManager>.Instance?.localPlayer?.GetComponent<TargetComponent>();
		if (targetComponent != null && targetComponent.curSelectTarget == base.owner && !CanBeSelectedBy(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			targetComponent.ClearSelection();
		}
		ApplyCameraMaterial(flag);
		bool flag3 = flag && State == SurveillanceCameraState.Alarm && Now < stateEndTime;
		bool play = false;
		bool lightOn = true;
		if (flag3)
		{
			double num = Math.Max(0.0, Now - (stateEndTime - (double)ConfigManager.LevelSceneSetting.surveillanceAlarmDuration));
			play = num < (double)ConfigManager.LevelSceneSetting.surveillanceAlarmSoundDuration;
			lightOn = (long)Math.Floor(num / 0.3) % 2 == 0;
		}
		UpdateAlarmSound(play);
		SetWorkLightVisible(flag, lightOn);
		if (notifiedState != State)
		{
			notifiedState = State;
			StateChanged?.Invoke(State);
		}
		if (flag3 != alarmNotified)
		{
			alarmNotified = flag3;
			if (flag3)
			{
				AlarmStarted?.Invoke(AlarmTargetUID);
			}
			else
			{
				AlarmEnded?.Invoke();
			}
		}
	}

	private void UpdateAlarmSound(bool play)
	{
		if (!IsAuthority || play == alarmSoundPlaying)
		{
			return;
		}
		alarmSoundPlaying = play;
		if (!(MonoSingletonT<AudioManager>.Instance == null) && base.owner != null)
		{
			if (play)
			{
				Vector3 position = ((Config.lens != null) ? Config.lens.position : Config.transform.position);
				PlaySoundRequest request = new PlaySoundRequest
				{
					UserUID = base.owner.UID,
					AudioName = AudioEvents.sfx_SecurityCameraAlart_sfx,
					Position = position,
					PlaySoundType = EPlaySoundType.Position
				};
				MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_SecurityCameraAlart_sfx, position, request, isCache: true);
			}
			else
			{
				MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_SecurityCameraAlart_sfx, base.owner.UID, isSync: true);
			}
		}
	}

	public override void OnPassive()
	{
		availabilityPulse.CancelPreview();
		ResetState();
		if (IsAuthority)
		{
			PublishState();
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ReleaseModel();
	}

	public override void OnRecycle()
	{
		ReleaseModel();
		ViolationDetected = null;
		AlarmStarted = null;
		AlarmEnded = null;
		StateChanged = null;
		WorkLightChanged = null;
		notifiedState = SurveillanceCameraState.Disabled;
		phase = (stateStartTime = (stateEndTime = (nextDetection = 0.0)));
		lastPublishedState = null;
		base.owner = null;
	}

	private void EndAlarm()
	{
		UpdateAlarmSound(play: false);
		if (alarmNotified)
		{
			alarmNotified = false;
			AlarmEnded?.Invoke();
		}
	}

	private void ReleaseModel()
	{
		if (IsAuthority && Config != null && Config.yawPivot != null)
		{
			SurveillanceCameraState state = State;
			if (state == SurveillanceCameraState.Alarm || state == SurveillanceCameraState.Returning)
			{
				Config.yawPivot.localRotation = pausedPatrolRotation;
			}
		}
		SetWorkLightVisible(working: false);
		lightVisual?.Release();
		lightVisual = null;
		receivedState = false;
		nextStateRequest = 0.0;
		State = SurveillanceCameraState.Disabled;
		AlarmTargetUID = 0uL;
		stateEndTime = 0.0;
		if (IsAuthority)
		{
			PublishState();
		}
		availabilityPulse.Release();
		UpdateStateNotifications();
		Config = null;
		lightTrigger = null;
		appliedMaterial = null;
		modelRenderers = null;
		workLightRenderers = null;
		selectedHitPoint = Vector3.zero;
		yawPivotModel = null;
		pendingRotationSync = false;
		stayingAtYawLimit = false;
		appliedModelVisible = (appliedLightVisible = null);
		EndAlarm();
	}
}
