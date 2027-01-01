using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using Mirror;
using UnityEngine;
using cfg;

public sealed class DroneComponent : UnitComponent
{
	public const int UnitID = 6106;

	private const float PlaygroundSpeedMultiplier = 1.5f;

	private const int PoseRate = 30;

	private const double PoseInterval = 1.0 / 30.0;

	private const float PosePositionThreshold = 0.01f;

	private const float PoseYawThreshold = 0.15f;

	private const int MaxPoseSnapshots = 16;

	private const float MaxPoseExtrapolation = 0.1f;

	private const string FlightSpeedParameterName = "dronespeed";

	private const float FlightSoundNeutral = 0.488f;

	private readonly SortedList<double, TransformSnapshot> poses = new SortedList<double, TransformSnapshot>(16);

	private readonly DroneFlight physics = new DroneFlight();

	private DroneFlightNet state;

	private Vector3 baseSpeedLimits;

	private Vector3 movement;

	private Vector3 lastStepStart;

	private Vector3 previousShown;

	private Vector3 shownVelocity;

	private Vector3 fallVelocity;

	private Vector3 latestPoseVelocity;

	private float latestPoseYawSpeed;

	private float heading;

	private float hullExtent;

	private float fallAge;

	private float landedAge;

	private Vector3 lastSentPosition;

	private float lastSentYaw;

	private double lastPoseAt;

	private double poseSettleAt;

	private long lastPoseTick;

	private uint poseSequence;

	private uint receivedPoseSequence;

	private int floor;

	private Renderer[] renderers;

	private Vector3 modelLocalPosition;

	private Quaternion modelLocalRotation;

	private float previousShownYaw;

	private EventInstance? flightSound;

	private PARAMETER_ID? flightSpeedParameter;

	private float flightSoundSpeed;

	private float climbBoostRemaining;

	public DroneConfig Config { get; private set; }

	public Item ItemConfig { get; private set; }

	internal Vector3 SpeedLimits
	{
		get
		{
			if (!ClassroomManager.IsPlaygroundFloor(floor))
			{
				return baseSpeedLimits;
			}
			return baseSpeedLimits * 1.5f;
		}
	}

	public DronePhase Phase { get; private set; }

	public DroneFlightNet State => state;

	public ulong PilotUID { get; private set; }

	public bool IsFlying => Phase == DronePhase.Flying;

	private bool IsLocalPilot
	{
		get
		{
			if (PilotUID != 0L)
			{
				return PilotUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
			}
			return false;
		}
	}

	public Collider Hull
	{
		get
		{
			if (!(Config != null))
			{
				return null;
			}
			return Config.hitCollider;
		}
	}

	public float CollisionRadius => Mathf.Max((Config != null) ? Config.collisionRadius : 0.01f, hullExtent);

	public Vector3 DisplayPosition { get; private set; }

	public Vector2 Tilt { get; private set; }

	internal event Action<DroneComponent> FlightChanged;

	internal event Action<DroneComponent, bool> EndRequested;

	internal event Action<DroneComponent> Removed;

	public override void OnBindObj(ObjectModel obj)
	{
		ReleaseModel();
		Config = obj.GetComponent<DroneConfig>();
		if (Config == null || !Config.IsValid)
		{
			Config = null;
			return;
		}
		ItemConfig = Tables.TbItem.Get(Config.itemID);
		float num = Mathf.Max(0.1f, ItemConfig.DroneSpeed);
		baseSpeedLimits = new Vector3(num, Mathf.Max(0.1f, ItemConfig.DroneVerticalSpeed), num);
		modelLocalPosition = Config.modelRoot.localPosition;
		modelLocalRotation = Config.modelRoot.localRotation;
		previousShownYaw = base.owner.transform.eulerAngles.y;
		renderers = Config.modelRoot.GetComponentsInChildren<Renderer>(includeInactive: true);
		hullExtent = Config.GetCollisionRadius();
		Collider[] componentsInChildren = obj.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			collider.enabled = IsFlying && collider == Hull;
		}
		if (IsFlying)
		{
			ApplyTransform(state.position, state.yaw);
			Config.rotorVisual?.SetSpeedMultiplier(1f);
			PlayFlightAudio(playLaunchSound: false);
		}
	}

	internal void BeginFlight(ulong pilotUID, DroneFlightNet flight, bool playLaunchSound = true)
	{
		state = flight;
		poses.Clear();
		lastPoseAt = 0.0;
		poseSettleAt = 0.0;
		lastSentPosition = flight.position;
		lastSentYaw = flight.yaw;
		poseSequence = (receivedPoseSequence = 0u);
		lastPoseTick = -1L;
		movement = Vector3.zero;
		latestPoseVelocity = Vector3.zero;
		latestPoseYawSpeed = 0f;
		physics.ResetMotion();
		PilotUID = pilotUID;
		Phase = DronePhase.Flying;
		floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		heading = flight.yaw;
		Vector3 vector5 = (DisplayPosition = flight.position);
		lastStepStart = (previousShown = vector5);
		ApplyTransform(flight.position, flight.yaw);
		previousShownYaw = flight.yaw;
		Hull.enabled = true;
		Config.rotorVisual?.SetSpeedMultiplier(1f);
		PlayFlightAudio(playLaunchSound);
	}

	private void PlayFlightAudio(bool playLaunchSound)
	{
		if (flightSound.HasValue || base.owner.model == null)
		{
			return;
		}
		if (playLaunchSound)
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_DroneStart_sfx, base.owner.Position);
		}
		PlaySoundRequest request = new PlaySoundRequest
		{
			UserUID = base.owner.UID
		};
		flightSoundSpeed = 0.488f;
		flightSound = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_DroneFlyLoop_sfx, base.owner.model.gameObject, request, isCache: true, (EventInstance sound) =>
		{
			if (sound.getDescription(out var description) == RESULT.OK && description.getParameterDescriptionByName("dronespeed", out var parameter) == RESULT.OK)
			{
				flightSpeedParameter = parameter.id;
				sound.setParameterByID(parameter.id, 0.488f, ignoreseekspeed: true);
			}
		});
	}

	private void UpdateFlightAudio(float previousVerticalFraction, float verticalFraction, float dt)
	{
		EventInstance? eventInstance = flightSound;
		if (!eventInstance.HasValue)
		{
			return;
		}
		EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
		PARAMETER_ID? pARAMETER_ID = flightSpeedParameter;
		if (!pARAMETER_ID.HasValue)
		{
			return;
		}
		PARAMETER_ID valueOrDefault2 = pARAMETER_ID.GetValueOrDefault();
		if (valueOrDefault.isValid())
		{
			if (verticalFraction < 0.04f)
			{
				climbBoostRemaining = 0f;
			}
			else if (previousVerticalFraction < 0.04f)
			{
				climbBoostRemaining = 0.24f;
			}
			float num = 0.488f + Mathf.Clamp01(verticalFraction) * 0.37f - Mathf.Clamp01(0f - verticalFraction) * 0.34f;
			if (climbBoostRemaining > 0f)
			{
				num = 0.976f;
			}
			else if (previousVerticalFraction < -0.04f)
			{
				float t = Mathf.Clamp01((verticalFraction - previousVerticalFraction) / (2f * dt));
				num = Mathf.Lerp(num, 0.588f, t);
			}
			climbBoostRemaining = Mathf.Max(0f, climbBoostRemaining - dt);
			float num2 = ((num == 0.488f || (num - 0.488f) * (flightSoundSpeed - num) > 0f) ? 0.22f : 0.08f);
			float num3 = Mathf.Lerp(flightSoundSpeed, num, 1f - Mathf.Exp((0f - dt) / num2));
			if (Mathf.Abs(num3 - num) < 0.001f)
			{
				num3 = num;
			}
			if (num3 != flightSoundSpeed)
			{
				flightSoundSpeed = num3;
				valueOrDefault.setParameterByID(valueOrDefault2, flightSoundSpeed);
			}
		}
	}

	private void StopFlightAudio()
	{
		if (flightSound.HasValue && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudio(AudioEvents.sfx_DroneFlyLoop_sfx, base.owner.UID);
		}
		flightSound = null;
		flightSpeedParameter = null;
		flightSoundSpeed = 0.488f;
		climbBoostRemaining = 0f;
	}

	internal void SetLocalFlightInput(Vector3 input, float yaw)
	{
		if (IsFlying && IsLocalPilot)
		{
			movement = Vector3.ClampMagnitude(input, 1f);
			heading = yaw;
		}
	}

	public override void OnUpdate(float dt)
	{
		if (Phase == DronePhase.Inactive)
		{
			return;
		}
		if (!NetRuntime.HasSession || floor != MonoSingletonT<ClassroomManager>.Instance.currentFloor)
		{
			base.owner.Back();
		}
		else if (IsFlying && NetRuntime.IsServer && NetRuntime.SessionTime >= state.endsAt)
		{
			EndRequested?.Invoke(this, arg2: false);
		}
		else
		{
			if (Config == null)
			{
				return;
			}
			if (Phase == DronePhase.Landed)
			{
				landedAge += dt;
				if (landedAge >= Mathf.Max(0f, Config.settings.wreckLifetime))
				{
					base.owner.Back();
				}
			}
			else if (IsFlying)
			{
				Vector3 position = Interpolate(out var yaw);
				Present(position, yaw, dt);
			}
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (Config == null)
		{
			return;
		}
		if (Phase == DronePhase.Falling)
		{
			Fall(dt);
			return;
		}
		if (!IsFlying || !IsLocalPilot || NetRuntime.SessionTime >= state.endsAt)
		{
			return;
		}
		Vector3 position = state.position;
		float yaw = state.yaw;
		bool flag = physics.Step(this, ref state, movement, heading, Config.settings, dt);
		lastStepStart = (flag ? position : state.position);
		if (!position.Equals(state.position) || yaw != state.yaw)
		{
			ApplyTransform(state.position, state.yaw);
			FlightChanged?.Invoke(this);
		}
		double fixedUnscaledTimeAsDouble = Time.fixedUnscaledTimeAsDouble;
		long num = (long)(fixedUnscaledTimeAsDouble * 30.0);
		if (num <= lastPoseTick)
		{
			return;
		}
		lastPoseTick = num;
		int num2;
		int num3;
		if (!((state.position - lastSentPosition).sqrMagnitude > 0.0001f))
		{
			num2 = ((Mathf.Abs(Mathf.DeltaAngle(lastSentYaw, state.yaw)) > 0.15f) ? 1 : 0);
			if (num2 == 0 && poseSettleAt > 0.0)
			{
				num3 = ((fixedUnscaledTimeAsDouble >= poseSettleAt) ? 1 : 0);
				goto IL_0182;
			}
		}
		else
		{
			num2 = 1;
		}
		num3 = 0;
		goto IL_0182;
		IL_0182:
		bool flag2 = (byte)num3 != 0;
		if (num2 != 0 || flag2)
		{
			DronePose_C2S dronePose_C2S = new DronePose_C2S
			{
				airframeUID = state.airframeUID,
				sequence = ++poseSequence,
				position = state.position,
				yaw = state.yaw
			};
			int channelId = ((!flag2) ? 1 : 0);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreatePoseSnapshot(dronePose_C2S), channelId);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(dronePose_C2S, channelId);
			}
			lastSentPosition = dronePose_C2S.position;
			lastSentYaw = dronePose_C2S.yaw;
			poseSettleAt = (flag2 ? 0.0 : (fixedUnscaledTimeAsDouble + 0.2));
		}
	}

	private DronePose_S2C CreatePoseSnapshot(DronePose_C2S pose)
	{
		return new DronePose_S2C
		{
			pilot = PilotUID,
			airframeUID = pose.airframeUID,
			sequence = pose.sequence,
			serverTime = NetRuntime.SessionTime,
			position = pose.position,
			yaw = pose.yaw
		};
	}

	internal void ReceivePilotPose(NetworkConnectionToClient connection, DronePose_C2S pose, int channel)
	{
		if (NetRuntime.IsServer && !IsLocalPilot)
		{
			DronePose_S2C dronePose_S2C = CreatePoseSnapshot(pose);
			if (TryStorePose(dronePose_S2C, channel == 0))
			{
				ApplyTransform(dronePose_S2C.position, dronePose_S2C.yaw);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(dronePose_S2C, connection, includeHost: false, channel);
			}
		}
	}

	internal void ApplyPose(DronePose_S2C pose, int channel)
	{
		if (!NetRuntime.IsServer && !IsLocalPilot)
		{
			TryStorePose(pose, channel == 0);
		}
	}

	private bool TryStorePose(DronePose_S2C pose, bool settled)
	{
		if (!IsFlying || Config == null || base.owner.transform == null || pose.airframeUID != state.airframeUID || !SphereSweep.IsFinite(pose.position) || !(pose.yaw >= 0f) || !(pose.yaw <= 360f) || !(pose.serverTime > 0.0) || double.IsInfinity(pose.serverTime) || (lastPoseAt > 0.0 && ((int)(pose.sequence - receivedPoseSequence) <= 0 || pose.serverTime < lastPoseAt)))
		{
			return false;
		}
		if (settled)
		{
			latestPoseVelocity = Vector3.zero;
			latestPoseYawSpeed = 0f;
		}
		else if (lastPoseAt > 0.0 && pose.serverTime > lastPoseAt)
		{
			float num = Mathf.Max(0.0001f, (float)(pose.serverTime - lastPoseAt));
			latestPoseVelocity = DroneFlight.ClampVelocity((pose.position - state.position) / num, SpeedLimits);
			latestPoseYawSpeed = Mathf.Clamp(Mathf.DeltaAngle(state.yaw, pose.yaw) / num, -360f, 360f);
		}
		lastPoseAt = pose.serverTime;
		receivedPoseSequence = pose.sequence;
		double num2 = pose.serverTime + 1.0 / 30.0;
		if (poses.Count == 0)
		{
			poses.Add(num2 - 1.0 / 30.0, new TransformSnapshot(num2 - 1.0 / 30.0, NetworkTime.localTime, base.owner.Position, base.owner.transform.rotation, Vector3.one));
		}
		poses[num2] = new TransformSnapshot(num2, NetworkTime.localTime, pose.position, Quaternion.Euler(0f, pose.yaw, 0f), Vector3.one);
		while (poses.Count > 16)
		{
			poses.RemoveAt(0);
		}
		state.position = pose.position;
		state.yaw = pose.yaw;
		FlightChanged?.Invoke(this);
		return true;
	}

	private Vector3 Interpolate(out float yaw)
	{
		yaw = state.yaw;
		if (IsLocalPilot)
		{
			float t = (Time.time - Time.fixedTime) / Mathf.Max(0.0001f, Time.fixedDeltaTime);
			return Vector3.Lerp(lastStepStart, state.position, t);
		}
		if (poses.Count == 0)
		{
			return base.owner.transform.position;
		}
		SnapshotInterpolation.StepInterpolation(poses, NetRuntime.SessionTime, out var fromSnapshot, out var toSnapshot, out var t2);
		TransformSnapshot transformSnapshot = TransformSnapshot.Interpolate(fromSnapshot, toSnapshot, t2);
		float num = Mathf.Clamp((float)(NetRuntime.SessionTime - toSnapshot.remoteTime), 0f, 0.1f);
		if (num > 0f)
		{
			transformSnapshot.position += latestPoseVelocity * num;
			transformSnapshot.rotation *= Quaternion.Euler(0f, latestPoseYawSpeed * num, 0f);
		}
		yaw = transformSnapshot.rotation.eulerAngles.y;
		if (NetRuntime.IsServer)
		{
			return transformSnapshot.position;
		}
		DroneFlightNet flight = state;
		flight.position = base.owner.transform.position;
		Vector3 vector5 = transformSnapshot.position - flight.position;
		Vector3 vector6 = flight.position;
		if (vector5.sqrMagnitude > 1E-12f)
		{
			Vector3 vector7 = physics.Move(this, flight, vector5);
			vector6 = ((num <= 0f && (vector7 - flight.position - vector5).sqrMagnitude > 4E-06f) ? toSnapshot.position : vector7);
		}
		ApplyTransform(vector6, yaw);
		return vector6;
	}

	private void ApplyTransform(Vector3 position, float yaw)
	{
		base.owner.SetPosition(position);
		base.owner.SetRotation(new Vector3(0f, yaw, 0f));
	}

	private void Present(Vector3 position, float yaw, float dt)
	{
		DisplayPosition = position;
		if (!(dt <= 0f))
		{
			DroneSettings settings = Config.settings;
			Vector3 b = DroneFlight.ClampVelocity((position - previousShown) / dt, SpeedLimits);
			previousShown = position;
			Vector3 vector5 = shownVelocity;
			float t = 1f - Mathf.Exp((0f - dt) / 0.1f);
			shownVelocity = Vector3.Lerp(shownVelocity, b, t);
			Vector3 vector6 = DroneFlight.NormalizeVelocity(shownVelocity, SpeedLimits);
			Vector3 vector7 = DroneFlight.NormalizeVelocity(shownVelocity - vector5, SpeedLimits) / dt;
			float num = Mathf.DeltaAngle(previousShownYaw, yaw) / dt;
			previousShownYaw = yaw;
			float thrust = vector7.magnitude * Mathf.Max(0.02f, settings.accelerationTime) + Mathf.Max(0f, vector6.y) * 0.4f;
			Config.rotorVisual?.SetFlightLoad(thrust, num / 180f);
			if (IsLocalPilot)
			{
				UpdateFlightAudio(vector5.y / SpeedLimits.y, vector6.y, dt);
			}
			Quaternion quaternion = Quaternion.Euler(0f, Mathf.DeltaAngle(base.owner.transform.eulerAngles.y, yaw), 0f);
			Vector3 vector8 = Quaternion.Inverse(quaternion) * base.owner.transform.InverseTransformDirection(0.4f * vector6 + 0.65f * Mathf.Max(0.02f, settings.accelerationTime) * vector7);
			Vector2 vector9 = Vector2.ClampMagnitude(new Vector2(vector8.z, 0f - vector8.x), 1f);
			Tilt = Vector2.Lerp(Tilt, vector9 * Mathf.Clamp(settings.maxTilt, 0f, 30f), t);
			Config.modelRoot.position = position + base.owner.transform.TransformVector(quaternion * modelLocalPosition);
			Config.modelRoot.localRotation = quaternion * Quaternion.Euler(Tilt.x, 0f, Tilt.y) * modelLocalRotation;
		}
	}

	internal void Hit(ulong attacker)
	{
		if (IsFlying && NetRuntime.IsServer && PilotUID != attacker)
		{
			EndRequested?.Invoke(this, arg2: true);
		}
	}

	internal void EndFlight(bool destroyed, Vector3 position, float yaw)
	{
		if (IsFlying)
		{
			StopFlightAudio();
			if (destroyed)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_DroneDestroy_sfx, position);
			}
			Config?.rotorVisual?.SetSpeedMultiplier(0f);
			if (!destroyed || Config == null)
			{
				base.owner.Back();
				return;
			}
			Phase = DronePhase.Falling;
			PilotUID = 0uL;
			Hull.enabled = false;
			ApplyTransform(position, yaw);
			Config.modelRoot.localPosition = modelLocalPosition;
			fallVelocity = shownVelocity;
		}
	}

	private void Fall(float dt)
	{
		fallAge += dt;
		if (fallAge >= 4f)
		{
			base.owner.Back();
			return;
		}
		fallVelocity += Physics.gravity * dt;
		Vector3 vector5 = fallVelocity * dt;
		float magnitude = vector5.magnitude;
		if (magnitude > 0f && Physics.SphereCast(base.owner.Position, CollisionRadius, vector5 / magnitude, out var hitInfo, magnitude, -5, QueryTriggerInteraction.Ignore))
		{
			base.owner.SetPosition(base.owner.Position + vector5.normalized * hitInfo.distance);
			if (hitInfo.normal.y < 0.5f)
			{
				base.owner.SetPosition(base.owner.Position + hitInfo.normal * 0.002f);
				fallVelocity = Vector3.ProjectOnPlane(fallVelocity, hitInfo.normal) * 0.7f;
				return;
			}
			float num = float.PositiveInfinity;
			Vector3 normal = hitInfo.normal;
			Vector3 rhs = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
			Renderer[] array = renderers;
			foreach (Renderer renderer in array)
			{
				if (!(renderer == null))
				{
					Bounds bounds = renderer.bounds;
					num = Mathf.Min(num, Vector3.Dot(bounds.center - hitInfo.point, normal) - Vector3.Dot(bounds.extents, rhs));
				}
			}
			if (!float.IsInfinity(num))
			{
				base.owner.SetPosition(base.owner.Position - normal * num);
			}
			if (Config.landingEffectID > 0)
			{
				SingletonT<FxManager>.Instance.SpawnFx(Config.landingEffectID, hitInfo.point, 0uL);
			}
			Phase = DronePhase.Landed;
		}
		else
		{
			base.owner.SetPosition(base.owner.Position + vector5);
			base.owner.transform.Rotate(100f * dt, 0f, 70f * dt, Space.Self);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ReleaseModel();
	}

	private void ReleaseModel()
	{
		StopFlightAudio();
		if (Config != null)
		{
			Config.rotorVisual?.SetSpeedMultiplier(0f);
			if (Config.modelRoot != null)
			{
				Config.modelRoot.localPosition = modelLocalPosition;
				Config.modelRoot.localRotation = modelLocalRotation;
			}
		}
		Config = null;
		ItemConfig = null;
		renderers = null;
	}

	public override void OnPassive()
	{
		StopFlightAudio();
		Phase = DronePhase.Inactive;
		Removed?.Invoke(this);
		base.owner.ignoreJoinRoomInit = false;
		ObjectModel model = base.owner.model;
		if (model != null)
		{
			bool num = string.IsNullOrEmpty(model.path);
			base.owner.DisBindObject(model);
			if (num)
			{
				UnityEngine.Object.Destroy(model.gameObject);
			}
		}
	}

	public override void OnRecycle()
	{
		ReleaseModel();
		FlightChanged = null;
		EndRequested = null;
		Removed = null;
		state = default;
		PilotUID = 0uL;
		Phase = DronePhase.Inactive;
		Vector3 vector5 = (DisplayPosition = default);
		movement = (lastStepStart = (previousShown = (shownVelocity = (fallVelocity = vector5))));
		Tilt = default;
		previousShownYaw = 0f;
		latestPoseVelocity = Vector3.zero;
		latestPoseYawSpeed = 0f;
		heading = (hullExtent = (fallAge = (landedAge = 0f)));
		lastPoseAt = 0.0;
		lastPoseTick = -1L;
		poseSequence = (receivedPoseSequence = 0u);
		poses.Clear();
		physics.ResetMotion();
		base.owner = null;
	}
}
