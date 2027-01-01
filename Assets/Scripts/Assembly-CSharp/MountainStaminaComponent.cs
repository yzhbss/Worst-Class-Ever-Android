using UnityEngine;

public sealed class MountainStaminaComponent : UnitComponent
{
	private PlayerAttributesData attributes;

	private SkillComponent teacherSkill;

	private InputComponent input;

	private float recoverableTeacherEnergy;

	public float Current
	{
		get
		{
			if (teacherSkill == null)
			{
				return attributes.currentStamina;
			}
			return teacherSkill.currentSkillEnergy;
		}
	}

	public float Maximum
	{
		get
		{
			if (teacherSkill == null)
			{
				return attributes.maxStamina;
			}
			return ConfigManager.TeacherSetting.maxSkillEnergy;
		}
	}

	public bool HasGripCost
	{
		get
		{
			if (base.IsActive)
			{
				if (teacherSkill == null)
				{
					return Current < Maximum;
				}
				return recoverableTeacherEnergy > 0f;
			}
			return false;
		}
	}

	public bool CanGrip
	{
		get
		{
			if (base.IsActive && base.owner.isLocalPlayer && !base.owner.IsDead)
			{
				if (!(Current > 0f))
				{
					return teacherSkill?.DebugInfiniteEnergy ?? false;
				}
				return true;
			}
			return false;
		}
	}

	public override void OnActive()
	{
		base.OnActive();
		recoverableTeacherEnergy = 0f;
		attributes = base.owner.GetData<PlayerAttributesData>();
		teacherSkill = base.owner.GetComponent<SkillComponent>();
		input = base.owner.GetComponent<InputComponent>();
		ResetStudentStamina();
	}

	public bool SpendGrip(float deltaTime, bool moving)
	{
		if (!CanGrip)
		{
			return false;
		}
		MovementSetting movementSetting = ConfigManager.MovementSetting;
		float b = (moving ? movementSetting.climbMoveCostPerSecond : movementSetting.climbHangCostPerSecond);
		float num = Mathf.Max(0f, deltaTime) * Mathf.Max(0f, b);
		if (num > 0f)
		{
			if (teacherSkill == null)
			{
				SetStudentStamina(Current - num);
			}
			else if (!teacherSkill.DebugInfiniteEnergy)
			{
				recoverableTeacherEnergy += Mathf.Min(Current, num);
				teacherSkill.UseSkillEnergy(num);
			}
		}
		if (!(Current > 0f))
		{
			return teacherSkill?.DebugInfiniteEnergy ?? false;
		}
		return true;
	}

	public void RecoverOnGround(float deltaTime)
	{
		if (!base.IsActive || !base.owner.isLocalPlayer || base.owner.IsDead || !HasGripCost || input.IsActivelySprinting)
		{
			return;
		}
		float num = Mathf.Max(0f, deltaTime) * Mathf.Max(0f, ConfigManager.MovementSetting.climbGroundRecoveryPerSecond);
		if (!(num <= 0f))
		{
			if (teacherSkill != null)
			{
				teacherSkill.AddSkillEnergy(Mathf.Min(recoverableTeacherEnergy, num));
			}
			else
			{
				SetStudentStamina(Current + num);
			}
		}
	}

	public void OnTeacherEnergyRestored(float amount)
	{
		recoverableTeacherEnergy = Mathf.Max(0f, recoverableTeacherEnergy - Mathf.Max(0f, amount));
	}

	private void SetStudentStamina(float value)
	{
		attributes.currentStamina = Mathf.Clamp(value, 0f, attributes.maxStamina);
		MsgCenter.Broadcast(MsgID.OnSkillEnergyChanged);
	}

	private void ResetStudentStamina()
	{
		if (base.owner.IsStudent)
		{
			attributes.maxStamina = ConfigManager.TeacherSetting.maxSkillEnergy;
			attributes.currentStamina = attributes.maxStamina;
			if (base.owner.isLocalPlayer)
			{
				MsgCenter.Broadcast(MsgID.OnSkillEnergyChanged);
			}
		}
	}

	public override void OnResetData()
	{
		base.OnResetData();
		recoverableTeacherEnergy = 0f;
		ResetStudentStamina();
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		recoverableTeacherEnergy = 0f;
		attributes = null;
		teacherSkill = null;
		input = null;
		base.owner = null;
	}
}
