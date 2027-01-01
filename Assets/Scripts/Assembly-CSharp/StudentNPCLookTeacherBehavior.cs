using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class StudentNPCLookTeacherBehavior : StudentNPCBehaviorBase
{
	[Serializable]
	public class Configuration
	{
		[FormerlySerializedAs("turnSpeed")]
		[SerializeField]
		[Min(0f)]
		private float turnSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float turnSpeedMax = 180f;

		[FormerlySerializedAs("maxFollowAngle")]
		[SerializeField]
		[Range(0f, 180f)]
		private float maxFollowAngleMin = 70f;

		[SerializeField]
		[Range(0f, 180f)]
		private float maxFollowAngleMax = 70f;

		[FormerlySerializedAs("followSpeed")]
		[SerializeField]
		[Min(0f)]
		private float followSpeedMin = 120f;

		[SerializeField]
		[Min(0f)]
		private float followSpeedMax = 120f;

		[FormerlySerializedAs("lostTargetResetDuration")]
		[SerializeField]
		[Min(0f)]
		private float lostTargetResetDurationMin = 1f;

		[SerializeField]
		[Min(0f)]
		private float lostTargetResetDurationMax = 1f;

		public float GetRandomTurnSpeed()
		{
			return StudentNPCBehaviorRandom.Range(turnSpeedMin, turnSpeedMax);
		}

		public float GetRandomMaxFollowAngle()
		{
			return StudentNPCBehaviorRandom.Range(maxFollowAngleMin, maxFollowAngleMax);
		}

		public float GetRandomFollowSpeed()
		{
			return StudentNPCBehaviorRandom.Range(followSpeedMin, followSpeedMax);
		}

		public float GetRandomLostTargetResetDuration()
		{
			return StudentNPCBehaviorRandom.Range(lostTargetResetDurationMin, lostTargetResetDurationMax);
		}
	}

	private float lostTargetTime;

	private float turnSpeed;

	private float maxFollowAngle;

	private float followSpeed;

	private float lostTargetResetDuration;

	private HeadMouseStroke stroke;

	private int correctionsRemaining;

	private bool waitingForTarget;

	private bool finishedLooking;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.LookTeacher;

	public Unit TeacherTarget { get; private set; }

	internal bool IsObserving => stroke.Active;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		Configuration configuration = context?.Definition?.LookTeacher;
		turnSpeed = configuration?.GetRandomTurnSpeed() ?? 180f;
		maxFollowAngle = configuration?.GetRandomMaxFollowAngle() ?? 70f;
		followSpeed = configuration?.GetRandomFollowSpeed() ?? 120f;
		lostTargetResetDuration = configuration?.GetRandomLostTargetResetDuration() ?? 1f;
		TeacherTarget = null;
		lostTargetTime = 0f;
		stroke = default;
		waitingForTarget = false;
		finishedLooking = false;
		float value = UnityEngine.Random.value;
		correctionsRemaining = ((!(value < 0.35f)) ? ((value < 0.85f) ? 1 : 2) : 0);
	}

	public override void Update(float deltaTime)
	{
		if (finishedLooking || base.Context?.HeadTransform == null)
		{
			return;
		}
		if (stroke.Active)
		{
			stroke.Update(base.Context.NPC, deltaTime);
			if (stroke.Active)
			{
				return;
			}
			if (correctionsRemaining > 0)
			{
				correctionsRemaining--;
				if (TryBeginStroke(correction: true))
				{
					return;
				}
			}
			FinishLooking();
		}
		else if (waitingForTarget || !TryBeginStroke(correction: false))
		{
			waitingForTarget = true;
			lostTargetTime += deltaTime;
			if (lostTargetTime >= lostTargetResetDuration)
			{
				FinishLooking();
			}
		}
	}

	private void FinishLooking()
	{
		finishedLooking = true;
		base.Context.RequestHeadReset(GetHeadResetSpeed());
	}

	private bool TryBeginStroke(bool correction)
	{
		TeacherTarget = base.Context.GetTeacherTarget(maxFollowAngle);
		if (TeacherTarget == null || !TeacherTarget.isActived || TeacherTarget.IsDead || TeacherTarget.transform == null)
		{
			return false;
		}
		Vector3 vector = TeacherTarget.GetPartRoot(EUnitPartType.HeadPosition)?.position ?? (TeacherTarget.transform.position + Vector3.up);
		if (base.Context.IsHeadTargetWithinAngle(vector, maxFollowAngle))
		{
			return stroke.TryBegin(base.Context.NPC, vector, correction ? followSpeed : turnSpeed, maxFollowAngle, correction);
		}
		return false;
	}

	public override void Stop(bool interrupted)
	{
		TeacherTarget = null;
		base.Stop(interrupted);
	}

	protected override float GetHeadResetSpeed()
	{
		if (!(followSpeed > 0f))
		{
			return base.GetHeadResetSpeed();
		}
		return followSpeed;
	}
}
