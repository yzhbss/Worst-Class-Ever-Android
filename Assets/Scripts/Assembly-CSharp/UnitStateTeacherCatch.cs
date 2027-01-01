using Mirror;
using UnityEngine;

public class UnitStateTeacherCatch : FSMStateBase<Unit>
{
	private InputComponent inputComp;

	private LocomotionComponent motionComp;

	private AnimationComponent animComp;

	private CatchComponent catchComp;

	public Unit catchedStudent;

	public float timeCount;

	public bool startCount;

	private bool preMove;

	public override int Priority => 50;

	public UnitStateTeacherCatch(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PrefixByMethod("OnActive", this, new object[] { iFromStateID, param });
		base.OnActive(iFromStateID, param);
		inputComp = base.owner.GetComponent<InputComponent>();
		motionComp = base.owner.GetComponent<LocomotionComponent>();
		animComp = base.owner.GetComponent<AnimationComponent>();
		catchComp = base.owner.GetComponent<CatchComponent>();
		animComp?.PlayAnim("Catching", ESyncAnimType.Bool, true.ToString());
		catchedStudent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(param.uintVal1);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnTeacherCatchStudent, argument0: true);
		}
		startCount = true;
		timeCount = ConfigManager.TeacherSetting.arrestLimitTime;
	
		if (PortDllVm.HasHookMethod("OnActive")) PortDllVm.PostfixByMethod("OnActive", this, new object[] { iFromStateID, param }, null);}

	public override void Update(float dt)
	{
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PrefixByMethod("Update", this, new object[] { dt });
		base.Update(dt);
		if (startCount)
		{
			timeCount -= dt;
			if (timeCount < 0f)
			{
				startCount = false;
				ExitCatch();
			}
		}
	
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PostfixByMethod("Update", this, new object[] { dt }, null);}

	public override void FixedUpdate(float dt)
	{
		if (PortDllVm.HasHookMethod("FixedUpdate")) PortDllVm.PrefixByMethod("FixedUpdate", this, new object[] { dt });
		base.Update(dt);
		if (inputComp != null && !(inputComp.character == null) && base.owner.isLocal && !(MonoSingletonT<SceneManager>.Instance.CameraCtr == null))
		{
			Vector3 vector = Vector3.zero;
			Vector3 inputDir = inputComp.inputDir;
			vector += Vector3.right * inputDir.x;
			vector += Vector3.forward * inputDir.z;
			if ((bool)inputComp.camera)
			{
				vector = base.owner.GetComponent<CameraComponent>()?.TransformInputToCameraSpace(vector) ?? vector.relativeTo(MonoSingletonT<SceneManager>.Instance.CameraCtr.MainCamera.transform);
			}
			inputComp.SetMovementDirection(vector);
			bool flag = inputComp.inputDir != Vector3.zero;
			if ((preMove && !flag) || (!preMove & flag))
			{
				animComp?.PlayAnimSync("IsMoving", ESyncAnimType.Bool, flag.ToString());
				preMove = flag;
			}
		}
	
		if (PortDllVm.HasHookMethod("FixedUpdate")) PortDllVm.PostfixByMethod("FixedUpdate", this, new object[] { dt }, null);}

	public void ExitCatch()
	{
		if (PortDllVm.HasHookMethod("ExitCatch")) PortDllVm.PrefixByMethod("ExitCatch", this, null);
		if (catchComp != null && catchComp.catchedUnitUID != 0L)
		{
			StudentReleaseMessageRequest_C2S studentReleaseMessageRequest_C2S = new StudentReleaseMessageRequest_C2S
			{
				teacherUID = base.owner.UID,
				studentUID = catchComp.catchedUnitUID,
				pillarUID = 0uL
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler().OnStudentReleaseMessageRequest(connectByPlayerUID, studentReleaseMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(studentReleaseMessageRequest_C2S);
			}
		}
	
		if (PortDllVm.HasHookMethod("ExitCatch")) PortDllVm.PostfixByMethod("ExitCatch", this, null, null);}

	public override void OnExit(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PrefixByMethod("OnExit", this, new object[] { iToStateID });
		base.OnExit(iToStateID);
		if (base.owner.isLocalPlayer)
		{
			MsgCenter.Broadcast(MsgID.OnTeacherCatchStudent, argument0: false);
		}
		timeCount = 0f;
		startCount = false;
		catchedStudent = null;
		animComp?.PlayAnim("Catching", ESyncAnimType.Bool, false.ToString());
	
		if (PortDllVm.HasHookMethod("OnExit")) PortDllVm.PostfixByMethod("OnExit", this, new object[] { iToStateID }, null);}

	public override bool CanChange(int iToStateID)
	{
		if (PortDllVm.HasHookMethod("CanChange")) PortDllVm.PrefixByMethod("CanChange", this, new object[] { iToStateID });
		if (!base.owner.isLocal)
		{
			return true;
		}
		return catchComp.catchedUnit == null;
	}
}
