using UnityEngine;

public sealed class TeacherExhaustionComponent : UnitComponent
{
	private bool exhausted;

	private float nextPublish;

	private float expiresAt;

	private Transform head;

	private GameObject visual;

	public override void OnActive()
	{
		exhausted = false;
		nextPublish = 0f;
		expiresAt = 0f;
	}

	public override void OnUpdate(float dt)
	{
		bool flag = MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing && !base.owner.IsDead;
		if (base.owner.isLocalPlayer)
		{
			SkillComponent component = base.owner.GetComponent<SkillComponent>();
			bool flag2 = flag && component != null && !component.DebugInfiniteEnergy && component.currentSkillEnergy <= 0f;
			if (flag2 != exhausted || (flag2 && Time.time >= nextPublish))
			{
				Apply(flag2);
				nextPublish = Time.time + 2f;
				TeacherExhaustionRequest_C2S teacherExhaustionRequest_C2S = new TeacherExhaustionRequest_C2S
				{
					exhausted = flag2
				};
				if (NetRuntime.IsServer)
				{
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherExhaustion(null, teacherExhaustionRequest_C2S);
				}
				else if (NetRuntime.IsConnected)
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(teacherExhaustionRequest_C2S);
				}
			}
		}
		else if (exhausted && (!flag || Time.time >= expiresAt))
		{
			Apply(value: false);
		}
		RefreshVisual();
	}

	public void Apply(bool value)
	{
		exhausted = value;
		expiresAt = Time.time + 5f;
		RefreshVisual();
	}

	private void RefreshVisual()
	{
		if (exhausted && head != null)
		{
			if (visual == null && ConfigManager.TeacherSetting.exhaustionEffectPrefab != null)
			{
				visual = Object.Instantiate(ConfigManager.TeacherSetting.exhaustionEffectPrefab, base.owner.transform);
				OnLateUpdate(0f);
			}
		}
		else
		{
			ClearVisual();
		}
	}

	public override void OnLateUpdate(float dt)
	{
		if (!(visual == null) && !(head == null))
		{
			visual.transform.position = head.position;
			visual.transform.rotation = Quaternion.identity;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		head = base.owner.GetPartRoot(EUnitPartType.HeadEffect);
		RefreshVisual();
		OnLateUpdate(0f);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearVisual();
		head = null;
	}

	private void ClearVisual()
	{
		if (visual != null)
		{
			Object.Destroy(visual);
		}
		visual = null;
	}

	public override void OnResetData()
	{
		if (exhausted && base.owner.isLocalPlayer && NetRuntime.IsConnected)
		{
			TeacherExhaustionRequest_C2S teacherExhaustionRequest_C2S = new TeacherExhaustionRequest_C2S
			{
				exhausted = false
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnTeacherExhaustion(null, teacherExhaustionRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(teacherExhaustionRequest_C2S);
			}
		}
		Apply(value: false);
		nextPublish = 0f;
	}

	public override void OnPassive()
	{
		exhausted = false;
		ClearVisual();
		head = null;
	}

	public override void OnRecycle()
	{
		OnPassive();
		base.owner = null;
	}
}
