using UnityEngine;

public class UnitStateStudentBeWatched : FSMStateBase<Unit>
{
	public Unit teacherUnit;

	public override int Priority => 20;

	public UnitStateStudentBeWatched(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(param.uintVal1);
		if (unitByUID == null)
		{
			Debug.LogError("TeacherNull");
			return;
		}
		teacherUnit = unitByUID;
		Debug.LogError("学生被凝视状态");
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		if (!teacherUnit.isLocal)
		{
			teacherUnit.returnView = false;
			teacherUnit = null;
		}
	}

	public override bool CanChange(int iToStateID)
	{
		if (!base.owner.isLocal)
		{
			return true;
		}
		return teacherUnit.returnView;
	}
}
