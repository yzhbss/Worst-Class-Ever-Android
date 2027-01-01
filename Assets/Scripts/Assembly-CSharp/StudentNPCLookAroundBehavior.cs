using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class StudentNPCLookAroundBehavior : StudentNPCBehaviorBase
{
	private enum LookPhase
	{
		Waiting = 0,
		Looking = 1,
		Holding = 2,
		Resetting = 3
	}

	[Serializable]
	public class Configuration
	{
		[FormerlySerializedAs("turnAngle")]
		[SerializeField]
		[Range(0f, 180f)]
		private float turnAngleMin = 25f;

		[SerializeField]
		[Range(0f, 180f)]
		private float turnAngleMax = 80f;

		[FormerlySerializedAs("turnSpeed")]
		[SerializeField]
		[Min(0f)]
		private float turnSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float turnSpeedMax = 180f;

		[FormerlySerializedAs("resetSpeed")]
		[SerializeField]
		[Min(0f)]
		private float resetSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float resetSpeedMax = 180f;

		public Vector2 GetYawRange()
		{
			return new Vector2(Mathf.Min(turnAngleMin, turnAngleMax), Mathf.Max(turnAngleMin, turnAngleMax));
		}

		public float GetRandomTurnSpeed()
		{
			return StudentNPCBehaviorRandom.Range(turnSpeedMin, turnSpeedMax);
		}

		public float GetRandomResetSpeed()
		{
			return StudentNPCBehaviorRandom.Range(resetSpeedMin, resetSpeedMax);
		}
	}

	private const float PitchLimit = 45f;

	private Vector2 aimLimits;

	private float minimumYaw;

	private float turnSpeed;

	private float resetSpeed;

	private Transform target;

	private Transform previousTarget;

	private LookPhase phase;

	private float phaseTimeRemaining;

	private HeadMouseStroke stroke;

	private bool mayCorrect;

	private int turnsRemaining;

	private float nextAdjustment;

	private int adjustmentsRemaining;

	private Quaternion holdRotation;

	private Quaternion adjustmentRotation;

	private bool adjusting;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.LookAround;

	internal bool IsHoldingSideLook => phase == LookPhase.Holding;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		Configuration configuration = context?.Definition?.LookAround;
		Vector2 vector = configuration?.GetYawRange() ?? new Vector2(25f, 80f);
		minimumYaw = vector.x;
		aimLimits = new Vector2(45f, vector.y);
		turnSpeed = configuration?.GetRandomTurnSpeed() ?? 180f;
		resetSpeed = configuration?.GetRandomResetSpeed() ?? 180f;
		target = null;
		previousTarget = null;
		stroke = default;
		phase = LookPhase.Waiting;
		float value = UnityEngine.Random.value;
		turnsRemaining = ((value < 0.8f) ? 1 : 2);
		phaseTimeRemaining = ((value < 0.5f) ? UnityEngine.Random.Range(0.25f, 1.15f) : 0f);
	}

	public override void Update(float deltaTime)
	{
		if (base.Context?.Owner?.transform == null || base.Context.HeadTransform == null)
		{
			return;
		}
		switch (phase)
		{
		case LookPhase.Waiting:
			phaseTimeRemaining -= deltaTime;
			if (phaseTimeRemaining <= 0f)
			{
				FindTarget();
			}
			break;
		case LookPhase.Looking:
			UpdateLooking(deltaTime);
			break;
		case LookPhase.Holding:
			UpdateHolding(deltaTime);
			break;
		case LookPhase.Resetting:
			UpdateResetting(deltaTime);
			break;
		}
	}

	public override void Stop(bool interrupted)
	{
		target = null;
		previousTarget = null;
		base.Stop(interrupted);
	}

	protected override float GetHeadResetSpeed()
	{
		return resetSpeed;
	}

	private void FindTarget()
	{
		if (turnsRemaining == 0)
		{
			base.Context.CompleteCurrentBehavior();
			return;
		}
		target = FindSideTarget();
		Vector3 point;
		if (target != null)
		{
			previousTarget = target;
			point = target.position;
		}
		else
		{
			float f = UnityEngine.Random.Range(-1f, 1f);
			float y = Mathf.Sign(f) * Mathf.Lerp(minimumYaw, aimLimits.y, Mathf.Abs(f));
			float x = ((UnityEngine.Random.value < 0.75f) ? UnityEngine.Random.Range(-12f, 12f) : UnityEngine.Random.Range(-45f, 45f));
			Transform headTransform = base.Context.HeadTransform;
			Transform transform = headTransform.parent ?? base.Context.Owner.transform;
			point = headTransform.position + transform.TransformDirection(Quaternion.Euler(x, y, 0f) * Vector3.forward) * 2f;
		}
		turnsRemaining--;
		if (!stroke.TryBegin(base.Context.NPC, point, turnSpeed, 180f, correction: false, pauseAfterTurn: false, 12f, aimLimits))
		{
			BeginReset();
			return;
		}
		phase = LookPhase.Looking;
		mayCorrect = UnityEngine.Random.value < 0.55f;
	}

	private void UpdateLooking(float deltaTime)
	{
		stroke.Update(base.Context.NPC, deltaTime);
		if (!stroke.Active)
		{
			phase = LookPhase.Holding;
			phaseTimeRemaining = StudentNPCBehaviorBase.SampleSideLookHold();
			holdRotation = base.Context.NPC.CurrentHeadRotation;
			nextAdjustment = UnityEngine.Random.Range(0.35f, 1.25f);
			adjustmentsRemaining = ((!(UnityEngine.Random.value < 0.25f)) ? UnityEngine.Random.Range(1, 3) : 0);
			adjusting = false;
		}
	}

	private void UpdateHolding(float deltaTime)
	{
		phaseTimeRemaining -= deltaTime;
		if (phaseTimeRemaining <= 0f)
		{
			BeginReset();
			return;
		}
		StudentNPCComponent nPC = base.Context.NPC;
		if (stroke.Active)
		{
			stroke.Update(nPC, deltaTime);
			if (!stroke.Active)
			{
				holdRotation = nPC.CurrentHeadRotation;
			}
		}
		else if (adjusting)
		{
			adjusting = !nPC.MoveHeadTowards(adjustmentRotation, turnSpeed * 0.55f, deltaTime);
		}
		else
		{
			if (adjustmentsRemaining == 0 || phaseTimeRemaining < 0.25f)
			{
				return;
			}
			nextAdjustment -= deltaTime;
			if (nextAdjustment > 0f)
			{
				return;
			}
			adjustmentsRemaining--;
			nextAdjustment = UnityEngine.Random.Range(0.5f, 1.7f);
			if (mayCorrect)
			{
				mayCorrect = false;
				if (target != null && GetTargetWeight(target.position) > 0f && stroke.TryBegin(nPC, target.position, turnSpeed, 180f, correction: true, pauseAfterTurn: false, 0f, aimLimits))
				{
					return;
				}
			}
			Vector3 euler = new Vector3(UnityEngine.Random.Range(-2.5f, 2.5f), UnityEngine.Random.Range(2f, 6f) * ((UnityEngine.Random.value < 0.5f) ? (-1f) : 1f), 0f);
			adjustmentRotation = nPC.GetHeadAimRotation((holdRotation * Quaternion.Euler(euler)).eulerAngles, 180f, aimLimits);
			adjusting = true;
		}
	}

	private void UpdateResetting(float deltaTime)
	{
		Vector3 defaultHeadLocalEulerAngles = base.Context.NPC.DefaultHeadLocalEulerAngles;
		MoveHeadToLocalEulerAngles(defaultHeadLocalEulerAngles, resetSpeed, deltaTime);
		if (!(Quaternion.Angle(base.Context.HeadTransform.localRotation, Quaternion.Euler(defaultHeadLocalEulerAngles)) > 0.3f))
		{
			if (turnsRemaining == 0)
			{
				base.Context.CompleteCurrentBehavior();
				return;
			}
			phase = LookPhase.Waiting;
			phaseTimeRemaining = UnityEngine.Random.Range(0.2f, 0.9f);
		}
	}

	private void BeginReset()
	{
		target = null;
		stroke = default;
		phase = LookPhase.Resetting;
	}

	private Transform FindSideTarget()
	{
		Unit owner = base.Context.Owner;
		Vector3 origin = owner.transform.position;
		Transform selected = null;
		float totalWeight = 0f;
		if (MonoSingletonT<UnitManager>.Instance?.unitsDict == null)
		{
			return null;
		}
		Consider(MonoSingletonT<UnitManager>.Instance.NpcCharacters);
		Consider(MonoSingletonT<UnitManager>.Instance.NpcSeats);
		return selected;
		void Consider(List<Unit> candidates)
		{
			foreach (Unit candidate in candidates)
			{
				if (TryGetLookTarget(candidate, owner, out var targetTransform) && !(targetTransform == previousTarget) && (!base.Context.NPC.UsesDormitoryBehavior || !((targetTransform.position - origin).sqrMagnitude > 64f)))
				{
					float targetWeight = GetTargetWeight(targetTransform.position);
					if (!(targetWeight <= 0f))
					{
						totalWeight += targetWeight;
						if (UnityEngine.Random.value * totalWeight < targetWeight || selected == null)
						{
							selected = targetTransform;
						}
					}
				}
			}
		}
	}

	private float GetTargetWeight(Vector3 targetPosition)
	{
		if (!base.Context.NPC.TryGetHeadLookOffset(targetPosition, out var offset))
		{
			return 0f;
		}
		float num = Mathf.Abs(offset.y);
		float num2 = Mathf.Abs(offset.x);
		if (num < minimumYaw || num > aimLimits.y || num2 > aimLimits.x)
		{
			return 0f;
		}
		return Mathf.Lerp(4f, 1f, num2 / aimLimits.x);
	}

	private static bool TryGetLookTarget(Unit unit, Unit owner, out Transform targetTransform)
	{
		targetTransform = null;
		if (unit == null || unit == owner || unit.transform == null)
		{
			return false;
		}
		if (unit.IsStudent)
		{
			targetTransform = unit.GetPartRoot(EUnitPartType.HeadPosition) ?? unit.transform;
			return true;
		}
		if (unit.UnitSubType != EUnitSubType.Chair)
		{
			return false;
		}
		targetTransform = unit.GetComponent<ChairComponent>()?.sitPosTrans ?? unit.transform;
		return targetTransform != null;
	}
}
