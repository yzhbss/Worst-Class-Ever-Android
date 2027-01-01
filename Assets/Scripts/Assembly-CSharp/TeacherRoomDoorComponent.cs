using UnityEngine;

public class TeacherRoomDoorComponent : UnitComponent
{
	public const float OPEN_ANGLE_L = -93f;

	public const float OPEN_ANGLE_R = 93f;

	public Transform door_l;

	public Transform door_r;

	public bool isOpenState;

	private bool moving;

	public Vector3 targetangle_L;

	public Vector3 targetangle_R;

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
		door_l = obj.GetPart(EUnitPartType.Part1);
		door_r = obj.GetPart(EUnitPartType.Part2);
		OnClassroomStateChanged(MonoSingletonT<ClassroomManager>.Instance.curState);
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		moving = true;
		isOpenState = state == EClassroomState.Classing || state == EClassroomState.ClassFinish;
		if (isOpenState)
		{
			targetangle_L = new Vector3(0f, -93f, 0f);
			targetangle_R = new Vector3(0f, 93f, 0f);
		}
		else
		{
			targetangle_L = Vector3.zero;
			targetangle_R = Vector3.zero;
		}
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		moving = false;
		if (door_l != null)
		{
			Vector3 localEulerAngles = door_l.localEulerAngles;
			localEulerAngles.y = Mathf.MoveTowardsAngle(localEulerAngles.y, targetangle_L.y, iDt * 180f);
			door_l.localEulerAngles = localEulerAngles;
			moving = Mathf.Abs(Mathf.DeltaAngle(localEulerAngles.y, targetangle_L.y)) > 0.0001f;
		}
		if (door_r != null)
		{
			Vector3 localEulerAngles2 = Vector3.MoveTowards(door_r.localEulerAngles, targetangle_R, iDt * 180f);
			door_r.localEulerAngles = localEulerAngles2;
			moving |= !localEulerAngles2.Equals(targetangle_R);
		}
	}
}
