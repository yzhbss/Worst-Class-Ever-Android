using System;
using UnityEngine;

public sealed class PenComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	private Unit holder;

	private ulong holderUID;

	private Animator holderAnimator;

	private string animationParameter;

	private MountingPointDataNet returnMount;

	private bool hasReturnMount;

	private bool returning;

	private bool playerWriting;

	private bool usingPenMount;

	private Vector3 heldWorldScale;

	private int returnRequestedFrame;

	private float returnWaitTime;

	private Rigidbody[] rigidbodies;

	private const float MaxReturnWaitTime = 2f;

	public int HoldVersion { get; private set; }

	internal override bool ShouldRunFixedUpdate => base.owner.PendingStudyItemPhysics;

	public override void OnActive()
	{
		base.OnActive();
		returnMount = default;
		hasReturnMount = false;
		ClearHoldingState();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		rigidbodies = obj.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		KeepKinematic();
		CaptureReturnMount(obj.transform.lossyScale);
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		rigidbodies = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		rigidbodies = null;
		base.OnRecycle();
	}

	public override void OnFixedUpdate(float dt)
	{
		base.OnFixedUpdate(dt);
		base.owner.PendingStudyItemPhysics = false;
		KeepKinematic();
	}

	private void KeepKinematic()
	{
		if (rigidbodies == null)
		{
			return;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data != null)
		{
			data.NetData.MountingPointNet.IsKinematic = true;
		}
		Rigidbody[] array = rigidbodies;
		foreach (Rigidbody rigidbody in array)
		{
			if (rigidbody != null && !rigidbody.isKinematic)
			{
				rigidbody.isKinematic = true;
			}
		}
	}

	public override void OnPassive()
	{
		if (holder != null && holder.UID == holderUID && !holder.IsDead)
		{
			SetPlayerWriting(value: false);
			SetAnimation(value: false);
			StudentItemUseComponent component = holder.GetComponent<StudentItemUseComponent>();
			if (component?.currentHoldUnit == base.owner)
			{
				component.ClearHandItem(backItem: false, stopUseAction: false);
			}
		}
		ClearHoldingState();
		returnMount = default;
		hasReturnMount = false;
		base.OnPassive();
	}

	public bool IsInUseByOther(Unit user)
	{
		if (user == null)
		{
			return true;
		}
		if (holder != null && holderUID != user.UID)
		{
			return true;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue && IsHoldingPoint(mountingPointNet.MountingPoint) && mountingPointNet.MountingUID != 0L)
		{
			return mountingPointNet.MountingUID != user.UID;
		}
		return false;
	}

	public bool IsHeldBy(Unit user)
	{
		if (user != null && holder == user && holderUID == user.UID)
		{
			return IsMountedToHolder();
		}
		return false;
	}

	public bool CanWriteExamWith(Unit user)
	{
		if (!returning)
		{
			return IsHeldBy(user);
		}
		return false;
	}

	public bool CanBeHeldBy(Unit user)
	{
		if (!SeatInteractionUtility.CanInteract(user, base.owner))
		{
			return false;
		}
		if (!base.IsActive || base.owner.IsDead || base.owner.transform == null || user == null || user.IsDead || MonoSingletonT<NetManager>.Instance == null || (!user.isLocalPlayer && (!MonoSingletonT<NetManager>.Instance.IsHost() || user.UnitSubType != EUnitSubType.Student_NPC)))
		{
			return false;
		}
		EUnitPartType point = ((!user.IsSitting) ? EUnitPartType.HandPosition : EUnitPartType.PlayerAnim_Pen);
		if (!TryGetHoldingPart(user, point, out var _) || (user.IsSitting && user.GetComponent<AnimationComponent>()?.animator == null))
		{
			return false;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data == null)
		{
			return false;
		}
		if (holder != user || holderUID != user.UID || !IsMountedToHolder())
		{
			if (holder == null && data.NetData.IsInteraction)
			{
				return !IsHoldingPoint(data.NetData.MountingPointNet.MountingPoint);
			}
			return false;
		}
		return true;
	}

	public bool BeginHolding(Unit user, string parameter)
	{
		if (!CanBeHeldBy(user))
		{
			return false;
		}
		Vector3 lossyScale = base.owner.transform.lossyScale;
		SetPlayerWriting(value: false);
		if (holder == null)
		{
			CaptureReturnMount(lossyScale);
			heldWorldScale = lossyScale;
		}
		else if (animationParameter != parameter)
		{
			SetAnimation(value: false);
		}
		HoldVersion++;
		holder = user;
		holderUID = user.UID;
		holderAnimator = user.GetComponent<AnimationComponent>()?.animator;
		animationParameter = parameter;
		returning = false;
		returnWaitTime = 0f;
		if (!SetHoldingMount(user.IsSitting))
		{
			ClearHoldingState();
			return false;
		}
		SetAnimation(usingPenMount);
		return true;
	}

	public void HoldInHand(Unit user)
	{
		if (user != null && holder == user && holderUID == user.UID && !returning)
		{
			SetPlayerWriting(value: false);
			SetAnimation(value: false);
			SetHoldingMount(usePenMount: false);
		}
	}

	private bool SetHoldingMount(bool usePenMount)
	{
		EUnitPartType eUnitPartType = ((!usePenMount) ? EUnitPartType.HandPosition : EUnitPartType.PlayerAnim_Pen);
		if (!TryGetHoldingPart(holder, eUnitPartType, out var part))
		{
			return false;
		}
		Vector3 lossyScale = part.lossyScale;
		float num = holder.GetComponent<PlayerShrinkComponent>()?.ScaleFactor ?? 1f;
		Transform transform = (usePenMount ? null : base.owner.GetPartRoot(EUnitPartType.ItemHandPos));
		base.owner.SetMountingPoint(new MountingPointDataNet
		{
			HaveValue = true,
			MountingUID = holderUID,
			MountingPoint = eUnitPartType,
			IsKinematic = true,
			IsTrigger = usePenMount,
			IsInteraction = false,
			LayerName = (usePenMount ? returnMount.LayerName : "IngorePhysics"),
			isSync = false,
			resetLocalScale = !usePenMount,
			UseLocalPose = (usePenMount || transform != null),
			LocalPosition = ((transform != null) ? transform.localPosition : Vector3.zero),
			LocalRotation = ((transform != null) ? transform.localEulerAngles : Vector3.zero),
			LocalScale = (usePenMount ? (new Vector3(heldWorldScale.x / lossyScale.x, heldWorldScale.y / lossyScale.y, heldWorldScale.z / lossyScale.z) * num) : Vector3.one)
		});
		usingPenMount = usePenMount;
		return true;
	}

	private static bool TryGetHoldingPart(Unit user, EUnitPartType point, out Transform part)
	{
		part = user?.GetPartRoot(point);
		if (part == null)
		{
			return false;
		}
		Vector3 lossyScale = part.lossyScale;
		if (Mathf.Abs(lossyScale.x) >= 1E-06f && Mathf.Abs(lossyScale.y) >= 1E-06f)
		{
			return Mathf.Abs(lossyScale.z) >= 1E-06f;
		}
		return false;
	}

	public void EndHolding(Unit user, int version, bool returnImmediately = false)
	{
		if (holder == user && user != null && user.UID == holderUID && version == HoldVersion && !returning)
		{
			SetPlayerWriting(value: false);
			SetAnimation(value: false);
			returning = true;
			returnWaitTime = 0f;
			returnRequestedFrame = Time.frameCount;
			if (!IsMountedToHolder())
			{
				ClearHoldingState();
			}
			else if (returnImmediately || user.IsDead || !usingPenMount)
			{
				ReturnToOriginalPose();
			}
		}
	}

	public override void OnLateUpdate(float deltaTime)
	{
		base.OnLateUpdate(deltaTime);
		if (holder != null && !returning && !IsMountedToHolder())
		{
			SetPlayerWriting(value: false);
			SetAnimation(value: false);
			StudentItemUseComponent component = holder.GetComponent<StudentItemUseComponent>();
			if (component?.currentHoldUnit == base.owner)
			{
				component.ClearHandItem(backItem: false, stopUseAction: false);
			}
			StudentItemComponent component2 = base.owner.GetComponent<StudentItemComponent>();
			if (component2?.holder == holder)
			{
				component2.holder = null;
			}
			ClearHoldingState();
		}
		if (holder != null && !returning && !holder.IsDead && holder.UID == holderUID && usingPenMount != holder.IsSitting)
		{
			SetPlayerWriting(value: false);
			if (SetHoldingMount(holder.IsSitting))
			{
				SetAnimation(usingPenMount);
			}
		}
		if (!returning || Time.frameCount <= returnRequestedFrame)
		{
			return;
		}
		if (holder == null || holder.IsDead || holder.UID != holderUID || !IsMountedToHolder() || holderAnimator == null || !holderAnimator.isActiveAndEnabled || !IsPenAnimationActive(holderAnimator))
		{
			ReturnToOriginalPose();
			return;
		}
		returnWaitTime += Mathf.Max(0f, deltaTime);
		if (returnWaitTime >= 2f)
		{
			SetPlayerWriting(value: false);
			SetAnimation(value: false);
			ReturnToOriginalPose();
		}
	}

	private void CaptureReturnMount(Vector3 worldScale)
	{
		if (hasReturnMount)
		{
			return;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data == null || base.owner.transform == null)
		{
			return;
		}
		returnMount = data.NetData.MountingPointNet;
		returnMount.IsKinematic = true;
		bool flag = returnMount.HaveValue && returnMount.MountingUID != 0L && IsHoldingPoint(returnMount.MountingPoint);
		if (returnMount.HaveValue && returnMount.MountingUID != 0L && !flag)
		{
			returnMount.IsInteraction = data.NetData.IsInteraction;
			if (string.IsNullOrEmpty(returnMount.LayerName))
			{
				returnMount.LayerName = LayerMask.LayerToName(base.owner.gameObject.layer);
			}
			hasReturnMount = true;
			return;
		}
		Collider componentInChildren = base.owner.transform.GetComponentInChildren<Collider>(includeInactive: true);
		returnMount = new MountingPointDataNet
		{
			HaveValue = true,
			MountingUID = 0uL,
			MountingPoint = EUnitPartType.None,
			IsInteraction = (flag || data.NetData.IsInteraction),
			IsKinematic = true,
			IsTrigger = (!flag && componentInChildren != null && componentInChildren.isTrigger),
			LayerName = (flag ? "Interaction" : LayerMask.LayerToName(base.owner.gameObject.layer)),
			isSync = returnMount.isSync,
			UseLocalPose = true,
			LocalPosition = base.owner.BornPosition,
			LocalRotation = base.owner.transform.eulerAngles,
			LocalScale = worldScale
		};
		hasReturnMount = true;
	}

	private bool IsMountedToHolder()
	{
		RoleData data = base.owner.GetData<RoleData>();
		if (data != null && data.NetData.MountingPointNet.HaveValue && data.NetData.MountingPointNet.MountingUID == holderUID)
		{
			return IsHoldingPoint(data.NetData.MountingPointNet.MountingPoint);
		}
		return false;
	}

	private static bool IsHoldingPoint(EUnitPartType point)
	{
		if (point != EUnitPartType.PlayerAnim_Pen)
		{
			return point == EUnitPartType.HandPosition;
		}
		return true;
	}

	private void ReturnToOriginalPose()
	{
		if (IsMountedToHolder() && MonoSingletonT<NetManager>.Instance != null)
		{
			if (returnMount.SourceDrawerUID != 0L && base.owner.GetData<RoleData>().NetData.MountingPointNet.SourceDrawerUID != returnMount.SourceDrawerUID)
			{
				base.owner.ClearMountingPos(resetScale: true);
			}
			else
			{
				base.owner.SetMountingPoint(returnMount);
			}
		}
		StudentItemComponent component = base.owner.GetComponent<StudentItemComponent>();
		if (component != null && component.holder == holder)
		{
			component.holder = null;
		}
		ClearHoldingState();
	}

	private void SetAnimation(bool value)
	{
		if (holder != null && holder.UID == holderUID && !string.IsNullOrEmpty(animationParameter))
		{
			AnimationComponent component = holder.GetComponent<AnimationComponent>();
			if (value && animationParameter == "PlayPen" && holderAnimator != null && !holderAnimator.GetBool("PlayPen"))
			{
				component?.PlayAnimSync("PlayPenVariant", ESyncAnimType.Float, UnityEngine.Random.Range(0, 2).ToString());
			}
			component?.PlayAnimSync(animationParameter, ESyncAnimType.Bool, value.ToString());
		}
	}

	private void SetPlayerWriting(bool value)
	{
		if (playerWriting != value && holder != null && holder.UID == holderUID && holder.isLocalPlayer && !(animationParameter != "PlayPen") && (!value || (!returning && !holder.IsDead && holder.IsSitting && usingPenMount && IsMountedToHolder())))
		{
			playerWriting = value;
			holder.GetComponent<AnimationComponent>()?.PlayAnimSync("Write", ESyncAnimType.Bool, value.ToString());
		}
	}

	private void ClearHoldingState()
	{
		HoldVersion++;
		holder = null;
		holderUID = 0uL;
		holderAnimator = null;
		animationParameter = null;
		returning = false;
		playerWriting = false;
		usingPenMount = false;
		heldWorldScale = Vector3.zero;
		returnWaitTime = 0f;
	}

	private static bool IsPenAnimationActive(Animator animator)
	{
		int layerIndex = animator.GetLayerIndex("SitAction");
		if (layerIndex < 0)
		{
			return false;
		}
		AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(layerIndex);
		if (currentAnimatorStateInfo.IsName("SitAction.Write") || currentAnimatorStateInfo.IsName("SitAction.PlayPen"))
		{
			return true;
		}
		if (!animator.IsInTransition(layerIndex))
		{
			return false;
		}
		AnimatorStateInfo nextAnimatorStateInfo = animator.GetNextAnimatorStateInfo(layerIndex);
		if (!nextAnimatorStateInfo.IsName("SitAction.Write"))
		{
			return nextAnimatorStateInfo.IsName("SitAction.PlayPen");
		}
		return true;
	}

	public void OnItemBeHeld(Unit user)
	{
		if (!BeginHolding(user, "PlayPen"))
		{
			user.GetComponent<StudentItemUseComponent>()?.ClearHandItem(backItem: false, stopUseAction: false);
			base.owner.GetComponent<StudentItemComponent>().holder = null;
		}
	}

	public void OnStopHeld(Unit user)
	{
		EndHolding(user, HoldVersion);
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		OnItemStartUse(user, useType);
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
		if (user == holder)
		{
			SetPlayerWriting(value: false);
		}
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
		if (user == holder && useType == EStudentItemUseType.Type1)
		{
			SetPlayerWriting(value: true);
		}
	}
}
