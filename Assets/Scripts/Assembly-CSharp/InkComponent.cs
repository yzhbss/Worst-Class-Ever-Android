using System;
using UnityEngine;
using cfg;

public class InkComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private const float EmptyAimDistance = 30f;

	private const float MaxArcHeight = 1.2f;

	internal const float AimRadiusInScreenHeights = 0.2f;

	private static readonly Vector3 PreviewLaunchOffset = new Vector3(-0.23f, -0.1f, -0.06f);

	private static readonly int CharacterHitBoxMask = LayerMask.GetMask("HitBox", "HitBox_Self");

	private static readonly int AimBlockerMask = LayerMask.GetMask("Wall", "Door");

	private static RaycastHit[] aimHits = new RaycastHit[32];

	private bool flying;

	private bool simulating;

	private ulong targetUID;

	private Vector3 launchPosition;

	private Vector3 curveOrigin;

	private double startedAt;

	private float duration;

	private long lastPoseTick = -1L;

	private uint poseSequence;

	private Vector3 remotePosition;

	private Vector3 remoteVelocity;

	private float remotePoseTime;

	private Vector3 remoteCorrection;

	private ulong throwerUID;

	private ulong throwerSteamID;

	private Vector3 destination;

	private Rigidbody body;

	private bool originalDetectCollisions;

	private float MaxFlightDuration => Mathf.Max(0.2f, Tables.TbItem.Get(base.owner.ID).InkMaxFlightDuration);

	public override void OnBindObj(ObjectModel obj)
	{
		body = obj.GetComponent<Rigidbody>();
		if (!(body == null))
		{
			originalDetectCollisions = body.detectCollisions;
			if (flying)
			{
				body.detectCollisions = false;
			}
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreCollisions();
		body = null;
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		StudentItemUseComponent studentItemUseComponent = user?.GetComponent<StudentItemUseComponent>();
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (flying || mainCamera == null || base.owner.transform == null || studentItemUseComponent == null || studentItemUseComponent.currentHoldUnit != base.owner)
		{
			return;
		}
		Ray aimRay = GetAimRay(mainCamera);
		Vector3 b = ResolveAim(base.owner, user, mainCamera, aimRay, out var target);
		InkThrow_C2S inkThrow_C2S = new InkThrow_C2S
		{
			itemUID = base.owner.UID,
			userUID = user.UID,
			targetUID = (target?.UID ?? 0),
			start = GetLaunchPosition(mainCamera, user, base.owner)
		};
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnInkThrow(null, inkThrow_C2S);
			if (!flying)
			{
				return;
			}
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(inkThrow_C2S);
			BeginFlight(user.UID, inkThrow_C2S.start);
		}
		targetUID = inkThrow_C2S.targetUID;
		curveOrigin = aimRay.origin;
		destination = b;
		duration = Mathf.Clamp(Vector3.Distance(curveOrigin, b) / Mathf.Max(1f, ConfigManager.GameSetting.ThrowMaxSpeed), 0.2f, MaxFlightDuration);
		simulating = true;
		studentItemUseComponent.FinishItemThrow(base.owner);
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("Throw");
	}

	internal static Ray GetAimRay(Camera camera)
	{
		return camera.ViewportPointToRay(new Vector3(0.5f, 0.5f));
	}

	internal static Vector3 GetLaunchPosition(Camera camera, Unit thrower, Unit held)
	{
		if (ThrowTrajectorySettings.TryGetHandLaunchPosition(thrower, held, out var position))
		{
			return position;
		}
		Transform transform = camera.transform;
		return transform.position + transform.rotation * PreviewLaunchOffset;
	}

	private static bool IsValidTarget(Unit unit)
	{
		if (unit != null && unit.isActived && !unit.IsDead && unit.transform != null)
		{
			if (!unit.IsTeacher && !unit.isPlayer)
			{
				return unit.UnitSubType == EUnitSubType.Student_NPC;
			}
			return true;
		}
		return false;
	}

	private static Vector3 GetTargetPoint(Unit unit)
	{
		Transform partRoot = unit.GetPartRoot(EUnitPartType.HeadEffect);
		if (!(partRoot != null))
		{
			return unit.transform.position;
		}
		return partRoot.position;
	}

	internal static float GetAimError(Camera camera, Vector3 point)
	{
		Vector3 vector5 = camera.WorldToViewportPoint(point);
		if (vector5.z <= camera.nearClipPlane)
		{
			return float.PositiveInfinity;
		}
		float num = (vector5.x - 0.5f) * camera.aspect;
		float num2 = vector5.y - 0.5f;
		return num * num + num2 * num2;
	}

	private static float GetVisibleAimError(Camera camera, Vector3 origin, Vector3 point, float maxError)
	{
		float aimError = GetAimError(camera, point);
		if (aimError > maxError || Physics.Linecast(origin, point, AimBlockerMask, QueryTriggerInteraction.Collide))
		{
			return float.PositiveInfinity;
		}
		return aimError;
	}

	internal static Vector3 ResolveAim(Unit item, Unit thrower, Camera camera, Ray aim, out Unit target)
	{
		Vector3 result = ResolveRayHit(item, thrower, aim, out target);
		if (target != null)
		{
			return GetTargetPoint(target);
		}
		float bestError = float.PositiveInfinity;
		Unit bestTarget = null;
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		foreach (Unit npcCharacter in instance.NpcCharacters)
		{
			Consider(npcCharacter);
		}
		foreach (Unit player in instance.playerList)
		{
			if (!player.IsStudent && !player.IsTeacher)
			{
				Consider(player);
			}
		}
		target = bestTarget;
		if (target == null)
		{
			return result;
		}
		return GetTargetPoint(target);
		void Consider(Unit candidate)
		{
			if (candidate != thrower && IsValidTarget(candidate))
			{
				Transform partRoot = candidate.GetPartRoot(EUnitPartType.HitBox_Head);
				Transform partRoot2 = candidate.GetPartRoot(EUnitPartType.HitBox_Body);
				float num = Mathf.Min(0.040000003f, bestError);
				float num2 = GetVisibleAimError(camera, aim.origin, (partRoot != null) ? partRoot.position : GetTargetPoint(candidate), num);
				if (partRoot2 != null)
				{
					num2 = Mathf.Min(num2, GetVisibleAimError(camera, aim.origin, partRoot2.position, Mathf.Min(num, num2)));
				}
				if (!(num2 > 0.040000003f) && (num2 < bestError || (bestTarget != null && num2 == bestError && candidate.UID < bestTarget.UID)))
				{
					bestTarget = candidate;
					bestError = num2;
				}
			}
		}
	}

	private static Vector3 ResolveRayHit(Unit item, Unit thrower, Ray aim, out Unit target)
	{
		target = null;
		Vector3 point = aim.GetPoint(30f);
		float num = float.PositiveInfinity;
		float num2 = float.PositiveInfinity;
		float num3 = float.PositiveInfinity;
		int num4;
		while ((num4 = Physics.RaycastNonAlloc(aim, aimHits, float.PositiveInfinity, -5, QueryTriggerInteraction.Collide)) == aimHits.Length)
		{
			Array.Resize(ref aimHits, aimHits.Length * 2);
		}
		for (int i = 0; i < num4; i++)
		{
			RaycastHit raycastHit = aimHits[i];
			Collider collider = raycastHit.collider;
			if (collider == null || collider.transform.IsChildOf(thrower.transform) || collider.transform.IsChildOf(item.transform))
			{
				continue;
			}
			if (!collider.isTrigger && raycastHit.distance < num)
			{
				num = raycastHit.distance;
				point = raycastHit.point;
			}
			if ((AimBlockerMask & (1 << collider.gameObject.layer)) != 0)
			{
				num3 = Mathf.Min(num3, raycastHit.distance);
			}
			else if (!(raycastHit.distance >= num2) && (!collider.isTrigger || (CharacterHitBoxMask & (1 << collider.gameObject.layer)) != 0))
			{
				ObjectModel componentInParent = collider.GetComponentInParent<ObjectModel>();
				Unit unit = ((componentInParent != null) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID) : null);
				if (unit != thrower && IsValidTarget(unit))
				{
					target = unit;
					num2 = raycastHit.distance;
				}
			}
		}
		if (num3 <= num2)
		{
			target = null;
		}
		return point;
	}

	internal static Vector3 SampleCurve(Vector3 start, Vector3 end, float progress)
	{
		Vector3 planeNormal = end - start;
		Vector3 vector5 = Vector3.ProjectOnPlane(Vector3.up, planeNormal).normalized;
		if (vector5 == Vector3.zero)
		{
			vector5 = Vector3.right;
		}
		Vector3 vector6 = (start + end) * 0.5f + vector5 * Mathf.Min(1.2f, planeNormal.magnitude * 0.2f);
		return Vector3.Lerp(Vector3.Lerp(start, vector6, progress), Vector3.Lerp(vector6, end, progress), progress);
	}

	private Vector3 SampleFlight(float progress)
	{
		return SampleCurve(curveOrigin, destination, progress) + (launchPosition - curveOrigin) * (1f - progress);
	}

	internal void StartServerFlight(Unit user, InkThrow_C2S request)
	{
		if (!flying)
		{
			BeginFlight(user.UID, request.start);
			targetUID = ((request.targetUID == user.UID) ? 0 : request.targetUID);
			throwerSteamID = user.GetData<RoleData>().NetData.SteamID;
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new InkFlight_S2C
			{
				itemUID = base.owner.UID,
				throwerUID = user.UID,
				start = request.start
			});
		}
	}

	internal static void ApplyFlight(InkFlight_S2C message)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.itemUID);
		if (unitByUID != null && unitByUID.isActived)
		{
			unitByUID.GetComponent<InkComponent>()?.BeginFlight(message.throwerUID, message.start);
		}
	}

	private void BeginFlight(ulong thrower, Vector3 start)
	{
		if (!flying)
		{
			flying = true;
			throwerUID = thrower;
			startedAt = Time.unscaledTimeAsDouble;
			launchPosition = (remotePosition = start);
			base.owner.GetComponent<StudentItemComponent>()?.ApplyThrown();
			base.owner.SetMountingPoint(new MountingPointDataNet
			{
				HaveValue = true,
				IsKinematic = true,
				IsInteraction = false,
				isSync = false,
				LayerName = "Interaction",
				resetLocalScale = true
			}, sendMsg: false);
			if (body != null)
			{
				body.detectCollisions = false;
			}
			base.owner.SetPosition(start);
		}
	}

	public override void OnUpdate(float dt)
	{
		if (flying)
		{
			double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
			if (MonoSingletonT<NetManager>.Instance.IsHost() && unscaledTimeAsDouble - startedAt > (double)(MaxFlightDuration + 3f))
			{
				flying = (simulating = false);
				base.owner.SyncBack();
			}
			else if (simulating)
			{
				UpdateLocalFlight(unscaledTimeAsDouble);
			}
			else if (throwerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID && poseSequence != 0)
			{
				remoteCorrection *= Mathf.Exp((0f - Time.unscaledDeltaTime) / 0.12f);
				base.owner.SetPosition(GetRemotePosition() + remoteCorrection);
			}
		}
	}

	private void UpdateLocalFlight(double now)
	{
		Unit unit = ((targetUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(targetUID) : null);
		bool flag = IsValidTarget(unit);
		if (flag)
		{
			destination = GetTargetPoint(unit);
		}
		float num = Mathf.Clamp01((float)(now - startedAt) / duration);
		Vector3 vector5 = SampleFlight(num);
		base.owner.SetPosition(vector5);
		bool flag2 = MonoSingletonT<NetManager>.Instance.IsHost();
		if (num >= 1f)
		{
			simulating = false;
			InkHitMessage inkHitMessage = new InkHitMessage
			{
				itemUID = base.owner.UID,
				point = destination
			};
			if (flag)
			{
				inkHitMessage.targetUID = unit.UID;
				inkHitMessage.point = unit.transform.InverseTransformPoint(destination);
				Item orDefault = Tables.TbItem.GetOrDefault(base.owner.ID);
				inkHitMessage.duration = ((orDefault != null && orDefault.Effect.Count > 0) ? orDefault.Effect[0] : 0f);
			}
			if (flag2)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnInkHit(null, inkHitMessage);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(inkHitMessage);
			ApplyHit(inkHitMessage);
			return;
		}
		long num2 = (long)(now * 30.0);
		if (num2 != lastPoseTick)
		{
			lastPoseTick = num2;
			float progress = Mathf.Min(1f, num + 0.01f / duration);
			InkPoseMessage message = new InkPoseMessage
			{
				itemUID = base.owner.UID,
				sequence = ++poseSequence,
				position = vector5,
				velocity = (SampleFlight(progress) - vector5) / 0.01f
			};
			if (flag2)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message, 1);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(message, 1);
			}
		}
	}

	private Vector3 GetRemotePosition()
	{
		return remotePosition + remoteVelocity * Mathf.Clamp(Time.unscaledTime - remotePoseTime, 0f, 0.1f);
	}

	internal bool AcceptServerPose(ulong sender, InkPoseMessage pose)
	{
		if (sender != 0L && sender == throwerUID)
		{
			return ApplyRemotePose(pose);
		}
		return false;
	}

	internal static void ApplyPose(InkPoseMessage message)
	{
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.itemUID)?.GetComponent<InkComponent>()?.ApplyRemotePose(message);
	}

	private bool ApplyRemotePose(InkPoseMessage pose)
	{
		if (!flying || throwerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID || pose.sequence <= poseSequence || !IsFinite(pose.position) || !IsFinite(pose.velocity))
		{
			return false;
		}
		Vector3 vector5 = ((poseSequence == 0) ? base.owner.Position : (GetRemotePosition() + remoteCorrection));
		poseSequence = pose.sequence;
		remotePosition = pose.position;
		remoteVelocity = pose.velocity;
		remotePoseTime = Time.unscaledTime;
		remoteCorrection = vector5 - remotePosition;
		return true;
	}

	private static bool IsFinite(Vector3 point)
	{
		return point.sqrMagnitude < float.PositiveInfinity;
	}

	internal bool TryRelayHit(ulong sender, InkHitMessage hit)
	{
		if (!flying || sender == 0L || sender != throwerUID || !IsFinite(hit.point) || (hit.targetUID != 0L && hit.targetUID != targetUID) || !(hit.duration >= 0f) || !(hit.duration < float.PositiveInfinity))
		{
			return false;
		}
		flying = false;
		if (hit.targetUID != 0L)
		{
			MonoSingletonT<SteamAchievementManager>.Instance.RecordServerInkHit(throwerUID, hit.targetUID, throwerSteamID);
		}
		return true;
	}

	public static void ApplyHit(InkHitMessage message)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.itemUID);
		Unit unit = ((message.targetUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.targetUID) : null);
		if (unitByUID != null && unitByUID.isActived)
		{
			Vector3 position = ((message.targetUID == 0L) ? message.point : unitByUID.Position);
			if (unit?.transform != null)
			{
				position = unit.transform.TransformPoint(message.point);
			}
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_InkBottleHit_sfx, position);
			unitByUID.Back();
		}
		if (unit != null && unit.transform != null)
		{
			Transform partRoot = unit.GetPartRoot(EUnitPartType.HeadEffect);
			if (partRoot != null)
			{
				unit.GetComponent<EffectComponent>()?.AddEffect(100006, 1f, Vector3.zero, partRoot);
			}
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (message.targetUID != 0L && localPlayer != null && localPlayer.UID == message.targetUID)
		{
			localPlayer.GetComponent<InkScreenComponent>()?.ApplyInk(message.duration);
		}
	}

	public override void OnPassive()
	{
		flying = false;
		simulating = false;
		targetUID = 0uL;
		poseSequence = 0u;
		lastPoseTick = -1L;
		remoteCorrection = Vector3.zero;
		throwerUID = 0uL;
		throwerSteamID = 0uL;
		RestoreCollisions();
	}

	private void RestoreCollisions()
	{
		if (body != null)
		{
			body.detectCollisions = originalDetectCollisions;
		}
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}
}
