using UnityEngine;

public sealed class StudentNPCBehaviorContext
{
	private readonly float originalAnimationSpeed;

	public StudentNPCComponent NPC { get; }

	public Unit Owner { get; }

	public StudentNPCBehaviorDefinition Definition { get; }

	public float Duration { get; }

	public AnimationComponent Animation { get; }

	public Transform HeadTransform => Owner?.GetPartRoot(EUnitPartType.HeadPosition);

	public Vector3 DefaultHeadLocalEulerAngles
	{
		get
		{
			if (NPC != null)
			{
				return NPC.DefaultHeadLocalEulerAngles;
			}
			return Vector3.zero;
		}
	}

	public StudentNPCBehaviorContext(StudentNPCComponent npc, StudentNPCBehaviorDefinition definition, float duration)
	{
		NPC = npc;
		Owner = npc?.owner;
		Definition = definition;
		Duration = Mathf.Max(0f, duration);
		Animation = Owner?.GetComponent<AnimationComponent>();
		originalAnimationSpeed = ((Animation == null || Animation.GetAnimSpeed() <= 0f) ? 1f : Animation.GetAnimSpeed());
	}

	public Unit GetTeacherTarget(float maxAngle = 110f)
	{
		Unit unit = NPC?.FindNearbyTeacher(maxAngle);
		if (unit != null)
		{
			return unit;
		}
		StudentNPCComponent nPC = NPC;
		if (nPC != null && nPC.UsesDormitoryBehavior)
		{
			return NPC.FindVisibleDormitoryTeacher(maxAngle);
		}
		if (MonoSingletonT<UnitManager>.Instance?.unitsDict == null)
		{
			return null;
		}
		foreach (Unit npcTeacher in MonoSingletonT<UnitManager>.Instance.NpcTeachers)
		{
			if (npcTeacher != null && npcTeacher.IsTeacher && npcTeacher.transform != null)
			{
				return npcTeacher;
			}
		}
		return null;
	}

	public Transform GetBlackBoardTarget()
	{
		if (MonoSingletonT<UnitManager>.Instance?.unitsDict == null)
		{
			return null;
		}
		foreach (Unit npcBlackboard in MonoSingletonT<UnitManager>.Instance.NpcBlackboards)
		{
			if (npcBlackboard != null && npcBlackboard.UnitSubType == EUnitSubType.BlackBoard && npcBlackboard.transform != null)
			{
				return npcBlackboard.GetPartRoot(EUnitPartType.Part1) ?? npcBlackboard.transform;
			}
		}
		return null;
	}

	public void PlayBool(string parameter, bool value)
	{
		if (Animation != null && !string.IsNullOrWhiteSpace(parameter))
		{
			Animation.PlayAnimSync(parameter, ESyncAnimType.Bool, value.ToString());
		}
	}

	public void PlayTrigger(string parameter)
	{
		if (Animation != null && !string.IsNullOrWhiteSpace(parameter))
		{
			Animation.PlayAnimSync(parameter);
		}
	}

	public void SetAnimationSpeed(float speed)
	{
		if (Animation != null && !(speed <= 0f))
		{
			Animation.SetAnimSpeed(speed, sync: true);
		}
	}

	public void RestoreAnimationSpeed()
	{
		if (Animation != null)
		{
			Animation.SetAnimSpeed(originalAnimationSpeed, sync: true);
		}
	}

	public void RequestHeadReset()
	{
		RequestHeadReset(180f);
	}

	public void RequestHeadReset(float speed)
	{
		NPC?.RequestHeadReset(speed);
	}

	public void CancelHeadReset()
	{
		NPC?.CancelHeadReset();
	}

	public void SetHeadLocalEulerAngles(Vector3 eulerAngles)
	{
		NPC?.SetHeadLocalEulerAngles(eulerAngles);
	}

	public Vector3 ClampHeadLocalEulerAngles(Vector3 eulerAngles)
	{
		if (NPC != null)
		{
			return NPC.ClampHeadLocalEulerAngles(eulerAngles);
		}
		return eulerAngles;
	}

	public void MoveHeadToLocalEulerAngles(Vector3 targetEulerAngles, float speed, float deltaTime)
	{
		NPC?.MoveHeadToLocalEulerAngles(targetEulerAngles, speed, deltaTime);
	}

	public void NotifyHeadRotationChanged()
	{
		NPC?.NotifyHeadRotationChanged();
	}

	public bool RotateHeadTowards(Vector3 targetPosition, float speed, float maxAngle, float deltaTime)
	{
		if (NPC != null)
		{
			return NPC.RotateHeadTowards(targetPosition, speed, maxAngle, deltaTime);
		}
		return false;
	}

	public bool IsHeadTargetWithinAngle(Vector3 targetPosition, float maxAngle)
	{
		if (NPC != null)
		{
			return NPC.IsHeadTargetWithinAngle(targetPosition, maxAngle);
		}
		return false;
	}

	public void CompleteCurrentBehavior()
	{
		NPC?.CompleteCurrentBehavior();
	}
}
