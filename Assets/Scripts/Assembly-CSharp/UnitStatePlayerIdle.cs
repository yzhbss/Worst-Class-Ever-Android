using System.Collections.Generic;
using UnityEngine;

public class UnitStatePlayerIdle : FSMStateBase<Unit>
{
	private bool startCount;

	private float countTime;

	private float randomStayTime;

	private List<string> randomIdleList = new List<string> { "Idle2", "Idle3", "Idle4", "Idle5" };

	public UnitStatePlayerIdle(int iStateID)
		: base(iStateID)
	{
	}

	public override void OnActive(int iFromStateID, FSMChangeStateParam param)
	{
		base.OnActive(iFromStateID, param);
		if (param.boolVal1 && IsFinite(param.vec3Val1))
		{
			base.owner.SetPosition(param.vec3Val1);
		}
		if (base.owner != null)
		{
			InputComponent component = base.owner.GetComponent<InputComponent>();
			if (component != null && component.character != null)
			{
				component.SetMovementDirection(Vector3.zero);
			}
		}
		if (base.owner.isOtherPlayer)
		{
			ForceComponent component2 = base.owner.GetComponent<ForceComponent>();
			if (component2 != null)
			{
				_ = component2.rigidBody != null;
			}
		}
	}

	public override void OnExit(int iToStateID)
	{
		base.OnExit(iToStateID);
		startCount = false;
		countTime = 0f;
	}

	public void SetRandomStayTime()
	{
		randomStayTime = Random.Range(3f, 10f);
	}

	private static bool IsFinite(Vector3 value)
	{
		if (!float.IsNaN(value.x) && !float.IsNaN(value.y) && !float.IsNaN(value.z) && !float.IsInfinity(value.x) && !float.IsInfinity(value.y))
		{
			return !float.IsInfinity(value.z);
		}
		return false;
	}

	public override void Update(float dt)
	{
		countTime += dt;
		if (countTime >= randomStayTime)
		{
			countTime = 0f;
			PlayRandomIdleAnim();
			SetRandomStayTime();
		}
	}

	public void PlayRandomIdleAnim()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			_ = base.owner.isPlayer;
		}
	}
}
