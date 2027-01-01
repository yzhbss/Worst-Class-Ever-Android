public class UnitStateStudentExercise : FSMStateBase<Unit>
{
	public override int Priority => 10;

	public UnitStateStudentExercise(int stateID)
		: base(stateID)
	{
	}

	public override void OnActive(int from, FSMChangeStateParam param)
	{
		base.OnActive(from, param);
		base.owner.GetComponent<InputComponent>()?.ForceStopMove();
		base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: true);
		base.owner.GetComponent<AnimationComponent>()?.PlayAnim("IsMoving", ESyncAnimType.Bool, "false");
	}

	public override bool CanChange(int to)
	{
		if (to != 0 && to != 1 && to != 104 && to != 100)
		{
			return to != 107;
		}
		return false;
	}

	public override void OnExit(int to)
	{
		base.OnExit(to);
		base.owner.GetComponent<StudentSportsComponent>()?.OnExerciseExit(to);
	}
}
