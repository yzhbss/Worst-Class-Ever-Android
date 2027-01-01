using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public sealed class BalloonComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IMouthItemUseSettings
{
	private struct ColliderState
	{
		public Collider collider;

		public bool enabled;

		public bool isTrigger;
	}

	private struct LayerState
	{
		public GameObject gameObject;

		public int layer;
	}

	private const int HitEffectId = 100008;

	private static int hitEffectGeneration;

	private Transform bubbleTrans;

	private float currentScale;

	private float targetScale;

	private float flightRemaining;

	private float flightDuration;

	private float flightStartScale;

	private Vector3 initialDirection;

	private Vector3 direction;

	private const float PathStep = 0.02f;

	private readonly List<Vector3> pathPositions = new List<Vector3>();

	private readonly List<Vector3> pathDirections = new List<Vector3>();

	private float flightElapsed;

	private float remoteTargetElapsed;

	private bool flying;

	private bool burst;

	private bool mouthMounted;

	private bool hasLaunch;

	private bool hasFlightState;

	private BalloonLaunch_S2C launch;

	private BalloonFlightState_S2C latestFlightState;

	private uint flightSequence;

	private const double FlightSyncInterval = 0.2;

	private double flightSyncRemaining;

	private Animator flightAnimator;

	private bool flightAnimatorEnabled;

	private readonly List<ColliderState> colliderStates = new List<ColliderState>();

	private readonly List<LayerState> layerStates = new List<LayerState>();

	private Rigidbody body;

	private bool bodyGravity;

	private bool bodyKinematic;

	private ProjectileFlightQuery flightQuery;

	public static bool CanShowHitEffects
	{
		get
		{
			if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.ClassFinish;
			}
			return true;
		}
	}

	private float CollisionRadius => ConfigManager.PlayerEffectSetting.balloonCollisionRadius * currentScale;

	private BalloonSettings Settings => ConfigManager.PlayerSetting.balloon;

	private UnitDataNet Data => base.owner.GetData<RoleData>().NetData;

	private double NetworkNow
	{
		get
		{
			if (!NetRuntime.HasSession)
			{
				return Time.unscaledTime;
			}
			return NetRuntime.SessionTime;
		}
	}

	private bool IsLocalOperator
	{
		get
		{
			if (Data.CreaterUID != 0L)
			{
				return Data.CreaterUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;
			}
			return false;
		}
	}

	public int CompletedRounds => Data.BalloonRounds;

	public bool KeepProgressOnStop => true;

	public float GetUseDuration(EStudentItemUseType useType)
	{
		return BubbleGumComponent.GetBlowDuration(useType);
	}

	public override void OnActive()
	{
		bubbleTrans = null;
		colliderStates.Clear();
		layerStates.Clear();
		body = null;
		currentScale = (targetScale = 1f);
		flightStartScale = 1f;
		pathPositions.Clear();
		pathDirections.Clear();
		flightElapsed = (remoteTargetElapsed = 0f);
		burst = (flying = false);
		mouthMounted = false;
		hasLaunch = (hasFlightState = false);
		launch = default;
		latestFlightState = default;
		flightSequence = 0u;
		flightSyncRemaining = 0.0;
		flightAnimator = null;
		flightAnimatorEnabled = false;
		flightRemaining = (flightDuration = 0f);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		obj.GetPart(EUnitPartType.Part1).SafeSetActive(active: false);
		bubbleTrans = obj.GetPart(EUnitPartType.Part2);
		bubbleTrans.SafeSetActive(!burst);
		Transform[] componentsInChildren = obj.GetComponentsInChildren<Transform>(includeInactive: true);
		foreach (Transform transform in componentsInChildren)
		{
			layerStates.Add(new LayerState
			{
				gameObject = transform.gameObject,
				layer = transform.gameObject.layer
			});
		}
		Collider[] componentsInChildren2 = obj.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren2)
		{
			colliderStates.Add(new ColliderState
			{
				collider = collider,
				enabled = collider.enabled,
				isTrigger = collider.isTrigger
			});
			collider.enabled = false;
		}
		body = obj.GetComponent<Rigidbody>();
		if (body != null)
		{
			bodyGravity = body.useGravity;
			bodyKinematic = body.isKinematic;
			body.useGravity = false;
			body.isKinematic = true;
		}
		if (!burst)
		{
			targetScale = BubbleGumComponent.GetBlowScale(Data.BalloonRounds + 1);
			currentScale = targetScale;
			flying = hasLaunch;
			if (flying)
			{
				InitializeFlight();
			}
			else
			{
				currentScale = ConfigManager.PlayerEffectSetting.bubbleBaseScale;
				mouthMounted = false;
				ApplyRounds(Data.BalloonRounds);
			}
			UpdateScale();
		}
	}

	public void ApplyRounds(int completedRounds)
	{
		RoleData data = base.owner.GetData<RoleData>();
		int num = Mathf.Clamp(completedRounds, 0, ConfigManager.PlayerEffectSetting.bubbleMaxBlowCount - 1);
		data.NetData.BalloonRounds = num;
		targetScale = BubbleGumComponent.GetBlowScale(num + 1);
		if (!flying && bubbleTrans != null)
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Eating", ESyncAnimType.Bool, (num > 0) ? "true" : "false");
		}
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (user.isLocalPlayer)
		{
			int completedRounds = CompletedRounds;
			ApplyRounds(CompletedRounds + 1);
			if (CompletedRounds > completedRounds && user.isLocalPlayer)
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_balloonBlow_sfx);
			}
			if (CompletedRounds >= ConfigManager.PlayerEffectSetting.bubbleMaxBlowCount - 1)
			{
				user.GetComponent<MouthItemUseComponent>()?.FinishBlowing();
			}
		}
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		if (!user.isLocalPlayer || base.owner.transform == null)
		{
			return;
		}
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
		if (user.IsStun || CompletedRounds <= 0)
		{
			return;
		}
		MouthItemUseComponent component = user.GetComponent<MouthItemUseComponent>();
		Transform partRoot = user.GetPartRoot(EUnitPartType.Mouth);
		if (component == null || partRoot == null)
		{
			return;
		}
		Vector3 balloonReleaseDirection = component.BalloonReleaseDirection;
		if (TrickVoiceSenseComponent.IsFinite(balloonReleaseDirection) && !(balloonReleaseDirection.sqrMagnitude <= 0.01f))
		{
			balloonReleaseDirection.Normalize();
			float releaseScale = ((bubbleTrans != null) ? bubbleTrans.localScale.x : currentScale);
			Animator animator = base.owner.GetComponent<AnimationComponent>()?.animator;
			AnimatorStateInfo animatorStateInfo = ((animator != null && animator.isInitialized) ? animator.GetCurrentAnimatorStateInfo(0) : default(AnimatorStateInfo));
			BalloonLaunch_S2C message = new BalloonLaunch_S2C
			{
				balloonUID = base.owner.UID,
				position = partRoot.position,
				direction = balloonReleaseDirection,
				rootScale = base.owner.transform.lossyScale,
				speed = ConfigManager.PlayerEffectSetting.balloonFlightSpeed,
				duration = Mathf.Max(0.01f, Settings.GetFlightDuration(CompletedRounds)),
				releaseScale = releaseScale,
				animationState = animatorStateInfo.fullPathHash,
				animationTime = animatorStateInfo.normalizedTime,
				sentAt = NetworkNow,
				turnSpeed = Mathf.Max(1f, ConfigManager.PlayerEffectSetting.balloonTurnSpeed),
				deflateSpeed = Mathf.Max(0.01f, ConfigManager.PlayerEffectSetting.balloonDeflateSpeed)
			};
			BuildFlightPlan(ref message);
			BeginFlight(message);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(new BalloonLaunch_C2S
				{
					launch = message,
					chargeStage = CompletedRounds
				});
			}
			flightSyncRemaining = 0.2;
			component.OnBalloonReleased();
		}
	}

	internal bool AcceptLaunch(ulong operatorUID, BalloonLaunch_C2S result)
	{
		if (operatorUID == 0L || Data.CreaterUID != operatorUID || burst || hasLaunch || result.chargeStage <= 0 || !IsValidLaunch(result.launch))
		{
			return false;
		}
		ApplyRounds(result.chargeStage);
		BeginFlight(result.launch);
		return true;
	}

	private static bool IsValidLaunch(BalloonLaunch_S2C message)
	{
		if (message.turnDirections != null && message.turnIntervals != null && message.turnDirections.Length != 0 && message.turnDirections.Length == message.turnIntervals.Length && message.duration > 0f && !float.IsInfinity(message.duration) && SphereSweep.IsFinite(message.position) && SphereSweep.IsFinite(message.direction))
		{
			return message.direction.sqrMagnitude > 0.01f;
		}
		return false;
	}

	public void BeginFlight(BalloonLaunch_S2C message)
	{
		if (!burst && !hasLaunch && IsValidLaunch(message))
		{
			launch = message;
			hasLaunch = true;
			flying = true;
			RoleData data = base.owner.GetData<RoleData>();
			base.owner.SetMountData(data, default);
			data.NetData.IgnoreSync = true;
			data.NetData.IsInteraction = false;
			data.NetData.Position = message.position;
			data.NetData.Rotation = Quaternion.LookRotation(message.direction).eulerAngles;
			data.NetData.ShootForward = message.direction;
			data.NetData.ShootSpeed = message.speed;
			data.NetData.EffectDuration = message.duration;
			if (bubbleTrans != null)
			{
				InitializeFlight();
			}
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_balloonLeak_sfx, base.owner.gameObject);
		}
	}

	private void InitializeFlight()
	{
		if (!hasLaunch)
		{
			return;
		}
		base.owner.Parent = null;
		base.owner.transform.SetParent(null, worldPositionStays: true);
		base.owner.transform.localScale = launch.rootScale;
		base.owner.GetComponent<SyncTransformComponet>()?.SetStopSyncState(isStop: true);
		flightStartScale = ((launch.releaseScale > 0f) ? launch.releaseScale : currentScale);
		initialDirection = (direction = launch.direction.normalized);
		flightDuration = launch.duration;
		BuildPath();
		FreezeReleaseAnimation();
		if (!IsLocalOperator)
		{
			if (hasFlightState)
			{
				flightElapsed = latestFlightState.elapsed + GetMessageAge(latestFlightState.GetSentAt(launch.sentAt));
			}
			else if (flightElapsed <= 0f)
			{
				flightElapsed = GetMessageAge(launch.sentAt);
			}
		}
		remoteTargetElapsed = flightElapsed;
		SetFlightPose(flightElapsed);
		if (IsLocalOperator && flightQuery == null)
		{
			flightQuery = new ProjectileFlightQuery(Settings.collisionLayers, TryGetTarget);
			if (flightElapsed == 0f)
			{
				flightQuery.Begin(base.owner.Position, CollisionRadius, initialDirection);
			}
		}
	}

	private float GetMessageAge(double sentAt)
	{
		if (!NetRuntime.HasSession)
		{
			return 0f;
		}
		return Mathf.Clamp((float)((double)NetRuntime.GetServerTick() * (double)NetRuntime.TickDelta + NetRuntime.Rtt * 0.5 - sentAt), 0f, 0.2f);
	}

	public void ApplyFlightState(BalloonFlightState_S2C message)
	{
		if (!burst && (!hasFlightState || (int)(message.sequence - latestFlightState.sequence) > 0))
		{
			latestFlightState = message;
			hasFlightState = true;
			if (hasLaunch && flying && bubbleTrans != null)
			{
				remoteTargetElapsed = Mathf.Clamp(message.elapsed + GetMessageAge(message.GetSentAt(launch.sentAt)), 0f, flightDuration);
			}
		}
	}

	internal bool AcceptFlightState(ulong operatorUID, BalloonFlightState_S2C message)
	{
		if (operatorUID == 0L || Data.CreaterUID != operatorUID || !hasLaunch || burst || !(message.elapsed >= 0f) || !(message.elapsed <= launch.duration) || float.IsNaN(message.sentOffset) || float.IsInfinity(message.sentOffset) || (hasFlightState && (int)(message.sequence - latestFlightState.sequence) <= 0))
		{
			return false;
		}
		ApplyFlightState(message);
		return true;
	}

	private void BuildFlightPlan(ref BalloonLaunch_S2C message)
	{
		initialDirection = (direction = message.direction.normalized);
		List<Vector3> list = new List<Vector3>();
		List<float> list2 = new List<float>();
		float num = Mathf.Max(0.05f, ConfigManager.PlayerEffectSetting.balloonTurnInterval.x);
		float maxInclusive = Mathf.Max(num, ConfigManager.PlayerEffectSetting.balloonTurnInterval.y);
		float num2 = 0f;
		int num3 = 0;
		while (num2 < message.duration)
		{
			Vector3 vector = ((num3 % 3 == 0) ? initialDirection : GetRandomDirection());
			float b = Vector3.Angle(direction, vector) / message.turnSpeed;
			float num4 = Mathf.Max(UnityEngine.Random.Range(num, maxInclusive), b);
			list.Add(vector);
			list2.Add(num4);
			num2 += num4;
			direction = vector;
			num3++;
		}
		message.turnDirections = list.ToArray();
		message.turnIntervals = list2.ToArray();
	}

	private void BuildPath()
	{
		pathPositions.Clear();
		pathDirections.Clear();
		Vector3 position = launch.position;
		Vector3 vector = launch.direction.normalized;
		pathPositions.Add(position);
		pathDirections.Add(vector);
		int i = 0;
		float num = 0f;
		float num2 = 0f;
		int num3 = Mathf.CeilToInt(flightDuration / 0.02f);
		for (int j = 1; j <= num3; j++)
		{
			float num4;
			for (num4 = Mathf.Min((float)j * 0.02f, flightDuration); i + 1 < launch.turnDirections.Length && num4 > num + launch.turnIntervals[i]; i++)
			{
				num += launch.turnIntervals[i];
				vector = launch.turnDirections[i];
			}
			Vector3 vector2 = launch.turnDirections[i];
			float b = Vector3.Angle(vector, vector2) / launch.turnSpeed;
			float t = Mathf.Clamp01((num4 - num) / Mathf.Max(0.01f, b));
			Vector3 normalized = Vector3.Slerp(vector, vector2, Mathf.SmoothStep(0f, 1f, t)).normalized;
			position += normalized * Mathf.Max(0.1f, launch.speed) * (num4 - num2);
			pathPositions.Add(position);
			pathDirections.Add(normalized);
			num2 = num4;
		}
	}

	private Vector3 GetPathPosition(float elapsed, out Vector3 facing)
	{
		float num = Mathf.Clamp(elapsed, 0f, flightDuration);
		int num2 = Mathf.Min(Mathf.FloorToInt(num / 0.02f), pathPositions.Count - 1);
		int index = Mathf.Min(num2 + 1, pathPositions.Count - 1);
		float num3 = Mathf.Min(0.02f, flightDuration - (float)num2 * 0.02f);
		float t = ((num3 > 0f) ? Mathf.Clamp01((num - (float)num2 * 0.02f) / num3) : 0f);
		facing = Vector3.Slerp(pathDirections[num2], pathDirections[index], t).normalized;
		return Vector3.Lerp(pathPositions[num2], pathPositions[index], t);
	}

	private void SetFlightPose(float elapsed)
	{
		flightElapsed = Mathf.Clamp(elapsed, 0f, flightDuration);
		flightRemaining = flightDuration - flightElapsed;
		base.owner.GetData<RoleData>().NetData.EffectDuration = flightRemaining;
		base.owner.SetPosition(GetPathPosition(flightElapsed, out direction));
		base.owner.SetRotation(Quaternion.LookRotation(direction).eulerAngles);
		UpdateScale();
	}

	private void PublishFlightState()
	{
		BalloonFlightState_S2C balloonFlightState_S2C = new BalloonFlightState_S2C
		{
			balloonUID = base.owner.UID,
			sequence = ++flightSequence,
			elapsed = flightElapsed,
			sentOffset = (float)(NetworkNow - launch.sentAt)
		};
		if (NetRuntime.IsServer)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(balloonFlightState_S2C, 1);
			return;
		}
		MonoSingletonT<RoomManager>.Instance.SendToServer(new BalloonFlight_C2S
		{
			state = balloonFlightState_S2C
		}, 1);
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
	}

	public void OnStopHeld(Unit user)
	{
	}

	private void FreezeReleaseAnimation()
	{
		flightAnimator = base.owner.GetComponent<AnimationComponent>()?.animator;
		if (!(flightAnimator == null))
		{
			flightAnimatorEnabled = flightAnimator.enabled;
			if (launch.animationState != 0)
			{
				flightAnimator.enabled = true;
				flightAnimator.SetBool("Eating", value: true);
				flightAnimator.Play(launch.animationState, 0, launch.animationTime);
				flightAnimator.Update(0f);
			}
			flightAnimator.enabled = false;
		}
	}

	public override void OnUpdate(float dt)
	{
		if (burst)
		{
			return;
		}
		if (hasLaunch && !IsLocalOperator && NetRuntime.IsServer && ((!Settings.testAllowFreeUse && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing) || NetworkNow > launch.sentAt + (double)launch.duration + 3.0))
		{
			burst = true;
			base.owner.SyncBack();
		}
		else
		{
			if (bubbleTrans == null)
			{
				return;
			}
			if (!flying)
			{
				if (!mouthMounted || base.owner.Parent == null)
				{
					Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(Data.CreaterUID);
					mouthMounted = unitByUID != null && unitByUID.GetComponent<MouthItemUseComponent>()?.TryMountItemInMouth(base.owner) == true;
				}
				currentScale = BubbleGumComponent.UpdateBlowScale(currentScale, targetScale, dt);
			}
			else if (!IsLocalOperator)
			{
				if (pathPositions.Count == 0)
				{
					return;
				}
				remoteTargetElapsed = Mathf.Min(flightDuration, remoteTargetElapsed + dt);
				float b = Mathf.MoveTowards(flightElapsed + dt, remoteTargetElapsed, dt * 0.5f);
				SetFlightPose(Mathf.Max(flightElapsed, b));
			}
			UpdateScale();
		}
	}

	private void UpdateScale()
	{
		if (!(bubbleTrans == null))
		{
			if (flying)
			{
				float num = Mathf.Max(0f, flightDuration - flightRemaining);
				float target = Mathf.Min(0.1f, flightStartScale);
				currentScale = Mathf.MoveTowards(flightStartScale, target, num * (hasLaunch ? launch.deflateSpeed : Mathf.Max(0.01f, ConfigManager.PlayerEffectSetting.balloonDeflateSpeed)));
			}
			bubbleTrans.localScale = Vector3.one * currentScale;
		}
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!flying || burst || base.owner.transform == null || pathPositions.Count == 0 || flightQuery == null || !IsLocalOperator)
		{
			return;
		}
		if (!Settings.testAllowFreeUse && MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			burst = true;
			if (NetRuntime.IsServer)
			{
				base.owner.SyncBack();
			}
			return;
		}
		float num = Mathf.Min(flightElapsed + dt, flightDuration);
		while (flightElapsed < num)
		{
			int num2 = Mathf.FloorToInt(flightElapsed / 0.02f) + 1;
			float num3 = Mathf.Min(num, (float)num2 * 0.02f);
			if (num3 <= flightElapsed)
			{
				num3 = Mathf.Min(num, flightElapsed + 0.02f);
			}
			Vector3 pathPosition = GetPathPosition(num3, out var _);
			if (flightQuery.TryHit(base.owner.Position, CollisionRadius, pathPosition - base.owner.Position, out var targetUID, out var _, out var hitPoint))
			{
				Burst(targetUID, hitPoint);
				return;
			}
			SetFlightPose(num3);
		}
		if (flightElapsed >= flightDuration)
		{
			Burst(0uL, base.owner.Position);
			return;
		}
		flightSyncRemaining -= dt;
		if (flightSyncRemaining <= 1E-06)
		{
			flightSyncRemaining += 0.2;
			if (flightSyncRemaining <= 0.0)
			{
				flightSyncRemaining = 0.2;
			}
			PublishFlightState();
		}
	}

	private bool TryGetTarget(Collider collider, out Unit target)
	{
		target = null;
		if (collider == null)
		{
			return false;
		}
		ObjectModel componentInParent = collider.GetComponentInParent<ObjectModel>();
		Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
		if (unit != null && (unit.UID == base.owner.UID || unit.UID == Data.CreaterUID))
		{
			return false;
		}
		if (unit != null && unit.isActived && !unit.IsDead && (unit.IsStudent || unit.IsTeacher))
		{
			target = unit;
			return true;
		}
		return true;
	}

	private Vector3 GetRandomDirection()
	{
		float num = Mathf.Clamp(ConfigManager.PlayerEffectSetting.balloonMaxTurnAngle, 0f, 80f);
		float num2 = Mathf.Clamp(ConfigManager.PlayerEffectSetting.balloonMinTurnAngle, 0f, num);
		Quaternion quaternion = Quaternion.FromToRotation(Vector3.forward, initialDirection);
		Vector3 result = initialDirection;
		float num3 = -1f;
		for (int i = 0; i < 12; i++)
		{
			float f = UnityEngine.Random.Range(num2, num) * (MathF.PI / 180f);
			float f2 = UnityEngine.Random.Range(0f, MathF.PI * 2f);
			Vector3 vector = new Vector3(Mathf.Cos(f2) * Mathf.Sin(f), Mathf.Sin(f2) * Mathf.Sin(f), Mathf.Cos(f));
			Vector3 vector2 = quaternion * vector;
			float num4 = Vector3.Angle(direction, vector2);
			if (num4 > num3)
			{
				result = vector2;
				num3 = num4;
			}
			if (num4 >= num2)
			{
				return vector2;
			}
		}
		if (num3 >= num2)
		{
			return result;
		}
		Vector3 vector3 = Quaternion.Inverse(quaternion) * direction;
		Vector3 vector4 = new Vector3(0f - vector3.x, 0f - vector3.y, 0f).normalized;
		if (vector4.sqrMagnitude < 0.01f)
		{
			vector4 = Vector3.right;
		}
		float f3 = num * (MathF.PI / 180f);
		return quaternion * (vector4 * Mathf.Sin(f3) + Vector3.forward * Mathf.Cos(f3));
	}

	private void Burst(ulong targetUID, Vector3 position)
	{
		if (!burst && IsLocalOperator)
		{
			BalloonBurst_S2C message = new BalloonBurst_S2C
			{
				balloonUID = base.owner.UID,
				hitUnitUID = targetUID,
				position = position,
				chargeStage = CompletedRounds
			};
			if (NetRuntime.IsServer)
			{
				CommitBurst(message, null);
				return;
			}
			ApplyBurst(message);
			MonoSingletonT<RoomManager>.Instance.SendToServer(new BalloonBurst_C2S
			{
				burst = message
			});
		}
	}

	internal void AcceptBurst(ulong operatorUID, BalloonBurst_S2C message, NetworkConnectionToClient source)
	{
		if (operatorUID != 0L && Data.CreaterUID == operatorUID && hasLaunch && !burst && (Settings.testAllowFreeUse || MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing) && SphereSweep.IsFinite(message.position))
		{
			message.chargeStage = CompletedRounds;
			CommitBurst(message, source);
		}
	}

	private void CommitBurst(BalloonBurst_S2C message, NetworkConnectionToClient source)
	{
		ulong createrUID = Data.CreaterUID;
		bool num = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.hitUnitUID)?.IsTeacher ?? false;
		ApplyBurst(message);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, source, includeHost: false);
		base.owner.SyncBack();
		if (num && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(createrUID);
			float num2 = Mathf.Max(0f, ConfigManager.PlayerEffectSetting.balloonHitTeacherTrickCount);
			if (unitByUID != null && unitByUID.isActived && unitByUID.isPlayer && unitByUID.IsStudent && num2 > 0f)
			{
				MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(createrUID, num2);
			}
		}
	}

	public static void ApplyBurst(BalloonBurst_S2C message)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.hitUnitUID);
		bool num = unitByUID != null && (unitByUID.IsStudent || unitByUID.IsTeacher);
		BalloonSettings balloon = ConfigManager.PlayerSetting.balloon;
		float num2 = ((num && CanShowHitEffects) ? balloon.GetHitEffectDuration(message.chargeStage) : 0f);
		if (num2 > 0f)
		{
			if (unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<InkScreenComponent>()?.ApplyBalloonHit(num2);
			}
			else
			{
				float lifetimeEndTime = Time.time + num2;
				Transform partRoot = unitByUID.GetPartRoot(EUnitPartType.HeadEffect);
				if (partRoot != null)
				{
					unitByUID.GetComponent<EffectComponent>()?.AddEffect(100008, 1f, Vector3.zero, partRoot, 0f, loopStart: false, null, lifetimeEndTime);
				}
				else
				{
					int generation = hitEffectGeneration;
					SingletonT<FxManager>.Instance.SpawnFx(100008, message.position, Vector3.zero, message.balloonUID, null, (FxInstance fx) =>
					{
						if (generation == hitEffectGeneration)
						{
							fx.ExtendLifetimeUntil(lifetimeEndTime);
						}
						else
						{
							fx.Back();
						}
					});
				}
			}
		}
		if (!num)
		{
			SingletonT<FxManager>.Instance.SpawnFx(balloon.burstEffectID, message.position, Vector3.zero, message.balloonUID);
		}
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_bubbleExplode_sfx, message.position);
		BalloonComponent balloonComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.balloonUID)?.GetComponent<BalloonComponent>();
		if (balloonComponent != null)
		{
			balloonComponent.burst = true;
			balloonComponent.bubbleTrans.SafeSetActive(active: false);
		}
	}

	public static void ClearHitEffects()
	{
		hitEffectGeneration++;
		if (MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			UnitManager instance = MonoSingletonT<UnitManager>.Instance;
			instance.localPlayer?.GetComponent<InkScreenComponent>()?.ClearBalloonHit();
			foreach (Unit value in instance.unitsDict.Values)
			{
				if (value != null && (value.IsStudent || value.IsTeacher))
				{
					value.GetComponent<EffectComponent>()?.RemoveEffect(100008);
				}
			}
		}
		SingletonT<FxManager>.Instance.RecycleAll(100008);
	}

	public override void OnPassive()
	{
		RestoreModel();
		burst = true;
		flying = false;
		bubbleTrans = null;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreModel();
	}

	private void RestoreModel()
	{
		flightQuery?.Dispose();
		flightQuery = null;
		if (flightAnimator != null)
		{
			flightAnimator.enabled = true;
			flightAnimator.Rebind();
			flightAnimator.Update(0f);
			flightAnimator.enabled = flightAnimatorEnabled;
		}
		flightAnimator = null;
		foreach (ColliderState colliderState in colliderStates)
		{
			if (!(colliderState.collider == null))
			{
				colliderState.collider.enabled = colliderState.enabled;
				colliderState.collider.isTrigger = colliderState.isTrigger;
			}
		}
		colliderStates.Clear();
		foreach (LayerState layerState in layerStates)
		{
			if (layerState.gameObject != null)
			{
				layerState.gameObject.layer = layerState.layer;
			}
		}
		layerStates.Clear();
		if (body != null)
		{
			body.useGravity = bodyGravity;
			body.isKinematic = bodyKinematic;
			body = null;
		}
	}
}
