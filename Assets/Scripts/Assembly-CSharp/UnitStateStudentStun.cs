public class UnitStateStudentStun : FSMStateBase<Unit>
{
	private float stunTime;

	public Unit chairUnit;

	private int lastStateID;

	private bool stunFinished;

	private bool isRecovery;

	public override int Priority => 40;

	public UnitStateStudentStun(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"{base.owner.UID}被眩晕");
		}
		stunTime = StudentNumBalanceConfig.GetTeacherAttackStunDuration();
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Stun", ESyncAnimType.Bool, "true");
		if (iFromStateID != base.StateID)
		{
			lastStateID = iFromStateID;
		}
		base.owner.GetComponent<InputComponent>()?.ForceStopMove();
		stunFinished = false;
		base.owner.GetComponent<StudentNPCComponent>()?.StopNPCAction(stopSitting: false);
		isRecovery = false;
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("Stun", ESyncAnimType.Bool, "false");
		stunFinished = false;
		if (isRecovery)
		{
			base.owner.GetComponent<StudentNPCComponent>()?.StartNPCAction();
		}
	}

	public override void Update(float dt)
	{
		base.Update(dt);
		if (!(stunTime > 0f))
		{
			return;
		}
		stunTime -= dt;
		if (!(stunTime <= 0f))
		{
			return;
		}
		stunFinished = true;
		isRecovery = true;
		if (lastStateID == 100 && base.owner.lastSitUnit != null)
		{
			if (base.owner.isLocal && !base.owner.ReSetToChair(base.owner.lastSitUnit))
			{
				base.owner.ChangeState(EUnitFsmStateType.PlayerIdle);
			}
		}
		else if (base.owner.currentSitUnit != null)
		{
			base.owner.ChangeState(EUnitFsmStateType.StudentSit);
		}
		else
		{
			base.owner.ChangeState(EUnitFsmStateType.PlayerIdle);
		}
	}

	public override bool CanChange(int iToStateID)
	{
		if (!base.owner.isLocal)
		{
			return true;
		}
		return stunFinished;
	}
}
