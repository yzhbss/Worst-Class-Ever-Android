using System;
using System.Collections.Generic;
using UnityEngine;

public class BeCatchedComponent : UnitComponent
{
	public Unit catcher;

	private const float ReleaseSkin = 0.03f;

	private static readonly float[] ReleaseDistances = new float[2] { 0.7f, 1.1f };

	private static readonly float[] OuterPillarReleaseDistances = new float[1] { 1.5f };

	private static readonly int CharacterMask = LayerMask.GetMask("Player", "PlayerSelf", "HitBox", "HitBox_Self");

	private static readonly int ReleaseEnvironmentMask = -5 & ~CharacterMask;

	internal const string PliersGrabTextKey = "Unit_Interact_PliersGrab";

	public bool DebugNpcShieldEnabled;

	private int shieldInputFrame = -1;

	private Transform npcShieldBodyCenter;

	private List<(SkinnedMeshRenderer renderer, Bounds bounds)> heldClothing;

	private List<(SkinnedMeshRenderer renderer, Bounds bounds, Mesh mesh, Transform[] bones)> campusSkins;

	private NpcShieldPoseSettings npcShieldPoseSettings;

	private Vector2 npcShieldViewFollow;

	private PliersComponent carryingPliers;

	private float npcShieldStunRemaining;

	private CapsuleCollider npcShieldBodyHitbox;

	private SphereCollider npcShieldHeadHitbox;

	private Transform npcShieldStarsAnchor;

	public ulong CapturingTeacherUID { get; private set; }

	public double RecentRescuePenaltyUntil { get; private set; }

	public Unit ShieldTarget { get; private set; }

	public bool IsNpcShield { get; private set; }

	public bool IsNpcShieldStunned
	{
		get
		{
			if (IsNpcShield)
			{
				return npcShieldStunRemaining > 0f;
			}
			return false;
		}
	}

	public Vector3 NpcShieldBodyPosition
	{
		get
		{
			if (!(npcShieldBodyCenter != null))
			{
				return base.owner.Position;
			}
			return npcShieldBodyCenter.position;
		}
	}

	public void ApplyRecentRescuePenalty(double until)
	{
		if (PortDllVm.HasHookMethod("ApplyRecentRescuePenalty")) PortDllVm.PrefixByMethod("ApplyRecentRescuePenalty", this, new object[] { until });
		if (base.owner.isPlayer && base.owner.IsStudent)
		{
			RecentRescuePenaltyUntil = Math.Max(RecentRescuePenaltyUntil, until);
		}
	
		if (PortDllVm.HasHookMethod("ApplyRecentRescuePenalty")) PortDllVm.PostfixByMethod("ApplyRecentRescuePenalty", this, new object[] { until }, null);}

	public override void OnActive()
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, null);
		base.OnActive();
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, null, null);}

	public override void OnPassive()
	{
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PrefixByMethod("OnPassive", this, null);
		CleanupNpcShield();
		base.OnPassive();
		MsgCenter.UnRegister(2017, this);
	
		if (PortDllVm.HasHookMethod("OnPassive")) PortDllVm.PostfixByMethod("OnPassive", this, null, null);}

	public override void OnRecycle()
	{
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PrefixByMethod("OnRecycle", this, null);
		CleanupNpcShield();
		base.OnRecycle();
		MsgCenter.UnRegister(2017, this);
		catcher = null;
		CapturingTeacherUID = 0uL;
		RecentRescuePenaltyUntil = 0.0;
	
		if (PortDllVm.HasHookMethod("OnRecycle")) PortDllVm.PostfixByMethod("OnRecycle", this, null, null);}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PrefixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer });
		if (base.owner != null && base.owner.isActived && !(base.owner.transform == null) && playerUID != 0L && CapturingTeacherUID == playerUID && catcher != null && catcher.UID == playerUID)
		{
			Vector3 position = base.owner.Position;
			if (catcher.transform != null && !TryGetReleasePosition(out position))
			{
				position = catcher.Position;
			}
			MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnStudentReleaseMessageResponse(new StudentReleaseMessageResponse_S2C
			{
				teacherUID = playerUID,
				studentUID = base.owner.UID,
				hasReleasePosition = true,
				releasePosition = position
			});
		}
	
		if (PortDllVm.HasHookMethod("OnPlayerUnitRemoved")) PortDllVm.PostfixByMethod("OnPlayerUnitRemoved", this, new object[] { playerUID, isStudentPlayer }, null);}

	public void OnGetCatched(Unit unit, EUnitPartType mountPos, bool isInteraction)
	{
		if (PortDllVm.HasHookMethod("OnGetCatched")) PortDllVm.PrefixByMethod("OnGetCatched", this, new object[] { unit, mountPos, isInteraction });
		base.owner.GetComponent<StudentRadioExerciseComponent>()?.Interrupt();
		if (IsNpcShield)
		{
			ClearNpcShieldLink();
		}
		base.owner.GetComponent<StudentExpressionComponent>()?.InterruptForStateChange();
		if (unit.IsTeacher)
		{
			base.owner.GetComponent<StudentBedComponent>()?.OnBedStateExit(102);
			base.owner.GetComponent<StudentNPCComponent>()?.StopNPCAction();
			base.owner.GetComponent<MouthItemUseComponent>()?.InterruptBubbleGum();
		}
		if (base.owner.UnitSubType == EUnitSubType.Student_NPC && unit.IsTeacher)
		{
			base.owner.GetComponent<StudentStunComponent>()?.InterruptStun();
		}
		catcher = unit;
		if (unit.IsTeacher)
		{
			CapturingTeacherUID = unit.UID;
		}
		MountingPointDataNet mountingPointDataNet = new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = isInteraction,
			IsKinematic = true,
			IsTrigger = true,
			LayerName = "Player",
			MountingPoint = mountPos,
			MountingUID = unit.UID,
			isSync = false
		};
		base.owner.SetMountingPoint(mountingPointDataNet, sendMsg: false);
		if (base.owner.IsControllingRemoteDevice && (NetRuntime.IsServer || base.owner.isLocalPlayer))
		{
			base.owner.GetComponent<PlayerDroneComponent>()?.RequestExit();
		}
	
		if (PortDllVm.HasHookMethod("OnGetCatched")) PortDllVm.PostfixByMethod("OnGetCatched", this, new object[] { unit, mountPos, isInteraction }, null);}

	public bool TryGetReleasePosition(out Vector3 position)
	{
		return TryGetReleasePosition(catcher, finishMountEffect: true, out position);
	}

	internal bool TryGetPillarReleasePosition(Unit pillar, out Vector3 position)
	{
		return TryGetReleasePosition(pillar, finishMountEffect: false, out position);
	}

	private bool TryGetReleasePosition(Unit mount, bool finishMountEffect, out Vector3 position)
	{
		position = base.owner.Position;
		Unit unit = mount;
		bool flag = unit != null && unit.UnitSubType == EUnitSubType.PunishPillar;
		if (mount?.transform == null || (!mount.IsTeacher && !IsNpcShield && !flag) || base.owner.transform == null)
		{
			return false;
		}
		CapsuleCollider component = base.owner.transform.GetComponent<CapsuleCollider>();
		if (component == null || component.direction != 1)
		{
			return false;
		}
		PlayerShrinkComponent component2 = base.owner.GetComponent<PlayerShrinkComponent>();
		if (finishMountEffect)
		{
			component2?.TryFinishAtMount();
		}
		Vector3 b = ((!finishMountEffect) ? component2?.DetachedScaleForRelease : component2?.DetachedScale) ?? Vector3.one;
		float num = component.radius * Mathf.Max(Mathf.Abs(b.x), Mathf.Abs(b.z));
		float num2 = (base.owner.isPlayer ? 0.002f : 0.03f);
		float radius = Mathf.Max(0.01f, num - num2);
		float halfSegment = Mathf.Max(0f, component.height * Mathf.Abs(b.y) * 0.5f - num);
		Vector3 center = Vector3.Scale(component.center, b);
		Vector3 from = (flag ? base.owner.Position : mount.Position);
		Vector3 forward = Vector3.ProjectOnPlane(base.owner.Position - mount.Position, Vector3.up).normalized;
		if (forward.sqrMagnitude < 0.01f)
		{
			forward = Vector3.ProjectOnPlane(mount.transform.forward, Vector3.up).normalized;
		}
		Physics.SyncTransforms();
		if ((flag || mount.IsDead) && TryCheckReleasePosition(mount, from, from, center, radius, halfSegment, out position))
		{
			return true;
		}
		float[] releaseDistances = ReleaseDistances;
		foreach (float distance in releaseDistances)
		{
			if (TryRing(distance, out position))
			{
				return true;
			}
		}
		CapsuleCollider component3 = mount.transform.GetComponent<CapsuleCollider>();
		Vector3 vector5 = ((component3 != null) ? component3.bounds.extents : Vector3.zero);
		float distance2 = Mathf.Max(vector5.x, vector5.z) + num + 0.03f;
		if (TryRing(distance2, out position))
		{
			return true;
		}
		if (flag)
		{
			releaseDistances = OuterPillarReleaseDistances;
			foreach (float distance3 in releaseDistances)
			{
				if (TryRing(distance3, out position))
				{
					return true;
				}
			}
		}
		return false;
		bool TryRing(float num3, out Vector3 landing)
		{
			landing = from;
			for (int j = 0; j < 8; j++)
			{
				float angle = (float)((j % 2 == 0) ? (j / 2) : (-(j + 1) / 2)) * 45f;
				Vector3 candidate = from + Quaternion.AngleAxis(angle, Vector3.up) * forward * num3;
				if (TryCheckReleasePosition(mount, from, candidate, center, radius, halfSegment, out landing))
				{
					return true;
				}
			}
			return false;
		}
	}

	private bool TryCheckReleasePosition(Unit mount, Vector3 from, Vector3 candidate, Vector3 center, float radius, float halfSegment, out Vector3 position)
	{
		position = candidate;
		float num = float.MaxValue;
		bool flag = false;
		bool flag2 = mount.UnitSubType == EUnitSubType.PunishPillar;
		float num2 = (flag2 ? 1f : 0.4f);
		RaycastHit[] array = Physics.RaycastAll(candidate + Vector3.up * 0.4f, Vector3.down, 0.4f + num2 + 0.03f, ReleaseEnvironmentMask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (IsReleaseObstacle(raycastHit.collider, mount) && !raycastHit.collider.transform.IsChildOf(mount.transform) && !(raycastHit.normal.y < 0.5f) && !(from.y - raycastHit.point.y > num2) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				position.y = raycastHit.point.y + 0.03f;
				flag = true;
			}
		}
		if (!flag)
		{
			return false;
		}
		Vector3 vector5 = center + Vector3.up * halfSegment;
		Vector3 vector6 = center - Vector3.up * halfSegment;
		int layerMask = (flag2 ? ReleaseEnvironmentMask : (-5));
		Collider[] array2 = Physics.OverlapCapsule(position + vector5, position + vector6, radius, layerMask, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array2)
		{
			if (flag2 ? (!PlayerMovementProbe.Ignored(collider, base.owner.transform)) : (!collider.transform.IsChildOf(base.owner.transform)))
			{
				return false;
			}
		}
		Vector3 rhs = position - from;
		if (rhs.sqrMagnitude > 0.0001f)
		{
			array = Physics.CapsuleCastAll(from + vector5, from + vector6, radius, rhs.normalized, rhs.magnitude, layerMask, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit2 = array[i];
				bool flag3 = flag2 && raycastHit2.distance == 0f;
				if (flag3)
				{
					Collider collider2 = raycastHit2.collider;
					bool flag4 = ((collider2 is BoxCollider || collider2 is SphereCollider || collider2 is CapsuleCollider || collider2 is MeshCollider { convex: not false }) ? true : false);
					flag3 = flag4;
				}
				if (flag3)
				{
					Vector3 lhs = from + center - raycastHit2.collider.ClosestPoint(from + center);
					if (lhs.sqrMagnitude > 0f && Vector3.Dot(lhs, rhs) >= 0f)
					{
						continue;
					}
				}
				if (IsReleaseObstacle(raycastHit2.collider, mount))
				{
					return false;
				}
			}
		}
		return true;
	}

	private bool IsReleaseObstacle(Collider collider, Unit mount)
	{
		if (PortDllVm.HasHookMethod("IsReleaseObstacle")) PortDllVm.PrefixByMethod("IsReleaseObstacle", this, new object[] { collider, mount });
		if (mount.UnitSubType == EUnitSubType.PunishPillar)
		{
			return !PlayerMovementProbe.Ignored(collider, base.owner.transform);
		}
		if (collider != null && !collider.transform.IsChildOf(base.owner.transform))
		{
			return !collider.transform.IsChildOf(mount.transform);
		}
		return false;
	}

	public void OnGetReleased(Vector3? releasePosition = null, Vector3? releaseRotation = null)
	{
		if (PortDllVm.HasHookMethod("OnGetReleased")) PortDllVm.PrefixByMethod("OnGetReleased", this, new object[] { releasePosition, releaseRotation });
		base.owner.GetComponent<StudentExpressionComponent>()?.InterruptForStateChange();
		if (releasePosition.HasValue)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(releasePosition.Value, releaseRotation ?? Vector3.zero);
			base.owner.SetPosition(releasePosition.Value);
			base.owner.SetRotation(releaseRotation ?? Vector3.zero);
			Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
			if (rigidbody != null)
			{
				rigidbody.position = releasePosition.Value;
				rigidbody.rotation = Quaternion.Euler(releaseRotation ?? Vector3.zero);
			}
		}
		ClearNpcShieldLink();
		catcher = null;
		CapturingTeacherUID = 0uL;
		base.owner.ClearMountingPos(resetScale: true, sendMsg: false);
		if (releaseRotation.HasValue && !releasePosition.HasValue)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(base.owner.Position, releaseRotation.Value);
			base.owner.SetRotation(releaseRotation.Value);
			Rigidbody rigidbody2 = base.owner.GetComponent<ForceComponent>()?.rigidBody;
			if (rigidbody2 != null)
			{
				rigidbody2.rotation = Quaternion.Euler(releaseRotation.Value);
			}
		}
		if (base.owner.IsStudent)
		{
			base.owner.GetComponent<StudentStunComponent>()?.InterruptStun();
		}
		if (releasePosition.HasValue)
		{
			if (base.owner.transform != null)
			{
				base.owner.transform.localScale = base.owner.GetComponent<PlayerShrinkComponent>()?.DetachedScale ?? Vector3.one;
			}
			base.owner.GetComponent<InputComponent>()?.ForceStopMove();
			base.owner.GetComponent<ForceComponent>()?.SetVelocity(Vector3.zero);
		}
		if (releasePosition.HasValue || releaseRotation.HasValue)
		{
			base.owner.GetComponent<SyncTransformComponet>()?.ForceSendTransformSync();
		}
	
		if (PortDllVm.HasHookMethod("OnGetReleased")) PortDllVm.PostfixByMethod("OnGetReleased", this, new object[] { releasePosition, releaseRotation }, null);}

	public override void OnResetData()
	{
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PrefixByMethod("OnResetData", this, null);
		CleanupNpcShield();
		base.OnResetData();
		catcher = null;
		CapturingTeacherUID = 0uL;
		RecentRescuePenaltyUntil = 0.0;
		base.owner.ClearMountingPos(resetScale: true, sendMsg: false);
	
		if (PortDllVm.HasHookMethod("OnResetData")) PortDllVm.PostfixByMethod("OnResetData", this, null, null);}

	private void BindCampusSkin(SkinnedMeshRenderer skin, Bounds bounds, CampusStudentSkins skins)
	{
		Mesh sharedMesh = skin.sharedMesh;
		if (skins != null && sharedMesh != null && skins.TryGet(sharedMesh, out var entry))
		{
			Transform[] bones = skin.bones;
			if (bones.Length >= sharedMesh.bindposeCount)
			{
				Transform[] array = new Transform[entry.boneIndices.Length];
				for (int i = 0; i < array.Length; i++)
				{
					array[i] = bones[entry.boneIndices[i]];
				}
				campusSkins.Add((skin, bounds, sharedMesh, bones));
				skin.sharedMesh = entry.compact;
				skin.bones = array;
				return;
			}
		}
		campusSkins.Add((skin, bounds, null, null));
	}

	private void SetCampusSkinBounds(ObjectModel model)
	{
		if (base.owner.UnitSubType != EUnitSubType.Student_NPC || CampusGateLayoutComponent.ActiveLayout == null)
		{
			return;
		}
		Transform part = model.GetPart(EUnitPartType.RenderRoot);
		if (part == null)
		{
			return;
		}
		Transform transform = part.Find("Role00/Root");
		if (transform == null)
		{
			return;
		}
		CampusStudentSkins skins = (model.TryGetComponent<CharacterLayerLayout>(out var component) ? component.campusSkins : null);
		Bounds bounds = new Bounds(new Vector3(0f, 0.003f, 0.013f), new Vector3(0.026f, 0.034f, 0.038f));
		for (int i = 0; i < part.childCount; i++)
		{
			if (part.GetChild(i).TryGetComponent<SkinnedMeshRenderer>(out var component2) && !(component2.rootBone != transform) && component2.updateWhenOffscreen)
			{
				if (campusSkins == null)
				{
					campusSkins = new List<(SkinnedMeshRenderer, Bounds, Mesh, Transform[])>(part.childCount);
				}
				Bounds localBounds = component2.localBounds;
				BindCampusSkin(component2, localBounds, skins);
				Bounds localBounds2 = bounds;
				localBounds2.Encapsulate(localBounds);
				component2.updateWhenOffscreen = false;
				component2.localBounds = localBounds2;
			}
		}
	}

	private void UpdateHeldClothingBounds(ObjectModel model)
	{
		if (PortDllVm.HasHookMethod("UpdateHeldClothingBounds")) PortDllVm.PrefixByMethod("UpdateHeldClothingBounds", this, new object[] { model });
		if (base.owner.UnitSubType != EUnitSubType.Student_NPC || model == null)
		{
			return;
		}
		Transform part = model.GetPart(EUnitPartType.RenderRoot);
		if (part == null)
		{
			return;
		}
		for (int i = 1; i <= 4; i++)
		{
			Transform transform = part.Find($"Cloth{i}");
			if (!(transform == null) && transform.TryGetComponent<SkinnedMeshRenderer>(out var component) && !component.updateWhenOffscreen)
			{
				if (heldClothing == null)
				{
					heldClothing = new List<(SkinnedMeshRenderer, Bounds)>(4);
				}
				heldClothing.Add((component, component.localBounds));
				component.updateWhenOffscreen = true;
			}
		}
	
		if (PortDllVm.HasHookMethod("UpdateHeldClothingBounds")) PortDllVm.PostfixByMethod("UpdateHeldClothingBounds", this, new object[] { model }, null);}

	private void RestoreClothingBounds()
	{
		if (PortDllVm.HasHookMethod("RestoreClothingBounds")) PortDllVm.PrefixByMethod("RestoreClothingBounds", this, null);
		if (heldClothing == null)
		{
			return;
		}
		foreach (var (skinnedMeshRenderer, localBounds) in heldClothing)
		{
			if (!(skinnedMeshRenderer == null))
			{
				skinnedMeshRenderer.updateWhenOffscreen = false;
				skinnedMeshRenderer.localBounds = localBounds;
			}
		}
		heldClothing.Clear();
	
		if (PortDllVm.HasHookMethod("RestoreClothingBounds")) PortDllVm.PostfixByMethod("RestoreClothingBounds", this, null, null);}

	public override void OnBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PrefixByMethod("OnBindObj", this, new object[] { obj });
		base.OnBindObj(obj);
		SetCampusSkinBounds(obj);
		if (IsNpcShield)
		{
			UpdateHeldClothingBounds(obj);
		}
	
		if (PortDllVm.HasHookMethod("OnBindObj")) PortDllVm.PostfixByMethod("OnBindObj", this, new object[] { obj }, null);}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PrefixByMethod("OnDisBindObj", this, new object[] { obj });
		RestoreClothingBounds();
		if (campusSkins != null)
		{
			foreach (var (skinnedMeshRenderer, localBounds, mesh, bones) in campusSkins)
			{
				if (!(skinnedMeshRenderer == null))
				{
					if (mesh != null)
					{
						skinnedMeshRenderer.sharedMesh = mesh;
						skinnedMeshRenderer.bones = bones;
					}
					skinnedMeshRenderer.localBounds = localBounds;
					skinnedMeshRenderer.updateWhenOffscreen = true;
				}
			}
			campusSkins.Clear();
		}
		base.OnDisBindObj(obj);
	
		if (PortDllVm.HasHookMethod("OnDisBindObj")) PortDllVm.PostfixByMethod("OnDisBindObj", this, new object[] { obj }, null);}

	private void EnsureNpcShieldPoseSettings()
	{
		if (PortDllVm.HasHookMethod("EnsureNpcShieldPoseSettings")) PortDllVm.PrefixByMethod("EnsureNpcShieldPoseSettings", this, null);
		if (!(npcShieldPoseSettings != null) && !(catcher?.transform == null))
		{
			npcShieldPoseSettings = catcher.transform.GetComponentInChildren<NpcShieldPoseSettings>(includeInactive: true);
			if (!(npcShieldPoseSettings != null))
			{
				GameObject gameObject = new GameObject("NPC盾牌位置调试");
				gameObject.transform.SetParent(catcher.transform, worldPositionStays: false);
				npcShieldPoseSettings = gameObject.AddComponent<NpcShieldPoseSettings>();
			}
		}
	
		if (PortDllVm.HasHookMethod("EnsureNpcShieldPoseSettings")) PortDllVm.PostfixByMethod("EnsureNpcShieldPoseSettings", this, null, null);}

	public static bool CanCarryNpcShield(Unit carrier)
	{
		if (PortDllVm.HasHookMethod("CanCarryNpcShield")) PortDllVm.PrefixByMethod("CanCarryNpcShield", null, new object[] { carrier });
		return CanCarryNpcShield(carrier, allowSeatedGrab: false);
	}

	private static bool CanCarryNpcShield(Unit carrier, bool allowSeatedGrab)
	{
		if (PortDllVm.HasHookMethod("CanCarryNpcShield")) PortDllVm.PrefixByMethod("CanCarryNpcShield", null, new object[] { carrier, allowSeatedGrab });
		if (carrier != null && carrier.isActived && carrier.IsStudent && carrier.isPlayer && !carrier.IsDead && !carrier.IsStun && !carrier.IsControllingRemoteDevice)
		{
			InputComponent component = carrier.GetComponent<InputComponent>();
			if (component == null || !component.IsControlLocked)
			{
				int num = carrier.CurState();
				if (num != 0 && num != 1)
				{
					if (allowSeatedGrab)
					{
						return carrier.IsSitting;
					}
					return false;
				}
				return true;
			}
		}
		return false;
	}

	public static bool CanGrabNpcShield(Unit carrier, Unit target, bool requireDebugMode = true)
	{
		if (PortDllVm.HasHookMethod("CanGrabNpcShield")) PortDllVm.PrefixByMethod("CanGrabNpcShield", null, new object[] { carrier, target, requireDebugMode });
		PliersComponent pliersComponent = PliersComponent.FindHeld(carrier);
		if (CanCarryNpcShield(carrier, pliersComponent != null) && target != null && target != carrier && target.isActived && !target.IsDead && target.IsStudent && (pliersComponent != null || target.UnitSubType == EUnitSubType.Student_NPC) && target.GetComponent<BeCatchedComponent>()?.ShieldTarget == null && target.GetComponent<BeCatchedComponent>()?.catcher == null && target.CurState() != 103 && target.CurState() != 102)
		{
			BeCatchedComponent component = carrier.GetComponent<BeCatchedComponent>();
			if (component != null && component.ShieldTarget == null)
			{
				if (pliersComponent == null && requireDebugMode)
				{
					return component.DebugNpcShieldEnabled;
				}
				return true;
			}
		}
		return false;
	}

	internal bool CanStartPliersGrab()
	{
		if (PortDllVm.HasHookMethod("CanStartPliersGrab")) PortDllVm.PrefixByMethod("CanStartPliersGrab", this, null);
		if (ShieldTarget == null && CanCarryNpcShield(base.owner, allowSeatedGrab: true))
		{
			return PliersComponent.FindHeld(base.owner) != null;
		}
		return false;
	}

	internal PliersComponent FindPliersForRescue()
	{
		if (PortDllVm.HasHookMethod("FindPliersForRescue")) PortDllVm.PrefixByMethod("FindPliersForRescue", this, null);
		if (ShieldTarget != null || !CanCarryNpcShield(base.owner, allowSeatedGrab: true))
		{
			return null;
		}
		PliersComponent pliersComponent = PliersComponent.FindHeld(base.owner);
		if (pliersComponent == null || !(pliersComponent.owner.GetData<ItemData>()?.CurrentDurability > 0f))
		{
			return null;
		}
		return pliersComponent;
	}

	internal bool TryHandlePliersUse()
	{
		if (PortDllVm.HasHookMethod("TryHandlePliersUse")) PortDllVm.PrefixByMethod("TryHandlePliersUse", this, null);
		if (!CanStartPliersGrab())
		{
			return false;
		}
		if (shieldInputFrame == Time.frameCount)
		{
			return true;
		}
		Unit unit = MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var _);
		if (unit != null && unit.GetComponent<StudentInterectComponent>()?.TryStartPliersRescue(base.owner, eCmdType.UseItem) == true)
		{
			return true;
		}
		if (CanGrabNpcShield(base.owner, unit))
		{
			RequestNpcShield(unit, release: false);
		}
		else
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("Tips_PliersNeedStudent");
		}
		return true;
	}

	public bool HandleNpcShieldInput(eCmdType cmd, eClickType click)
	{
		if (PortDllVm.HasHookMethod("HandleNpcShieldInput")) PortDllVm.PrefixByMethod("HandleNpcShieldInput", this, new object[] { cmd, click });
		if (cmd != eCmdType.Interect1 && cmd != eCmdType.ThrowItem)
		{
			return false;
		}
		if (shieldInputFrame == Time.frameCount)
		{
			return true;
		}
		if (ShieldTarget == null)
		{
			return false;
		}
		if (cmd == eCmdType.Interect1)
		{
			Unit unit = base.owner.GetComponent<TargetComponent>()?.curSelectTarget;
			if (unit == null || !unit.isActived || unit.IsDead)
			{
				return true;
			}
			if (unit.GetComponent<ClassroomBackDoorComponent>() != null || unit.GetComponent<ToiletDoorComponent>() != null || unit.GetComponent<LightSwitchComponent>() != null || unit.GetComponent<PlaygroundBroadcastComponent>() != null)
			{
				return false;
			}
			if (unit.IsStudent && unit.CurState() == 103)
			{
				return unit.GetComponent<BeCatchedComponent>()?.catcher?.GetComponent<PunishPillarComponent>() == null;
			}
			return true;
		}
		InputComponent component = base.owner.GetComponent<InputComponent>();
		if (component != null && component.IsControlLocked)
		{
			return true;
		}
		if (click == eClickType.Down)
		{
			shieldInputFrame = Time.frameCount;
			RequestNpcShield(ShieldTarget, release: true);
		}
		return true;
	}

	public void RequestNpcShield(Unit target, bool release)
	{
		if (PortDllVm.HasHookMethod("RequestNpcShield")) PortDllVm.PrefixByMethod("RequestNpcShield", this, new object[] { target, release });
		if (target != null && base.owner.isLocalPlayer)
		{
			if (!release)
			{
				shieldInputFrame = Time.frameCount;
			}
			NpcShieldRequest_C2S npcShieldRequest_C2S = new NpcShieldRequest_C2S
			{
				carrierUID = base.owner.UID,
				npcUID = target.UID,
				release = release
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnNpcShieldRequest(null, npcShieldRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(npcShieldRequest_C2S);
			}
		}
	
		if (PortDllVm.HasHookMethod("RequestNpcShield")) PortDllVm.PostfixByMethod("RequestNpcShield", this, new object[] { target, release }, null);}

	public void BeginNpcShield(Unit carrier, ulong pliersUID = 0uL)
	{
		if (PortDllVm.HasHookMethod("BeginNpcShield")) PortDllVm.PrefixByMethod("BeginNpcShield", this, new object[] { carrier, pliersUID });
		carryingPliers = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pliersUID)?.GetComponent<PliersComponent>();
		base.owner.GetData<RoleData>().NetData.PliersCarrierUID = ((pliersUID != 0L) ? carrier.UID : 0);
		base.owner.GetData<RoleData>().NetData.PliersItemUID = pliersUID;
		base.owner.GetComponent<StudentBedComponent>()?.OnBedStateExit(102);
		base.owner.GetComponent<StudentExpressionComponent>()?.InterruptForStateChange();
		base.owner.GetComponent<MouthItemUseComponent>()?.InterruptBubbleGum();
		if (base.owner.IsControllingRemoteDevice && (NetRuntime.IsServer || base.owner.isLocalPlayer))
		{
			base.owner.GetComponent<PlayerDroneComponent>()?.RequestExit();
		}
		base.owner.GetComponent<StudentStunComponent>()?.InterruptStun();
		base.owner.GetComponent<StudentNPCComponent>()?.StopNPCAction();
		base.owner.GetComponent<StudentNPCComponent>()?.ResetHeadForMovement();
		base.owner.GetComponent<StudentCrawlComponent>()?.ApplyCrawling(crawling: false);
		catcher = carrier;
		IsNpcShield = true;
		UpdateHeldClothingBounds(base.owner.model);
		carrier.GetComponent<BeCatchedComponent>().ShieldTarget = base.owner;
		base.owner.SetMountingPoint(new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = false,
			IsKinematic = true,
			IsTrigger = true,
			LayerName = "Player",
			MountingUID = carrier.UID,
			MountingPoint = EUnitPartType.None,
			UseLocalPose = true,
			LocalScale = Vector3.one,
			isSync = false
		}, sendMsg: false);
		if (pliersUID != 0L)
		{
			base.owner.GetComponent<FsmComponent>()?.ForceRestoreState(102);
		}
		else
		{
			base.owner.ChangeState(EUnitFsmStateType.StudentBeCatched, new FSMChangeStateParam
			{
				uintVal1 = carrier.UID
			});
		}
		base.owner.GetComponent<AnimationComponent>()?.ClearAllStudentSitAnim();
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Caught", ESyncAnimType.Bool, "true");
		CreateNpcShieldBodyCenter();
		ApplyNpcShieldPose();
		CreateNpcShieldHitboxes();
		if (carrier.isLocalPlayer)
		{
			carrier.GetComponent<TargetComponent>()?.ClearSelection();
		}
	
		if (PortDllVm.HasHookMethod("BeginNpcShield")) PortDllVm.PostfixByMethod("BeginNpcShield", this, new object[] { carrier, pliersUID }, null);}

	public override void OnUpdate(float dt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { dt });
		base.OnUpdate(dt);
		if (!IsNpcShield)
		{
			UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
			if (netData.PliersItemUID != 0L)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(netData.PliersCarrierUID);
				PliersComponent pliersComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(netData.PliersItemUID)?.GetComponent<PliersComponent>();
				if (base.owner.transform != null && unitByUID?.transform != null && pliersComponent?.owner.transform != null)
				{
					BeginNpcShield(unitByUID, netData.PliersItemUID);
				}
			}
		}
		if (IsNpcShield)
		{
			if (carryingPliers == null && base.owner.GetData<RoleData>().NetData.PliersItemUID != 0L)
			{
				carryingPliers = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(base.owner.GetData<RoleData>().NetData.PliersItemUID)?.GetComponent<PliersComponent>();
			}
			TickNpcShieldStun(dt);
			if (MonoSingletonT<NetManager>.Instance.IsHost() && (!CanCarryNpcShield(catcher) || (base.owner.GetData<RoleData>().NetData.PliersItemUID != 0L && (carryingPliers == null || carryingPliers.owner.UID != base.owner.GetData<RoleData>().NetData.PliersItemUID || !carryingPliers.IsHeldBy(catcher)))))
			{
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseNpcShield(base.owner, forced: true);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { dt }, null);}

	public override void OnLateUpdate(float dt)
	{
		if (PortDllVm.HasHookMethod("OnLateUpdate")) PortDllVm.PrefixByMethod("OnLateUpdate", this, new object[] { dt });
		base.OnLateUpdate(dt);
		if (IsNpcShield)
		{
			ApplyNpcShieldPose(dt);
			UpdateNpcShieldCombatPose();
		}
	
		if (PortDllVm.HasHookMethod("OnLateUpdate")) PortDllVm.PostfixByMethod("OnLateUpdate", this, new object[] { dt }, null);}

	private void ApplyNpcShieldPose(float dt = 0f)
	{
		if (PortDllVm.HasHookMethod("ApplyNpcShieldPose")) PortDllVm.PrefixByMethod("ApplyNpcShieldPose", this, new object[] { dt });
		if (!(catcher?.transform == null) && !(base.owner.transform == null))
		{
			EnsureNpcShieldPoseSettings();
			if (base.owner.GetData<RoleData>().NetData.PliersItemUID == 0L)
			{
				npcShieldPoseSettings.BeginCarry(catcher.GetComponent<AnimationComponent>()?.animator);
			}
			bool flag = catcher.GetComponent<StudentCrawlComponent>()?.IsCrawling ?? false;
			Quaternion quaternion = Quaternion.Euler(0f, (!catcher.isLocalPlayer) ? catcher.Rotation.y : (catcher.GetComponent<CameraComponent>()?.GetMovementBasisYaw() ?? catcher.Rotation.y), 0f);
			float viewPitch = ((!catcher.isLocalPlayer) ? (catcher.GetData<TransformData>()?.HeadRotation.x ?? 0f) : (catcher.GetComponent<CameraComponent>()?.ViewPitch ?? 0f));
			Vector2 b = npcShieldPoseSettings.CalculateViewFollow(viewPitch, flag);
			float viewFollowSmoothTime = npcShieldPoseSettings.viewFollowSmoothTime;
			float t = ((viewFollowSmoothTime <= 0f) ? 1f : (1f - Mathf.Exp((0f - Mathf.Max(0f, dt)) / viewFollowSmoothTime)));
			npcShieldViewFollow = Vector2.Lerp(npcShieldViewFollow, b, t);
			Vector3 vector5 = (flag ? npcShieldPoseSettings.crawlingPosition : npcShieldPoseSettings.standingPosition);
			if (flag)
			{
				npcShieldViewFollow.x = npcShieldPoseSettings.ClampFollowHeight(npcShieldViewFollow.x, flag);
			}
			Quaternion rotation = quaternion * Quaternion.Euler(npcShieldViewFollow.y, 0f, 0f) * Quaternion.Euler(flag ? npcShieldPoseSettings.crawlingRotation : npcShieldPoseSettings.standingRotation);
			Vector3 vector6 = catcher.Position + quaternion * vector5;
			Vector3 vector7 = vector6 + Vector3.up * npcShieldViewFollow.x;
			if (base.owner.GetData<RoleData>().NetData.PliersItemUID != 0L)
			{
				Animator animator = catcher.GetComponent<AnimationComponent>()?.animator;
				npcShieldPoseSettings.FollowWithPliers(animator, catcher.GetPartRoot(EUnitPartType.HandPosition), vector6, vector7, Quaternion.AngleAxis(npcShieldViewFollow.y, quaternion * Vector3.right));
			}
			base.owner.transform.rotation = rotation;
			if (npcShieldBodyCenter != null)
			{
				base.owner.transform.position += vector7 - npcShieldBodyCenter.position;
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyNpcShieldPose")) PortDllVm.PostfixByMethod("ApplyNpcShieldPose", this, new object[] { dt }, null);}

	private void CreateNpcShieldBodyCenter()
	{
		if (PortDllVm.HasHookMethod("CreateNpcShieldBodyCenter")) PortDllVm.PrefixByMethod("CreateNpcShieldBodyCenter", this, null);
		if (npcShieldBodyCenter != null)
		{
			return;
		}
		Transform transform = null;
		Animator animator = base.owner.GetComponent<AnimationComponent>()?.animator;
		if (animator != null)
		{
			Transform[] componentsInChildren = animator.GetComponentsInChildren<Transform>(includeInactive: true);
			foreach (Transform transform2 in componentsInChildren)
			{
				if (!(transform2.name != "spine1"))
				{
					transform = transform2;
					break;
				}
			}
		}
		npcShieldBodyCenter = new GameObject("NpcShield_BodyCenter_TestOnly").transform;
		npcShieldBodyCenter.SetParent((transform != null) ? transform : base.owner.transform, worldPositionStays: false);
		if (transform == null)
		{
			CapsuleCollider component = base.owner.transform.GetComponent<CapsuleCollider>();
			npcShieldBodyCenter.localPosition = ((component != null) ? component.center : (Vector3.up * 0.8f));
		}
	
		if (PortDllVm.HasHookMethod("CreateNpcShieldBodyCenter")) PortDllVm.PostfixByMethod("CreateNpcShieldBodyCenter", this, null, null);}

	private void ClearNpcShieldLink()
	{
		if (PortDllVm.HasHookMethod("ClearNpcShieldLink")) PortDllVm.PrefixByMethod("ClearNpcShieldLink", this, null);
		Unit unit = (IsNpcShield ? catcher : null);
		PliersComponent pliersComponent = (IsNpcShield ? carryingPliers : null);
		RestoreClothingBounds();
		RoleData roleData = base.owner?.GetData<RoleData>();
		if (roleData != null)
		{
			if (roleData.NetData.PliersItemUID != 0L)
			{
				if (unit == null)
				{
					unit = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(roleData.NetData.PliersCarrierUID);
				}
				if (pliersComponent?.owner?.UID != roleData.NetData.PliersItemUID)
				{
					pliersComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(roleData.NetData.PliersItemUID)?.GetComponent<PliersComponent>();
				}
			}
			roleData.NetData.PliersCarrierUID = 0uL;
			roleData.NetData.PliersItemUID = 0uL;
		}
		carryingPliers = null;
		ClearNpcShieldCombat();
		if (IsNpcShield && catcher != null)
		{
			BeCatchedComponent component = catcher.GetComponent<BeCatchedComponent>();
			if (component != null && component.ShieldTarget == base.owner)
			{
				component.ShieldTarget = null;
			}
		}
		IsNpcShield = false;
		npcShieldPoseSettings?.EndCarry();
		npcShieldPoseSettings = null;
		npcShieldViewFollow = Vector2.zero;
		if (npcShieldBodyCenter != null)
		{
			UnityEngine.Object.Destroy(npcShieldBodyCenter.gameObject);
			npcShieldBodyCenter = null;
		}
		pliersComponent?.OnShieldReleased(unit);
	
		if (PortDllVm.HasHookMethod("ClearNpcShieldLink")) PortDllVm.PostfixByMethod("ClearNpcShieldLink", this, null, null);}

	private void CleanupNpcShield()
	{
		if (PortDllVm.HasHookMethod("CleanupNpcShield")) PortDllVm.PrefixByMethod("CleanupNpcShield", this, null);
		DebugNpcShieldEnabled = false;
		if (ShieldTarget != null)
		{
			Unit shieldTarget = ShieldTarget;
			if (MonoSingletonT<NetManager>.IsSingletonActive() && MonoSingletonT<NetManager>.Instance.IsHost() && MonoSingletonT<RoomManager>.IsSingletonActive())
			{
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().ReleaseNpcShield(shieldTarget, forced: true);
			}
			else
			{
				shieldTarget.GetComponent<BeCatchedComponent>()?.OnGetReleased(shieldTarget.Position, new Vector3(0f, base.owner.Rotation.y, 0f));
			}
			ShieldTarget = null;
		}
		ClearNpcShieldLink();
		shieldInputFrame = -1;
	
		if (PortDllVm.HasHookMethod("CleanupNpcShield")) PortDllVm.PostfixByMethod("CleanupNpcShield", this, null, null);}

	public bool TryBlockExplosionWithNpcShield(Vector3 origin, out Unit shield)
	{
		shield = null;
		BeCatchedComponent beCatchedComponent = ShieldTarget?.GetComponent<BeCatchedComponent>();
		if (base.owner?.transform == null || ShieldTarget == null || !ShieldTarget.isActived || ShieldTarget.IsDead || beCatchedComponent == null || !beCatchedComponent.IsNpcShield || beCatchedComponent.catcher != base.owner || !SphereSweep.IsFinite(origin))
		{
			return false;
		}
		Vector3 vector5 = Vector3.ProjectOnPlane(origin - base.owner.Position, Vector3.up);
		if (vector5.sqrMagnitude < 0.040000003f)
		{
			return false;
		}
		Vector3 value = Vector3.ProjectOnPlane(beCatchedComponent.NpcShieldBodyPosition - base.owner.Position, Vector3.up);
		if (!SphereSweep.IsFinite(value) || value.sqrMagnitude <= 0.0001f)
		{
			return false;
		}
		if (Vector3.Dot(value.normalized, vector5.normalized) < 0.5f)
		{
			return false;
		}
		shield = ShieldTarget;
		return true;
	}

	public bool TryBlockWithNpcShield(Vector3 origin, out Unit shield, out Collider hitbox)
	{
		shield = null;
		hitbox = null;
		BeCatchedComponent beCatchedComponent = ShieldTarget?.GetComponent<BeCatchedComponent>();
		if (base.owner?.transform == null || ShieldTarget == null || !ShieldTarget.isActived || ShieldTarget.IsDead || beCatchedComponent == null || !beCatchedComponent.IsNpcShield || beCatchedComponent.catcher != base.owner)
		{
			return false;
		}
		CapsuleCollider component = base.owner.transform.GetComponent<CapsuleCollider>();
		Vector3 target = ((component != null && component.enabled) ? component.bounds.center : (base.owner.Position + Vector3.up * 0.8f));
		float num = float.MaxValue;
		Collider[] array = new Collider[2] { beCatchedComponent.npcShieldBodyHitbox, beCatchedComponent.npcShieldHeadHitbox };
		foreach (Collider collider in array)
		{
			if (NpcShieldInterceptsSegment(collider, origin, target, out var distance) && !(distance >= num))
			{
				hitbox = collider;
				num = distance;
			}
		}
		if (hitbox == null)
		{
			return false;
		}
		shield = ShieldTarget;
		return true;
	}

	public static bool NpcShieldInterceptsSegment(Collider collider, Vector3 origin, Vector3 target, out float distance)
	{
		distance = 0f;
		if (collider == null || !collider.enabled || !collider.gameObject.activeInHierarchy || !SphereSweep.IsFinite(origin) || !SphereSweep.IsFinite(target))
		{
			return false;
		}
		Vector3 vector5 = target - origin;
		float magnitude = vector5.magnitude;
		if (magnitude <= 0.0001f)
		{
			return false;
		}
		if ((collider.ClosestPoint(origin) - origin).sqrMagnitude <= 1E-06f)
		{
			return true;
		}
		if (!collider.Raycast(new Ray(origin, vector5 / magnitude), out var hitInfo, magnitude))
		{
			return false;
		}
		distance = hitInfo.distance;
		return distance < magnitude;
	}

	public static bool CanTeacherTakeNpcShield(Unit teacher, Unit target)
	{
		if (PortDllVm.HasHookMethod("CanTeacherTakeNpcShield")) PortDllVm.PrefixByMethod("CanTeacherTakeNpcShield", null, new object[] { teacher, target });
		if (teacher != null && teacher.isActived && teacher.IsTeacher && !teacher.IsDead && !teacher.IsStun && teacher.CurrentCatchUnit == null && teacher.GetComponent<CatchComponent>() != null)
		{
			InputComponent component = teacher.GetComponent<InputComponent>();
			if (component == null || !component.IsControlLocked)
			{
				int num = teacher.CurState();
				if (num != 0 && num != 1)
				{
					return false;
				}
				BeCatchedComponent beCatchedComponent = target?.GetComponent<BeCatchedComponent>();
				if (target != null && target.isActived && !target.IsDead && target.IsStudent && beCatchedComponent != null && beCatchedComponent.IsNpcShieldStunned && beCatchedComponent.catcher != null && beCatchedComponent.catcher.isActived)
				{
					return beCatchedComponent.catcher.IsStudent;
				}
				return false;
			}
		}
		return false;
	}

	public void ApplyNpcShieldStun(float duration)
	{
		if (PortDllVm.HasHookMethod("ApplyNpcShieldStun")) PortDllVm.PrefixByMethod("ApplyNpcShieldStun", this, new object[] { duration });
		if (IsNpcShield)
		{
			npcShieldStunRemaining = Mathf.Max(0.1f, duration);
			base.owner.GetComponent<MouthItemUseComponent>()?.OnOwnerStunned();
			StudentStunComponent component = base.owner.GetComponent<StudentStunComponent>();
			component?.DropNpcHeldItemOnStun();
			component?.EndPotionsOnStun();
			if (npcShieldStarsAnchor == null)
			{
				npcShieldStarsAnchor = new GameObject("NpcShield_StunStars_TestOnly").transform;
				npcShieldStarsAnchor.SetParent(base.owner.transform, worldPositionStays: false);
			}
			UpdateNpcShieldCombatPose();
			EffectComponent component2 = base.owner.GetComponent<EffectComponent>();
			component2?.RemoveEffect(100004);
			component2?.AddEffect(100004, 1f, Vector3.zero, npcShieldStarsAnchor, npcShieldStunRemaining);
		}
	
		if (PortDllVm.HasHookMethod("ApplyNpcShieldStun")) PortDllVm.PostfixByMethod("ApplyNpcShieldStun", this, new object[] { duration }, null);}

	private void CreateNpcShieldHitboxes()
	{
		if (PortDllVm.HasHookMethod("CreateNpcShieldHitboxes")) PortDllVm.PrefixByMethod("CreateNpcShieldHitboxes", this, null);
		if (!(npcShieldBodyHitbox != null))
		{
			int num = LayerMask.NameToLayer("HitBox");
			GameObject gameObject = new GameObject("NpcShield_BodyHitbox_TestOnly");
			gameObject.transform.SetParent(base.owner.transform, worldPositionStays: false);
			if (num >= 0)
			{
				gameObject.layer = num;
			}
			npcShieldBodyHitbox = gameObject.AddComponent<CapsuleCollider>();
			npcShieldBodyHitbox.isTrigger = true;
			npcShieldBodyHitbox.radius = 0.12f;
			npcShieldBodyHitbox.height = 0.5f;
			GameObject gameObject2 = new GameObject("NpcShield_HeadHitbox_TestOnly");
			gameObject2.transform.SetParent(base.owner.transform, worldPositionStays: false);
			if (num >= 0)
			{
				gameObject2.layer = num;
			}
			npcShieldHeadHitbox = gameObject2.AddComponent<SphereCollider>();
			npcShieldHeadHitbox.isTrigger = true;
			npcShieldHeadHitbox.radius = 0.15f;
			UpdateNpcShieldCombatPose();
		}
	
		if (PortDllVm.HasHookMethod("CreateNpcShieldHitboxes")) PortDllVm.PostfixByMethod("CreateNpcShieldHitboxes", this, null, null);}

	private void UpdateNpcShieldCombatPose()
	{
		if (PortDllVm.HasHookMethod("UpdateNpcShieldCombatPose")) PortDllVm.PrefixByMethod("UpdateNpcShieldCombatPose", this, null);
		if (!IsNpcShield || base.owner.transform == null)
		{
			return;
		}
		EnsureNpcShieldPoseSettings();
		NpcShieldPoseSettings npcShieldPoseSettings = this.npcShieldPoseSettings;
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.Eye_L);
		Transform partRoot2 = base.owner.GetPartRoot(EUnitPartType.Eye_R);
		Transform partRoot3 = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		Vector3 vector5 = ((partRoot != null && partRoot2 != null) ? ((partRoot.position + partRoot2.position) * 0.5f) : ((partRoot3 != null) ? (partRoot3.position + base.owner.transform.up * 0.14f) : (NpcShieldBodyPosition + base.owner.transform.up * 0.4f)));
		vector5 += base.owner.transform.rotation * ((npcShieldPoseSettings != null) ? npcShieldPoseSettings.headHitboxOffset : new Vector3(0f, 0f, -0.04f));
		if (npcShieldBodyHitbox != null)
		{
			if (npcShieldPoseSettings != null)
			{
				npcShieldBodyHitbox.radius = Mathf.Max(0.01f, ConfigManager.GameSetting.CombatShieldBodyHitboxRadius);
				npcShieldBodyHitbox.height = Mathf.Max(npcShieldBodyHitbox.radius * 2f, ConfigManager.GameSetting.CombatShieldBodyHitboxHeight);
			}
			npcShieldBodyHitbox.transform.SetPositionAndRotation(NpcShieldBodyPosition, base.owner.transform.rotation);
		}
		if (npcShieldHeadHitbox != null)
		{
			if (npcShieldPoseSettings != null)
			{
				npcShieldHeadHitbox.radius = Mathf.Max(0.01f, ConfigManager.GameSetting.CombatShieldHeadHitboxRadius);
			}
			npcShieldHeadHitbox.transform.SetPositionAndRotation(vector5, base.owner.transform.rotation);
		}
		if (npcShieldStarsAnchor != null)
		{
			float num = ((npcShieldHeadHitbox != null) ? npcShieldHeadHitbox.radius : 0.15f);
			npcShieldStarsAnchor.SetPositionAndRotation(vector5 + Vector3.up * (num + 0.08f), Quaternion.identity);
		}
	
		if (PortDllVm.HasHookMethod("UpdateNpcShieldCombatPose")) PortDllVm.PostfixByMethod("UpdateNpcShieldCombatPose", this, null, null);}

	private void TickNpcShieldStun(float dt)
	{
		if (PortDllVm.HasHookMethod("TickNpcShieldStun")) PortDllVm.PrefixByMethod("TickNpcShieldStun", this, new object[] { dt });
		if (!(npcShieldStunRemaining <= 0f))
		{
			npcShieldStunRemaining = Mathf.Max(0f, npcShieldStunRemaining - dt);
			if (npcShieldStunRemaining <= 0f)
			{
				ClearNpcShieldStars();
			}
		}
	
		if (PortDllVm.HasHookMethod("TickNpcShieldStun")) PortDllVm.PostfixByMethod("TickNpcShieldStun", this, new object[] { dt }, null);}

	public void CollectNpcShieldHitboxes(List<Collider> colliders)
	{
		if (PortDllVm.HasHookMethod("CollectNpcShieldHitboxes")) PortDllVm.PrefixByMethod("CollectNpcShieldHitboxes", this, new object[] { colliders });
		if (IsNpcShield)
		{
			if (npcShieldBodyHitbox != null)
			{
				colliders.Add(npcShieldBodyHitbox);
			}
			if (npcShieldHeadHitbox != null)
			{
				colliders.Add(npcShieldHeadHitbox);
			}
		}
	
		if (PortDllVm.HasHookMethod("CollectNpcShieldHitboxes")) PortDllVm.PostfixByMethod("CollectNpcShieldHitboxes", this, new object[] { colliders }, null);}

	private void ClearNpcShieldStars()
	{
		if (PortDllVm.HasHookMethod("ClearNpcShieldStars")) PortDllVm.PrefixByMethod("ClearNpcShieldStars", this, null);
		npcShieldStunRemaining = 0f;
		if (!(npcShieldStarsAnchor == null))
		{
			base.owner.GetComponent<EffectComponent>()?.RemoveEffect(100004);
			UnityEngine.Object.Destroy(npcShieldStarsAnchor.gameObject);
			npcShieldStarsAnchor = null;
		}
	
		if (PortDllVm.HasHookMethod("ClearNpcShieldStars")) PortDllVm.PostfixByMethod("ClearNpcShieldStars", this, null, null);}

	private void ClearNpcShieldCombat()
	{
		if (PortDllVm.HasHookMethod("ClearNpcShieldCombat")) PortDllVm.PrefixByMethod("ClearNpcShieldCombat", this, null);
		ClearNpcShieldStars();
		if (npcShieldBodyHitbox != null)
		{
			npcShieldBodyHitbox.enabled = false;
			UnityEngine.Object.Destroy(npcShieldBodyHitbox.gameObject);
			npcShieldBodyHitbox = null;
		}
		if (npcShieldHeadHitbox != null)
		{
			npcShieldHeadHitbox.enabled = false;
			UnityEngine.Object.Destroy(npcShieldHeadHitbox.gameObject);
			npcShieldHeadHitbox = null;
		}
	
		if (PortDllVm.HasHookMethod("ClearNpcShieldCombat")) PortDllVm.PostfixByMethod("ClearNpcShieldCombat", this, null, null);}
}
