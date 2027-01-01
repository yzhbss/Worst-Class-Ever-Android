public class UnitStateStudentBed : FSMStateBase<Unit>
{
	public override int Priority => 10;

	public UnitStateStudentBed(int id)
		: base(id)
	{
	}

	public override void OnActive(int from, FSMChangeStateParam param)
	{
		base.OnActive(from, param);
		base.owner.GetComponent<InputComponent>()?.ForceStopMove();
		base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: true);
	}

	public override bool CanChange(int to)
	{
		if (to != 0)
		{
			return to != 1;
		}
		return false;
	}

	public override void OnExit(int to)
	{
		base.OnExit(to);
		base.owner.GetComponent<StudentBedComponent>()?.OnBedStateExit(to);
	}
}
