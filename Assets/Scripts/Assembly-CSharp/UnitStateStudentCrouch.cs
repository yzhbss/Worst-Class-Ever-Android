public class UnitStateStudentCrouch : FSMStateBase<Unit>
{
	private InputComponent inputComp;

	private LocomotionComponent motionComp;

	private AnimationComponent animComp;

	public UnitStateStudentCrouch(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		inputComp = base.owner.GetComponent<InputComponent>();
		motionComp = base.owner.GetComponent<LocomotionComponent>();
		animComp = base.owner.GetComponent<AnimationComponent>();
		animComp?.PlayAnim("IsCrouching", ESyncAnimType.Bool, true.ToString());
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		animComp?.PlayAnim("IsCrouching", ESyncAnimType.Bool, false.ToString());
	}
}
