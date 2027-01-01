using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class StudentNPCLookBlackBoardBehavior : StudentNPCBehaviorBase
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

		[FormerlySerializedAs("maxTurnAngle")]
		[SerializeField]
		[Range(0f, 180f)]
		private float maxTurnAngleMin = 70f;

		[SerializeField]
		[Range(0f, 180f)]
		private float maxTurnAngleMax = 70f;

		[FormerlySerializedAs("resetSpeed")]
		[SerializeField]
		[Min(0f)]
		private float resetSpeedMin = 180f;

		[SerializeField]
		[Min(0f)]
		private float resetSpeedMax = 180f;

		public float GetRandomTurnSpeed()
		{
			return StudentNPCBehaviorRandom.Range(turnSpeedMin, turnSpeedMax);
		}

		public float GetRandomMaxTurnAngle()
		{
			return StudentNPCBehaviorRandom.Range(maxTurnAngleMin, maxTurnAngleMax);
		}

		public float GetRandomResetSpeed()
		{
			return StudentNPCBehaviorRandom.Range(resetSpeedMin, resetSpeedMax);
		}
	}

	private Transform blackBoardTarget;

	private float turnSpeed;

	private float maxTurnAngle;

	private float resetSpeed;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.LookBlackBoard;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		Configuration configuration = context?.Definition?.LookBlackBoard;
		turnSpeed = configuration?.GetRandomTurnSpeed() ?? 180f;
		maxTurnAngle = configuration?.GetRandomMaxTurnAngle() ?? 70f;
		resetSpeed = configuration?.GetRandomResetSpeed() ?? 180f;
		blackBoardTarget = context?.GetBlackBoardTarget();
	}

	public override void Update(float deltaTime)
	{
		if (!(blackBoardTarget == null))
		{
			RotateHeadTowards(blackBoardTarget.position, turnSpeed, maxTurnAngle, deltaTime);
		}
	}

	public override void Stop(bool interrupted)
	{
		blackBoardTarget = null;
		base.Stop(interrupted);
	}

	protected override float GetHeadResetSpeed()
	{
		return resetSpeed;
	}
}
