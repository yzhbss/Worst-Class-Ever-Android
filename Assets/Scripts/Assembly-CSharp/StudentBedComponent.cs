using UnityEngine;

public class StudentBedComponent : UnitComponent
{
	private const float FixedLieDirection = -1f;

	private bool applying;

	private int lastPostureInputFrame = -1;

	private float requestCooldown;

	private bool restoreBedPresentation;

	private CapsuleCollider bodyHitbox;

	private int defaultHitboxDirection;

	private CapsuleCollider mainCapsule;

	private Vector3 standingCenter;

	private float standingHeight;

	private int standingDirection;

	private bool bedCapsuleApplied;

	public BedComponent Bed { get; private set; }

	public BedPhase Phase { get; private set; }

	public bool BlocksItems
	{
		get
		{
			if (Bed != null)
			{
				return Phase != BedPhase.HalfLying;
			}
			return false;
		}
	}

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (!restoreBedPresentation || Bed == null)
			{
				return requestCooldown > 0f;
			}
			return true;
		}
	}

	public override void OnActive()
	{
		Bed = null;
		Phase = BedPhase.None;
		applying = false;
		lastPostureInputFrame = -1;
		requestCooldown = 0f;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		RestoreMainCapsule();
		mainCapsule = obj.GetComponent<CapsuleCollider>();
		if (mainCapsule != null)
		{
			standingCenter = mainCapsule.center;
			standingHeight = mainCapsule.height;
			standingDirection = mainCapsule.direction;
		}
		RestoreBodyHitbox();
		bodyHitbox = obj.GetPart(EUnitPartType.HitBox_Body)?.GetComponent<CapsuleCollider>();
		if (bodyHitbox != null)
		{
			defaultHitboxDirection = bodyHitbox.direction;
			if (Bed != null)
			{
				SetBedHitbox();
			}
		}
		restoreBedPresentation = true;
	}

	internal bool ApplyBedCapsule()
	{
		if (Bed == null || mainCapsule == null)
		{
			return false;
		}
		if (Phase == BedPhase.Leaving)
		{
			return bedCapsuleApplied;
		}
		bool flag = Phase == BedPhase.FullyLying;
		mainCapsule.direction = ((!flag) ? 1 : 2);
		mainCapsule.height = standingHeight * (flag ? 0.8f : 0.5f);
		mainCapsule.center = standingCenter + standingHeight * (flag ? new Vector3(0f, 0f, 0.5f) : new Vector3(0f, 0.1f, -0.1f));
		bedCapsuleApplied = true;
		return true;
	}

	private void RestoreMainCapsule()
	{
		if (bedCapsuleApplied && mainCapsule != null)
		{
			mainCapsule.direction = standingDirection;
			mainCapsule.height = standingHeight;
			mainCapsule.center = standingCenter;
		}
		bedCapsuleApplied = false;
	}

	private void SetBedHitbox()
	{
		if (bodyHitbox != null)
		{
			bodyHitbox.direction = 1;
		}
	}

	private void RestoreBodyHitbox()
	{
		if (bodyHitbox != null)
		{
			bodyHitbox.direction = defaultHitboxDirection;
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		RestoreMainCapsule();
		mainCapsule = null;
		RestoreBodyHitbox();
		bodyHitbox = null;
	}

	public void Request(BedComponent bed, BedAction action)
	{
		if (bed != null && base.owner.isLocalPlayer && (action == BedAction.Leave || !(requestCooldown > 0f)))
		{
			requestCooldown = 0.15f;
			BedRequest_C2S bedRequest_C2S = new BedRequest_C2S
			{
				bedUID = bed.owner.UID,
				playerUID = base.owner.UID,
				action = action,
				expectedVersion = bed.Version
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBedRequest(null, bedRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(bedRequest_C2S);
			}
		}
	}

	public void ApplyBed(BedComponent bed, BedPhase phase)
	{
		if (bed != null && bed.Ready && !(base.owner.transform == null))
		{
			bool flag = Bed != bed || !base.owner.IsOnBed;
			bool flag2 = Phase != phase;
			bool flag3 = Phase == BedPhase.FullyLying != (phase == BedPhase.FullyLying);
			if (flag3 && !flag)
			{
				base.owner.GetComponent<CameraComponent>()?.BeginBedViewTransition(phase == BedPhase.FullyLying);
			}
			if (flag | flag3)
			{
				base.owner.GetComponent<AnimationComponent>()?.PlayAnim("LieDir", ESyncAnimType.Float, (-1f).ToString());
			}
			Bed = bed;
			Phase = phase;
			ApplyBedCapsule();
			SetBedHitbox();
			ApplyPostureAnimation(bed.Config, phase);
			if (BlocksItems)
			{
				base.owner.GetComponent<StudentItemUseComponent>()?.SuspendForBed();
				base.owner.GetComponent<MouthItemUseComponent>()?.StopUseItem();
			}
			if (flag)
			{
				applying = true;
				base.owner.GetComponent<FsmComponent>()?.ForceRestoreState(107);
				applying = false;
			}
			if ((flag | flag2) && phase != BedPhase.Leaving)
			{
				Transform posturePoint = bed.Config.GetPosturePoint(phase);
				Vector3 eulerAngles = Quaternion.LookRotation(posturePoint.forward).eulerAngles;
				base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(posturePoint.position, eulerAngles);
				base.owner.SetPosition(posturePoint.position);
				base.owner.SetRotation(eulerAngles);
			}
			if (flag | flag3)
			{
				base.owner.GetComponent<CameraComponent>()?.ResetCameraRotation(phase == BedPhase.FullyLying);
			}
			requestCooldown = 0f;
			base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
			base.owner.GetComponent<CameraComponent>()?.ClampBedView();
		}
	}

	public void ClearBed(BedComponent bed, bool normalExit, Vector3 exitPosition)
	{
		if (Bed != bed)
		{
			return;
		}
		RestoreMainCapsule();
		RestoreBodyHitbox();
		CameraComponent component = base.owner.GetComponent<CameraComponent>();
		float num = component?.GetViewWorldYaw() ?? base.owner.transform.eulerAngles.y;
		if (Phase == BedPhase.FullyLying)
		{
			component?.ResetCameraRotation();
		}
		ApplyPostureAnimation(bed.Config, BedPhase.None);
		Bed = null;
		Phase = BedPhase.None;
		if (base.owner.IsOnBed)
		{
			if (normalExit)
			{
				base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(exitPosition, new Vector3(0f, num, 0f));
				base.owner.SetPosition(exitPosition);
				base.owner.SetRotation(new Vector3(0f, num, 0f));
			}
			applying = true;
			base.owner.GetComponent<FsmComponent>()?.ForceRestoreState(0);
			applying = false;
			MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			base.owner.GetComponent<ForceComponent>()?.SetKinematic(mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L && mountingPointNet.IsKinematic);
			base.owner.GetComponent<CameraComponent>()?.AlignReleasedView(num);
		}
		base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
	}

	public void OnBedStateExit(int next)
	{
		if (!applying)
		{
			RestoreMainCapsule();
			RestoreBodyHitbox();
			BedComponent bed = Bed;
			if (Phase == BedPhase.FullyLying)
			{
				base.owner.GetComponent<CameraComponent>()?.ResetCameraRotation();
			}
			ApplyPostureAnimation(bed?.Config, BedPhase.None);
			Bed = null;
			Phase = BedPhase.None;
			if (next != 102)
			{
				base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: false);
			}
			if (NetRuntime.IsServer)
			{
				bed?.Release(base.owner.UID);
			}
		}
	}

	private void ApplyPostureAnimation(BedConfig config, BedPhase phase)
	{
		if (config == null)
		{
			return;
		}
		AnimationComponent component = base.owner.GetComponent<AnimationComponent>();
		if (component?.animator == null)
		{
			return;
		}
		AnimatorControllerParameter[] parameters = component.animator.parameters;
		foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
		{
			if (animatorControllerParameter.type == AnimatorControllerParameterType.Bool)
			{
				if (animatorControllerParameter.name == "InBed")
				{
					component.PlayAnim(animatorControllerParameter.name, ESyncAnimType.Bool, (phase == BedPhase.Entering || phase == BedPhase.HalfLying || phase == BedPhase.FullyLying).ToString());
				}
				else if (animatorControllerParameter.name == "InLie")
				{
					component.PlayAnim(animatorControllerParameter.name, ESyncAnimType.Bool, (phase == BedPhase.FullyLying).ToString());
				}
			}
		}
	}

	public bool HandleInput(eCmdType command, eClickType click)
	{
		if (Bed == null)
		{
			return false;
		}
		switch (command)
		{
		case eCmdType.Jump:
			if (click == eClickType.Down)
			{
				Request(Bed, BedAction.Leave);
			}
			return true;
		case eCmdType.Ctrl:
		case eCmdType.Crawl:
			if (click == eClickType.Down && lastPostureInputFrame != Time.frameCount)
			{
				lastPostureInputFrame = Time.frameCount;
				Request(Bed, BedAction.TogglePosture);
			}
			return true;
		default:
			return false;
		}
	}

	public override void OnUpdate(float dt)
	{
		if (restoreBedPresentation && Bed != null && !bedCapsuleApplied)
		{
			ApplyBedCapsule();
		}
		if (restoreBedPresentation && Bed != null && Bed.Ready && Bed.OccupantUID == base.owner.UID && base.owner.transform != null && base.owner.GetComponent<AnimationComponent>()?.animator != null)
		{
			ApplyPostureAnimation(Bed.Config, Phase);
			base.owner.GetComponent<AnimationComponent>().PlayAnim("LieDir", ESyncAnimType.Float, (-1f).ToString());
			if (Phase != BedPhase.None && Phase != BedPhase.Leaving)
			{
				Transform posturePoint = Bed.Config.GetPosturePoint(Phase);
				Vector3 eulerAngles = Quaternion.LookRotation(posturePoint.forward).eulerAngles;
				SyncTransformComponet component = base.owner.GetComponent<SyncTransformComponet>();
				if (component != null)
				{
					component.ApplySnapshotImmediately(posturePoint.position, eulerAngles);
				}
				else
				{
					base.owner.SetPosition(posturePoint.position);
					base.owner.SetRotation(eulerAngles);
				}
			}
			base.owner.GetComponent<CameraComponent>()?.RefreshCameraPos();
			base.owner.GetComponent<CameraComponent>()?.ClampBedView();
			restoreBedPresentation = false;
		}
		requestCooldown = Mathf.Max(0f, requestCooldown - dt);
	}

	public override void OnResetData()
	{
		OnBedStateExit(0);
	}

	public override void OnPassive()
	{
		RestoreMainCapsule();
		RestoreBodyHitbox();
		restoreBedPresentation = false;
		BedComponent bed = Bed;
		if (NetRuntime.IsServer)
		{
			bed?.Release(base.owner.UID);
			BedManager.ReleaseReservation(base.owner.UID);
		}
		Bed = null;
		Phase = BedPhase.None;
	}
}
