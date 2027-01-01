using UnityEngine;

public sealed class StudentNPCBedSleepBehavior : StudentNPCBehaviorBase
{
	private float idleRemaining;

	private float glanceSize;

	private float glanceElapsed;

	private float turnDuration;

	private float firstHoldDuration;

	private float correctionDuration;

	private float holdDuration;

	private float holdAdjustmentAt;

	private float holdAdjustmentDuration;

	private float returnDuration;

	private Vector2 glanceOffset;

	private Vector2 firstOffset;

	private Vector2 heldOffset;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.BedSleep;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		glanceSize = Random.Range(0.8f, 1f);
		idleRemaining = Random.Range(0.4f, 1.4f);
		SetPosture(fullyLying: true);
	}

	public override void Update(float deltaTime)
	{
		Unit unit = base.Context?.Owner;
		if (unit == null || !unit.IsFullyLying || unit.IsStun || base.Context.HeadTransform == null)
		{
			return;
		}
		Vector2 zero = Vector2.zero;
		if (idleRemaining > 0f)
		{
			idleRemaining -= deltaTime;
			if (idleRemaining <= 0f)
			{
				BeginGlance();
			}
		}
		else
		{
			glanceElapsed += deltaTime;
			zero = GetGlanceOffset();
		}
		base.Context.NPC.SetLyingHeadRotation(CameraComponent.GetBedViewRotation(unit.Rotation.y, zero.x, zero.y));
	}

	private void BeginGlance()
	{
		glanceElapsed = 0f;
		float num = Random.Range(0.5f, 3f);
		turnDuration = Mathf.Min(Random.Range(0.1f, 0.26f), num * 0.28f);
		returnDuration = Mathf.Min(Random.Range(0.14f, 0.36f), num * 0.32f);
		float num2 = ((Random.value < 0.5f) ? (-1f) : 1f);
		glanceOffset = new Vector2(Random.Range(-15f, 28f), num2 * Random.Range(8f, 12f)) * glanceSize;
		if (Random.value < 0.55f && TryGetTeacherOffset(out var offset))
		{
			glanceOffset = offset;
		}
		firstHoldDuration = 0f;
		correctionDuration = 0f;
		firstOffset = glanceOffset * Random.Range(0.65f, 1.1f);
		if (Random.value < 0.55f)
		{
			firstHoldDuration = Mathf.Min(Random.Range(0.14f, 0.38f), num * 0.18f);
			correctionDuration = Mathf.Min(Random.Range(0.075f, 0.18f), num * 0.15f);
		}
		else
		{
			glanceOffset = firstOffset;
		}
		holdDuration = StudentNPCBehaviorBase.SampleSideLookHold();
		heldOffset = glanceOffset;
		holdAdjustmentDuration = 0f;
		if (Random.value < 0.65f)
		{
			holdAdjustmentAt = holdDuration * Random.Range(0.3f, 0.7f);
			holdAdjustmentDuration = Random.Range(0.12f, 0.3f);
			heldOffset += new Vector2(Random.Range(-3f, 3f), Random.Range(2f, 4f) * ((Random.value < 0.5f) ? (-1f) : 1f));
		}
	}

	private bool TryGetTeacherOffset(out Vector2 offset)
	{
		offset = default;
		Unit unit = base.Context.NPC.FindVisibleDormitoryTeacher();
		if (unit == null)
		{
			return false;
		}
		Vector3 vector = unit.GetPartRoot(EUnitPartType.HeadPosition)?.position ?? (unit.Position + Vector3.up);
		return CameraComponent.TryGetBedViewOffsets(base.Context.Owner.Rotation.y, vector - base.Context.HeadTransform.position, out offset);
	}

	private Vector2 GetGlanceOffset()
	{
		if (glanceElapsed < turnDuration)
		{
			return firstOffset * Mathf.SmoothStep(0f, 1f, glanceElapsed / turnDuration);
		}
		float num = glanceElapsed - turnDuration - firstHoldDuration;
		if (num < 0f)
		{
			return firstOffset;
		}
		if (num < correctionDuration)
		{
			return Vector2.Lerp(firstOffset, glanceOffset, Mathf.SmoothStep(0f, 1f, num / correctionDuration));
		}
		float num2 = num - correctionDuration;
		if (num2 < holdDuration)
		{
			if (holdAdjustmentDuration <= 0f)
			{
				return glanceOffset;
			}
			float t = Mathf.SmoothStep(0f, 1f, (num2 - holdAdjustmentAt) / holdAdjustmentDuration);
			return Vector2.Lerp(glanceOffset, heldOffset, t);
		}
		float num3 = num2 - holdDuration;
		if (num3 < returnDuration)
		{
			return heldOffset * Mathf.SmoothStep(1f, 0f, num3 / returnDuration);
		}
		idleRemaining = Mathf.Max(0.1f, base.Context.NPC.GetRandomBehaviorRepeatDelay());
		return Vector2.zero;
	}

	public override void Stop(bool interrupted)
	{
		SetPosture(fullyLying: false);
		base.Stop(interrupted);
	}

	private void SetPosture(bool fullyLying)
	{
		StudentBedComponent studentBedComponent = base.Context?.Owner?.GetComponent<StudentBedComponent>();
		BedComponent bedComponent = studentBedComponent?.Bed;
		if (bedComponent != null && NetRuntime.IsServer && !(fullyLying ? (studentBedComponent.Phase != BedPhase.HalfLying) : (studentBedComponent.Phase != BedPhase.FullyLying)))
		{
			bedComponent.Execute(base.Context.Owner, new BedRequest_C2S
			{
				bedUID = bedComponent.owner.UID,
				playerUID = base.Context.Owner.UID,
				expectedVersion = bedComponent.Version,
				action = BedAction.TogglePosture
			});
		}
	}
}
