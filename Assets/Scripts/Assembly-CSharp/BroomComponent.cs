using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using UnityEngine;
using cfg;

public class BroomComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private struct DropBox
	{
		public Vector3 center;

		public Quaternion rotation;

		public Vector3 halfSize;

		public Vector3 supportOffset;

		public float bottom;
	}

	private const int SweepItemPoolID = 120005;

	private static readonly int FloorMask = LayerMask.GetMask("Ground", "Default", "Obstacle", "BlackGround");

	private static readonly int PlayerBodyMask = LayerMask.GetMask("Player", "PlayerSelf");

	private static readonly int SweepState = Animator.StringToHash("ToiletActionLayer.BroomSweep");

	private static readonly int TakeBroomHash = Animator.StringToHash("TakeBroom");

	private static readonly int BroomActHash = Animator.StringToHash("BroomAct");

	private static readonly float[] DropAngles = new float[8] { 0f, 45f, -45f, 180f, 135f, -135f, -90f, 90f };

	private const float DropClearance = 0.015f;

	private DropBox[] dropBoxes;

	private Bounds uprightBounds;

	private readonly List<AnimatorClipInfo> sweepClips = new List<AnimatorClipInfo>(1);

	private EventInstance sweepSound;

	private int lastStroke = -1;

	private float soundSeconds;

	private float strokeSeconds;

	private float clearanceCheckDelay;

	private ulong activeUserUID;

	private RoleData roleData;

	private ClassroomConfig indexedLayout;

	private ClassroomItem indexedRoom;

	private Vector3 indexedPosition;

	private readonly List<Unit> nearbyLeftovers = new List<Unit>();

	internal override bool ShouldRunLateUpdate => activeUserUID != 0;

	public override void Init(Unit unit)
	{
		base.Init(unit);
		roleData = unit.GetData<RoleData>();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		CacheDropBoxes(obj);
		RefreshTargetFloor(obj.transform.position);
	}

	public override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		MountingPointDataNet mountingPointNet = roleData.NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == 0L && mountingPointNet.MountingPoint == EUnitPartType.None && mountingPointNet.UseLocalPose && mountingPointNet.IsKinematic && !mountingPointNet.isSync && mountingPointNet.IsInteraction && !mountingPointNet.IsTrigger)
		{
			ResumeGravityWhenClear(mountingPointNet, dt);
		}
		Vector3 position = roleData.NetData.Position;
		if ((!position.Equals(indexedPosition) || (object)indexedLayout != ClassroomConfig.Active) && base.owner.model != null)
		{
			RefreshTargetFloor(position);
		}
	}

	private void RefreshTargetFloor(Vector3 position)
	{
		indexedPosition = position;
		ClassroomConfig active = ClassroomConfig.Active;
		if ((object)indexedLayout != active || !(indexedRoom != null) || !indexedRoom.Contains(position))
		{
			indexedLayout = active;
			indexedRoom = active?.FindInterior(position);
			MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, indexedRoom?.floorIndex ?? 0);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		MonoSingletonT<UnitManager>.Instance.SetCleaningTargetFloor(base.owner, 0);
		dropBoxes = null;
		indexedLayout = null;
		indexedRoom = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		clearanceCheckDelay = 0f;
		roleData = null;
		dropBoxes = null;
		uprightBounds = default;
		indexedLayout = null;
		indexedRoom = null;
		indexedPosition = default;
		base.OnRecycle();
	}

	internal static Unit FindStoredBroom(ulong storageUID)
	{
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(storageUID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit = mountedUnits[i];
			if (unit.UnitSubType == EUnitSubType.Broom)
			{
				MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
				if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == storageUID && mountingPointNet.MountingPoint == EUnitPartType.Part1)
				{
					return unit;
				}
			}
		}
		return null;
	}

	internal static bool IsBlockedDuringBreak(Unit user)
	{
		if (user != null && user.isPlayer && user.IsStudent && MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass;
		}
		return false;
	}

	internal static bool IsAnimationBlockedDuringBreak(Unit user, int paramHash, ESyncAnimType type, bool value)
	{
		if (((type == ESyncAnimType.Bool) & value) && (paramHash == TakeBroomHash || paramHash == BroomActHash))
		{
			return IsBlockedDuringBreak(user);
		}
		return false;
	}

	internal static bool CanSweep(Unit user, Unit broom)
	{
		if (user != null && user.isActived && user.IsStudent && !IsBlockedDuringBreak(user) && !user.IsDead && !user.IsStun && !user.BodyActionsBlocked && !user.IsSitting && !user.IsOnBed && !(user.transform == null))
		{
			StudentCrawlComponent component = user.GetComponent<StudentCrawlComponent>();
			if ((component == null || !component.IsCrawling) && broom != null && broom.isActived && !(broom.transform == null))
			{
				MountingPointDataNet mountingPointNet = broom.GetData<RoleData>().NetData.MountingPointNet;
				if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
				{
					return mountingPointNet.MountingPoint == EUnitPartType.StudentSnake;
				}
				return false;
			}
		}
		return false;
	}

	public void OnItemBeHeld(Unit user)
	{
		if (!IsBlockedDuringBreak(user))
		{
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBroom", ESyncAnimType.Bool, "true");
		}
	}

	public void OnStopHeld(Unit user)
	{
		OnItemStopUse(user, EStudentItemUseType.Type1);
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBroom", ESyncAnimType.Bool, "false");
	}

	internal bool TryGetDropMount(Unit user, out MountingPointDataNet dropMount)
	{
		dropMount = default;
		if (user?.transform == null || base.owner.transform == null || !TryGetDropPose(user.transform, user.IsSitting || user.IsHalfLying, ConfigManager.LevelInteractionSetting.broomDropDistance, out var position, out var rotation))
		{
			return false;
		}
		dropMount = CreateDropMount(position, rotation, fixedInPlace: false);
		return true;
	}

	private static MountingPointDataNet CreateDropMount(Vector3 position, Vector3 rotation, bool fixedInPlace)
	{
		return new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = true,
			IsKinematic = fixedInPlace,
			LayerName = "Interaction",
			MountingPoint = EUnitPartType.None,
			isSync = !fixedInPlace,
			UseLocalPose = true,
			LocalPosition = position,
			LocalRotation = rotation,
			LocalScale = Vector3.one
		};
	}

	private void CacheDropBoxes(ObjectModel obj)
	{
		BoxCollider[] componentsInChildren = obj.GetComponentsInChildren<BoxCollider>();
		dropBoxes = new DropBox[componentsInChildren.Length];
		uprightBounds = default;
		Quaternion quaternion = Quaternion.Euler(-90f, 0f, 0f);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			BoxCollider boxCollider = componentsInChildren[i];
			Matrix4x4 matrix4x = Matrix4x4.identity;
			Transform transform = boxCollider.transform;
			while (transform != obj.transform)
			{
				matrix4x = Matrix4x4.TRS(transform.localPosition, transform.localRotation, transform.localScale) * matrix4x;
				transform = transform.parent;
			}
			Vector3 lossyScale = matrix4x.lossyScale;
			Vector3 halfSize = Vector3.Scale(boxCollider.size, new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z))) * 0.5f;
			Quaternion rotation = matrix4x.rotation;
			Vector3 center = matrix4x.MultiplyPoint3x4(boxCollider.center);
			Vector3 vector5 = rotation * Vector3.right * halfSize.x;
			Vector3 vector6 = rotation * Vector3.up * halfSize.y;
			Vector3 vector7 = rotation * Vector3.forward * halfSize.z;
			Vector3 vector8 = new Vector3(Mathf.Abs(vector5.x) + Mathf.Abs(vector6.x) + Mathf.Abs(vector7.x), Mathf.Abs(vector5.y) + Mathf.Abs(vector6.y) + Mathf.Abs(vector7.y), Mathf.Abs(vector5.z) + Mathf.Abs(vector6.z) + Mathf.Abs(vector7.z));
			Bounds bounds = new Bounds(center, vector8 * 2f);
			if (i == 0)
			{
				uprightBounds = bounds;
			}
			else
			{
				uprightBounds.Encapsulate(bounds);
			}
			vector5 = quaternion * vector5;
			vector6 = quaternion * vector6;
			vector7 = quaternion * vector7;
			vector5.y = (vector6.y = (vector7.y = 0f));
			Vector3 supportOffset = ((vector5.sqrMagnitude > vector6.sqrMagnitude) ? vector5 : vector6);
			if (vector7.sqrMagnitude > supportOffset.sqrMagnitude)
			{
				supportOffset = vector7;
			}
			dropBoxes[i] = new DropBox
			{
				center = center,
				rotation = rotation,
				halfSize = halfSize,
				supportOffset = supportOffset,
				bottom = bounds.min.z
			};
		}
	}

	private bool TryGetDropPose(Transform user, bool seated, float distance, out Vector3 position, out Vector3 rotation)
	{
		position = default;
		rotation = default;
		if (dropBoxes == null || dropBoxes.Length == 0)
		{
			return false;
		}
		Physics.SyncTransforms();
		CapsuleCollider component = user.GetComponent<CapsuleCollider>();
		float num = Mathf.Abs(user.lossyScale.y);
		if (num < 0.001f)
		{
			num = 1f;
		}
		Bounds bounds = ((component != null && component.enabled) ? component.bounds : new Bounds(user.position + Vector3.up * num * 0.5f, new Vector3(0.2f, 1f, 0.2f) * num));
		Vector3 center = bounds.center;
		float y = user.eulerAngles.y;
		float num2 = 0f;
		DropBox[] array = dropBoxes;
		for (int i = 0; i < array.Length; i++)
		{
			DropBox dropBox = array[i];
			float a = num2;
			Vector3 supportOffset = dropBox.supportOffset;
			num2 = Mathf.Max(a, supportOffset.magnitude);
		}
		for (int j = 0; j < 2; j++)
		{
			float num3 = Mathf.Max(0f, distance) + (float)j * num2;
			float[] dropAngles = DropAngles;
			foreach (float num4 in dropAngles)
			{
				float y2 = y + num4;
				Quaternion quaternion = Quaternion.Euler(0f, y2, 0f);
				Vector3 candidate = user.position + quaternion * Vector3.left * num3;
				if (TryCheckDropPose(user, seated, quaternion, center, ref candidate))
				{
					position = candidate;
					rotation = new Vector3(-90f, y2, 0f);
					return true;
				}
			}
		}
		float num5 = Mathf.Max(bounds.min.y + 0.015f, bounds.center.y - uprightBounds.extents.y);
		Vector3 vector5 = new Vector3(bounds.center.x, num5 - uprightBounds.min.y, bounds.center.z);
		float num6 = Mathf.Max(bounds.extents.x, bounds.extents.z) + uprightBounds.extents.z + 0.015f;
		Vector3 position2 = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
		bool flag = TryGetSweepFloor(position2, position2.y, out var hit);
		for (int k = 0; k < 2; k++)
		{
			float[] dropAngles = DropAngles;
			foreach (float num7 in dropAngles)
			{
				float y3 = y + num7;
				Quaternion quaternion2 = Quaternion.Euler(0f, y3, 0f);
				Vector3 vector6 = vector5 + quaternion2 * Vector3.forward * ((k == 0) ? num6 : 0f);
				Vector3 vector7 = vector6 - quaternion2 * new Vector3(uprightBounds.center.x, 0f, uprightBounds.center.z);
				if ((!((k == 0) & flag) || TryGetSweepFloor(new Vector3(vector6.x, position2.y, vector6.z), position2.y, out hit)) && IsDropPathClear(user, vector7, quaternion2, center, k != 0))
				{
					position = vector7;
					rotation = new Vector3(0f, y3, 0f);
					return true;
				}
			}
		}
		Transform transform = base.owner.transform;
		if (transform != user && transform.IsChildOf(user) && (transform.position - center).sqrMagnitude <= (bounds.extents + uprightBounds.extents).sqrMagnitude && IsDropPathClear(user, transform.position, transform.rotation, center, allowUserBody: true))
		{
			position = transform.position;
			rotation = transform.eulerAngles;
			return true;
		}
		return false;
	}

	private bool TryCheckDropPose(Transform user, bool seated, Quaternion facing, Vector3 reachFrom, ref Vector3 candidate)
	{
		Quaternion quaternion = facing * Quaternion.Euler(-90f, 0f, 0f);
		float num = float.NegativeInfinity;
		DropBox[] array = dropBoxes;
		for (int i = 0; i < array.Length; i++)
		{
			DropBox dropBox = array[i];
			Vector3 vector5 = candidate + quaternion * dropBox.center;
			Vector3 vector6 = facing * dropBox.supportOffset;
			for (int j = -1; j <= 1; j += 2)
			{
				Vector3 origin = vector5 + j * vector6;
				origin.y = user.position.y + 0.35f;
				float maxDistance = (seated ? 1.35f : 0.75f);
				if (!Physics.Raycast(origin, Vector3.down, out var hitInfo, maxDistance, FloorMask, QueryTriggerInteraction.Ignore) || hitInfo.normal.y < 0.5f)
				{
					return false;
				}
				num = Mathf.Max(num, hitInfo.point.y - dropBox.bottom);
			}
		}
		candidate.y = num + 0.015f;
		return IsDropPathClear(user, candidate, quaternion, reachFrom, allowUserBody: false);
	}

	private bool IsDropPathClear(Transform user, Vector3 candidate, Quaternion facing, Vector3 reachFrom, bool allowUserBody)
	{
		Transform transform = base.owner.transform;
		ObjectModel allowedPlayer = (allowUserBody ? user.GetComponent<ObjectModel>() : null);
		DropBox[] array = dropBoxes;
		for (int i = 0; i < array.Length; i++)
		{
			DropBox dropBox = array[i];
			Vector3 vector5 = candidate + facing * dropBox.center;
			Quaternion quaternion = facing * dropBox.rotation;
			if (!IsDropBoxClear(vector5, dropBox.halfSize, quaternion, -5, allowedPlayer))
			{
				return false;
			}
			Vector3 vector6 = reachFrom - vector5;
			if (vector6.sqrMagnitude < 1E-06f)
			{
				continue;
			}
			Collider[] array2 = null;
			RaycastHit[] array3 = Physics.BoxCastAll(vector5, dropBox.halfSize, vector6.normalized, quaternion, vector6.magnitude, -5, QueryTriggerInteraction.Ignore);
			for (int j = 0; j < array3.Length; j++)
			{
				RaycastHit raycastHit = array3[j];
				if (raycastHit.collider.transform.IsChildOf(user) || raycastHit.collider.transform.IsChildOf(transform))
				{
					continue;
				}
				bool flag = raycastHit.distance > 0f;
				if (flag)
				{
					Collider collider = raycastHit.collider;
					bool flag2 = ((collider is BoxCollider || collider is SphereCollider || collider is CapsuleCollider || collider is MeshCollider { convex: not false }) ? true : false);
					flag = flag2;
				}
				if (flag && Vector3.Dot(reachFrom - raycastHit.point, raycastHit.normal) > 0.001f)
				{
					if (array2 == null)
					{
						array2 = Physics.OverlapBox(reachFrom, dropBox.halfSize, quaternion, -5, QueryTriggerInteraction.Ignore);
					}
					if (Array.IndexOf(array2, raycastHit.collider) >= 0)
					{
						continue;
					}
				}
				return false;
			}
			array3 = Physics.BoxCastAll(reachFrom, dropBox.halfSize, -vector6.normalized, quaternion, vector6.magnitude, -5, QueryTriggerInteraction.Ignore);
			for (int j = 0; j < array3.Length; j++)
			{
				RaycastHit raycastHit2 = array3[j];
				if (raycastHit2.collider is MeshCollider { convex: false } && !raycastHit2.collider.transform.IsChildOf(user) && !raycastHit2.collider.transform.IsChildOf(transform))
				{
					return false;
				}
			}
		}
		return true;
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (useType == EStudentItemUseType.Type1 && CanSweep(user, base.owner))
		{
			activeUserUID = user.UID;
			user.GetComponent<InputComponent>()?.ForceStopMove();
			if (user.CurState() == 1)
			{
				user.ChangeState(EUnitFsmStateType.PlayerIdle);
			}
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("BroomAct", ESyncAnimType.Bool, "true");
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public override void OnLateUpdate(float dt)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null || localPlayer.UID != activeUserUID)
		{
			return;
		}
		Animator animator = localPlayer.GetComponent<AnimationComponent>()?.animator;
		if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized)
		{
			StopSweepSound();
			return;
		}
		int layerIndex = animator.GetLayerIndex("ToiletActionLayer");
		AnimatorStateInfo animatorStateInfo = ((layerIndex >= 0) ? animator.GetCurrentAnimatorStateInfo(layerIndex) : default(AnimatorStateInfo));
		if (animatorStateInfo.fullPathHash != SweepState)
		{
			StopSweepSound();
			return;
		}
		float num = animatorStateInfo.normalizedTime * 2f;
		int num2 = Mathf.FloorToInt(num);
		float num3 = animatorStateInfo.speed * animatorStateInfo.speedMultiplier * animator.speed * ((animator.updateMode == AnimatorUpdateMode.UnscaledTime) ? 1f : Time.timeScale);
		if (num3 <= 0f)
		{
			if (sweepSound.hasHandle())
			{
				sweepSound.setPaused(paused: true);
			}
		}
		else if (num2 != lastStroke)
		{
			StopSweepSound();
			lastStroke = num2;
			animator.GetCurrentAnimatorClipInfo(layerIndex, sweepClips);
			if (sweepClips.Count == 0 || sweepClips[0].clip == null)
			{
				return;
			}
			strokeSeconds = sweepClips[0].clip.length * 0.5f;
			if (!(strokeSeconds <= 0f) && MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(AudioEvents.sfx_sweep, out sweepSound))
			{
				if (sweepSound.getDescription(out var description) != RESULT.OK || description.getLength(out var length) != RESULT.OK || length <= 0)
				{
					StopSweepSound();
					return;
				}
				soundSeconds = (float)length * 0.001f;
				sweepSound.setPitch(soundSeconds * num3 / strokeSeconds);
				sweepSound.setTimelinePosition(Mathf.FloorToInt((num - (float)num2) * (float)length));
				sweepSound.start();
			}
		}
		else if (sweepSound.hasHandle())
		{
			sweepSound.setPitch(soundSeconds * num3 / strokeSeconds);
			sweepSound.setPaused(paused: false);
		}
	}

	private void StopSweepSound()
	{
		lastStroke = -1;
		if (sweepSound.hasHandle())
		{
			sweepSound.stop(STOP_MODE.IMMEDIATE);
			sweepSound.release();
			sweepSound.clearHandle();
		}
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (useType != EStudentItemUseType.Type1 || user == null || activeUserUID != user.UID)
		{
			return;
		}
		Vector3 position = base.owner.Position;
		position.y = user.Position.y;
		Unit unit = FindNearestLeftovers(position);
		if (unit != null)
		{
			BroomSweep_C2S broomSweep_C2S = new BroomSweep_C2S
			{
				userUID = user.UID,
				broomUID = base.owner.UID,
				leftoversUID = unit.UID
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBroomSweep(null, broomSweep_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(broomSweep_C2S);
			}
		}
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		if (user != null && activeUserUID == user.UID)
		{
			activeUserUID = 0uL;
			StopSweepSound();
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("BroomAct", ESyncAnimType.Bool, "false");
		}
	}

	internal static bool IsSweepableLeftovers(Unit item)
	{
		if (item != null && item.isActived && !item.IsDead && item.transform != null)
		{
			ToiletFoodComponent component = item.GetComponent<ToiletFoodComponent>();
			if (component != null && component.IsLeftovers)
			{
				return item.GetData<RoleData>().NetData.MountingPointNet.MountingUID == 0;
			}
		}
		return false;
	}

	internal static void SpawnSweepReward(Vector3 position, ulong playerUID)
	{
		List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(120005);
		if (randomWithCfg.IsNullOrEmpty() || randomWithCfg[0] == 0)
		{
			return;
		}
		int num = randomWithCfg[0];
		if (!StudentItemWeights.CanSpawnFoodRefillItem(playerUID, num))
		{
			IReadOnlyDictionary<int, float> foodRefillMultipliers = StudentItemWeights.GetFoodRefillMultipliers(Tables.TbRandomPool.Get(120005), playerUID);
			IReadOnlyDictionary<int, float> weightMultipliers = foodRefillMultipliers;
			randomWithCfg = RandomUtil.GetRandomWithCfg(120005, 1, null, null, 1f, weightMultipliers);
			if (randomWithCfg.IsNullOrEmpty())
			{
				return;
			}
			num = randomWithCfg[0];
		}
		if (string.IsNullOrEmpty(Tables.TbUnit.GetOrDefault(num)?.ModelPath))
		{
			return;
		}
		Unit unit = MonoSingletonT<UnitManager>.Instance.CreateLooseItem(num, position, Vector3.zero);
		if (unit == null)
		{
			return;
		}
		StudentItemWeights.OnRefillItemSpawned(playerUID, num);
		unit.WhenModelBound((Unit boundItem) =>
		{
			if (boundItem.GetData<RoleData>().NetData.MountingPointNet.MountingUID == 0L)
			{
				Vector3 force = Vector3.up * 2.5f;
				boundItem.GetComponent<ForceComponent>()?.AddForce(force, ForceMode.VelocityChange);
			}
			if (playerUID != 0L)
			{
				BroomSweepItemFound_S2C message = new BroomSweepItemFound_S2C
				{
					playerUID = playerUID
				};
				MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(playerUID)?.Send(message);
			}
		});
	}

	internal static void OnSweepItemFound(BroomSweepItemFound_S2C result)
	{
		if (MonoSingletonT<UnitManager>.Instance.localPlayer?.UID == result.playerUID)
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_findinTrash);
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_SweptTrashItemFound");
		}
	}

	private Unit FindNearestLeftovers(Vector3 sweepCenter)
	{
		float num = Tables.TbItem.GetOrDefault(base.owner.ID)?.BroomSweepRadius ?? 0f;
		if (num <= 0f || !SphereSweep.IsFinite(sweepCenter))
		{
			return null;
		}
		Unit unit = null;
		float num2 = num * num;
		ToiletFoodComponent.CollectNearbyLeftovers(sweepCenter, num, nearbyLeftovers);
		foreach (Unit nearbyLeftover in nearbyLeftovers)
		{
			Vector3 position = nearbyLeftover.Position;
			float num3 = position.x - sweepCenter.x;
			float num4 = position.z - sweepCenter.z;
			float num5 = num3 * num3 + num4 * num4;
			if (!(num5 > num2) && IsSweepableLeftovers(nearbyLeftover) && TryGetSweepFloor(position, sweepCenter.y, out var _) && (num5 != num2 || unit == null || !nearbyLeftover.GetComponent<ToiletFoodComponent>().PrecedesInFloorList(unit.GetComponent<ToiletFoodComponent>())))
			{
				unit = nearbyLeftover;
				num2 = num5;
			}
		}
		nearbyLeftovers.Clear();
		return unit;
	}

	internal static bool TryGetSweepFloor(Vector3 position, float feetY, out RaycastHit hit)
	{
		if (Physics.Raycast(position + Vector3.up * 0.08f, Vector3.down, out hit, 0.28f, FloorMask, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.5f)
		{
			return Mathf.Abs(hit.point.y - feetY) <= 0.2f;
		}
		return false;
	}

	private bool IsDropBoxClear(Vector3 center, Vector3 halfSize, Quaternion rotation, int mask, ObjectModel allowedPlayer = null)
	{
		Collider[] array = Physics.OverlapBox(center, halfSize, rotation, mask, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!collider.transform.IsChildOf(base.owner.transform) && (!(allowedPlayer != null) || (PlayerBodyMask & (1 << collider.gameObject.layer)) == 0 || !(collider.GetComponentInParent<ObjectModel>() == allowedPlayer)))
			{
				return false;
			}
		}
		return true;
	}

	internal MountingPointDataNet GetPlayerDropMount(Unit user)
	{
		if (TryGetDropMount(user, out var dropMount))
		{
			return dropMount;
		}
		UnitDataNet netData = user.GetData<RoleData>().NetData;
		Vector3 position = ((user.transform != null) ? user.Position : netData.Position);
		position.y += 0.015f - uprightBounds.min.y;
		float y = ((user.transform != null) ? user.Rotation.y : netData.Rotation.y);
		return CreateDropMount(position, new Vector3(0f, y, 0f), fixedInPlace: true);
	}

	private void ResumeGravityWhenClear(MountingPointDataNet mount, float dt)
	{
		if (dropBoxes == null || dropBoxes.Length == 0 || !NetRuntime.IsAuthority)
		{
			return;
		}
		clearanceCheckDelay -= dt;
		if (clearanceCheckDelay > 0f)
		{
			return;
		}
		clearanceCheckDelay = 0.25f;
		Physics.SyncTransforms();
		Quaternion quaternion = Quaternion.Euler(mount.LocalRotation);
		DropBox[] array = dropBoxes;
		for (int i = 0; i < array.Length; i++)
		{
			DropBox dropBox = array[i];
			if (!IsDropBoxClear(mount.LocalPosition + quaternion * dropBox.center, dropBox.halfSize, quaternion * dropBox.rotation, -5 & ~PlayerBodyMask))
			{
				return;
			}
		}
		clearanceCheckDelay = 0f;
		mount.IsKinematic = false;
		mount.isSync = true;
		base.owner.SetMountingPoint(mount, NetRuntime.IsServer);
	}

	public override void OnPassive()
	{
		StudentItemUseComponent studentItemUseComponent = (base.owner.GetComponent<StudentItemComponent>()?.holder)?.GetComponent<StudentItemUseComponent>();
		if (studentItemUseComponent?.currentHoldUnit == base.owner)
		{
			studentItemUseComponent.ClearHandItem(backItem: false);
		}
		activeUserUID = 0uL;
		StopSweepSound();
		base.OnPassive();
	}
}
