using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class StudentNPCWriteBehavior : StudentNPCPenBehaviorBase
{
	[Serializable]
	public class Configuration
	{
		[FormerlySerializedAs("animationSpeed")]
		[SerializeField]
		[Min(0.01f)]
		private float animationSpeedMin = 1f;

		[SerializeField]
		[Min(0.01f)]
		private float animationSpeedMax = 1f;

		[FormerlySerializedAs("loopCount")]
		[SerializeField]
		[Min(1f)]
		private int loopCountMin = 1;

		[SerializeField]
		[Min(1f)]
		private int loopCountMax = 1;

		[FormerlySerializedAs("headDownAngle")]
		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMin = 25f;

		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMax = 25f;

		public float GetRandomAnimationSpeed()
		{
			return StudentNPCBehaviorRandom.Range(animationSpeedMin, animationSpeedMax);
		}

		public int GetRandomLoopCount()
		{
			return StudentNPCBehaviorRandom.Range(loopCountMin, loopCountMax);
		}

		public float GetRandomHeadDownAngle()
		{
			return StudentNPCBehaviorRandom.Range(headDownAngleMin, headDownAngleMax);
		}
	}

	private float headDownAngle;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.Write;

	protected override string AnimationParameter => "Write";

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		Configuration configuration = context?.Definition?.Write;
		context?.SetAnimationSpeed(configuration?.GetRandomAnimationSpeed() ?? 1f);
		configuration?.GetRandomLoopCount();
		headDownAngle = configuration?.GetRandomHeadDownAngle() ?? 25f;
	}

	public override void Update(float deltaTime)
	{
		Vector3 targetEulerAngles = base.Context.NPC.DefaultHeadLocalEulerAngles + new Vector3(headDownAngle, 0f, 0f);
		MoveHeadToLocalEulerAngles(targetEulerAngles, 180f, deltaTime);
	}

	protected override float GetHeadResetSpeed()
	{
		return 180f;
	}

	public override void Stop(bool interrupted)
	{
		if (!interrupted && base.IsHoldingPen)
		{
			(base.Context?.NPC?.TargetChair?.config?.GetExamPaperUnit()?.GetComponent<ExamPaperComponent>())?.CompleteRandomNpcAnswer(base.Context.Owner);
		}
		base.Stop(interrupted);
	}
}
