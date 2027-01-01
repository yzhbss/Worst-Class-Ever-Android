using UnityEngine;

public class UnitStateTeacherWatch : FSMStateBase<Unit>
{
	public override int Priority => 20;

	public UnitStateTeacherWatch(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		Debug.LogError("老师凝视状态");
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(param.uintVal1);
		if (unitByUID != null)
		{
			Transform partRoot = unitByUID.GetPartRoot(EUnitPartType.Part3);
			Transform partRoot2 = unitByUID.GetPartRoot(EUnitPartType.HeadPosition);
			if (!(partRoot == null) && !(partRoot2 == null))
			{
				base.owner.GetComponent<CameraComponent>()?.ChangeToWatchView(partRoot, partRoot2);
			}
		}
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		if (base.owner.isLocal)
		{
			base.owner.returnView = false;
		}
	}

	public override bool CanChange(int iToStateID)
	{
		if (!base.owner.isLocal)
		{
			return true;
		}
		return base.owner.returnView;
	}
}
