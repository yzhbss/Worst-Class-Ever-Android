using UnityEngine;

public class ClassroomDoorComponent : UnitComponent
{
	public const float OPEN_ANGLE = 90f;

	public bool isOpenState;

	public Vector3 targetRot;

	private bool moving;

	internal override bool ShouldRunFixedUpdate => moving;

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
	}

	public override void OnPassive()
	{
		base.OnPassive();
		MsgCenter.UnRegister(301, this);
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		isOpenState = false;
		targetRot = Vector3.zero;
		moving = true;
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!(base.owner.transform == null))
		{
			Vector3 localEulerAngles = Vector3.MoveTowards(base.owner.transform.localEulerAngles, targetRot, iDt * 180f);
			base.owner.transform.localEulerAngles = localEulerAngles;
			moving = !localEulerAngles.Equals(targetRot);
		}
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		moving = true;
		isOpenState = state != EClassroomState.BeforeClass;
		if (isOpenState)
		{
			targetRot = new Vector3(0f, 90f, 0f);
		}
		else
		{
			targetRot = Vector3.zero;
		}
	}
}
