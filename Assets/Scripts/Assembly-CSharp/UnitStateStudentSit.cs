using UnityEngine;

public class UnitStateStudentSit : FSMStateBase<Unit>
{
	public Unit chairUnit;

	private InputComponent inputComp;

	private LocomotionComponent motionComp;

	private AnimationComponent animComp;

	public override int Priority => 10;

	public UnitStateStudentSit(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, new object[] { iFromStateID, param });
		base.OnActive(iFromStateID, param);
		if (base.owner.transform == null)
		{
			return;
		}
		CameraComponent component = base.owner.GetComponent<CameraComponent>();
		animComp = base.owner.GetComponent<AnimationComponent>();
		ulong uintVal = param.uintVal1;
		chairUnit = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uintVal);
		if (uintVal != 0L && chairUnit != null)
		{
			ChairComponent component2 = chairUnit.GetComponent<ChairComponent>();
			bool flag = component2 is ComputerChairComponent;
			bool flag2 = component2?.config != null && component2.config.useArtSitPose;
			bool flag3 = component2 is ToiletComponent || (!flag && !flag2 && component2?.config != null && component2.config.useNoDeskSitPose);
			animComp?.PlayAnim("IsArtSeat", ESyncAnimType.Bool, flag2.ToString());
			animComp?.PlayAnim("IsComputer", ESyncAnimType.Bool, flag.ToString());
			animComp?.PlayAnim("IsToilet", ESyncAnimType.Bool, flag3.ToString());
			if (base.owner.UnitSubType == EUnitSubType.Student_NPC)
			{
				Vector3 position = (param.boolVal1 ? param.vec3Val1 : ((component2?.sitPosTrans != null) ? component2.sitPosTrans.position : chairUnit.Position));
				Vector3 eulerAngles = Quaternion.LookRotation((component2?.sitPosTrans != null) ? component2.sitPosTrans.forward : base.owner.transform.forward).eulerAngles;
				base.owner.GetComponent<SyncTransformComponet>().ApplyTransformImmediately(position, eulerAngles);
			}
			else
			{
				Vector3 position2 = component2.sitPosTrans.position;
				if (base.owner.isPlayer)
				{
					base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(position2, base.owner.Rotation);
				}
				base.owner.SetPosition(position2);
				if (base.owner.isLocalPlayer)
				{
					base.owner.transform.forward = component2.sitPosTrans.forward;
				}
			}
		}
		inputComp = base.owner.GetComponent<InputComponent>();
		motionComp = base.owner.GetComponent<LocomotionComponent>();
		animComp?.PlayAnim("IsSitting", ESyncAnimType.Bool, true.ToString());
		base.owner.exitSit = false;
		base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: true);
		if ((bool)base.owner.gameObject)
		{
			base.owner.SetModelAndPlayerLayer(LayerMask.NameToLayer("IgnoreChairCollision"));
		}
		base.owner.currentSitUnit = chairUnit;
		animComp?.RestoreSeatedHoldAnim();
		component?.ChangeCameraPos(isStand: false);
		if (base.owner.isLocalPlayer)
		{
			component?.ResetCameraRotation();
		}
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, new object[] { iFromStateID, param }, null);}

	public override void OnExit(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PrefixByMethod("OnExit", this, new object[] { iToStateID });
		CameraComponent component = base.owner.GetComponent<CameraComponent>();
		float num = ((base.owner.isLocalPlayer && component != null) ? component.GetViewWorldYaw() : 0f);
		base.OnExit(iToStateID);
		if (base.owner.isLocal)
		{
			base.owner.GetComponent<StudentItemUseComponent>()?.OnLeaveSeat();
		}
		animComp?.PlayAnim("IsSitting", ESyncAnimType.Bool, false.ToString());
		animComp?.PlayAnim("IsArtSeat", ESyncAnimType.Bool, "false");
		animComp?.PlayAnim("ArtPen", ESyncAnimType.Int, "0");
		animComp?.PlayAnim("IsComputer", ESyncAnimType.Bool, false.ToString());
		animComp?.PlayAnim("IsToilet", ESyncAnimType.Bool, false.ToString());
		base.owner.exitSit = false;
		if (iToStateID != 102)
		{
			MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
			bool flag = base.owner.UnitSubType == EUnitSubType.Student_NPC && mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0;
			bool flag2 = base.owner.isPlayer && !base.owner.isLocalPlayer;
			base.owner.GetComponent<ForceComponent>()?.SetKinematic(flag2 || (flag && mountingPointNet.IsKinematic));
			base.owner.GetComponent<AnimationComponent>()?.ClearAllStudentSitAnim();
			component?.ChangeCameraPos(isStand: true);
			if (base.owner.isLocalPlayer && component != null)
			{
				base.owner.SetRotation(new Vector3(0f, num, 0f));
				component.AlignReleasedView(num);
			}
			if (iToStateID == 0 || iToStateID == 1)
			{
				base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(base.owner.Position, base.owner.Rotation);
			}
		}
		if (base.owner.isLocal)
		{
			ChairComponent chairComponent = chairUnit?.GetComponent<ChairComponent>();
			if (chairComponent != null && (chairComponent.sitter == null || chairComponent.sitter == base.owner))
			{
				chairComponent.UnitStand();
			}
		}
		if ((bool)base.owner.gameObject)
		{
			base.owner.SetModelAndPlayerLayer(LayerMask.NameToLayer("Player"));
		}
	
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PostfixByMethod("OnExit", this, new object[] { iToStateID }, null);}

	public override bool CanChange(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("CanChange")) PortDllVm.PrefixByMethod("CanChange", this, new object[] { iToStateID });
		if (!base.owner.isLocal)
		{
			return true;
		}
		return base.owner.exitSit;
	}
}
