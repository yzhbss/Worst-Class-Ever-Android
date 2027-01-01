using System;
using UnityEngine;
using UnityEngine.Serialization;

public sealed class StudentNPCTurnBookPageBehavior : StudentNPCReadBookBehavior
{
	[Serializable]
	public new class Configuration
	{
		[FormerlySerializedAs("animationSpeed")]
		[SerializeField]
		[Min(0.01f)]
		private float animationSpeedMin = 1f;

		[SerializeField]
		[Min(0.01f)]
		private float animationSpeedMax = 1f;

		[FormerlySerializedAs("pageTurnInterval")]
		[SerializeField]
		[Min(0f)]
		private float pageTurnIntervalMin = 0.5f;

		[SerializeField]
		[Min(0f)]
		private float pageTurnIntervalMax = 0.5f;

		[FormerlySerializedAs("repeatCount")]
		[SerializeField]
		[Min(1f)]
		private int repeatCountMin = 1;

		[SerializeField]
		[Min(1f)]
		private int repeatCountMax = 1;

		public float GetRandomAnimationSpeed()
		{
			return StudentNPCBehaviorRandom.Range(animationSpeedMin, animationSpeedMax);
		}

		public float GetRandomPageTurnInterval()
		{
			return StudentNPCBehaviorRandom.Range(pageTurnIntervalMin, pageTurnIntervalMax);
		}

		public int GetRandomRepeatCount()
		{
			return StudentNPCBehaviorRandom.Range(repeatCountMin, repeatCountMax);
		}
	}

	private float repeatTimer;

	private int repeatsCompleted;

	private float pageTurnInterval;

	private int repeatCount;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.TurnBookPage;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		Configuration configuration = context?.Definition?.TurnBookPage;
		context?.PlayBool("TakeBook", value: true);
		context?.PlayBool("Reading", value: true);
		context?.SetAnimationSpeed(configuration?.GetRandomAnimationSpeed() ?? 1f);
		pageTurnInterval = configuration?.GetRandomPageTurnInterval() ?? 0.5f;
		repeatCount = configuration?.GetRandomRepeatCount() ?? 1;
		repeatTimer = 0f;
		repeatsCompleted = 0;
	}

	public override void Update(float deltaTime)
	{
		if (repeatsCompleted < repeatCount)
		{
			repeatTimer -= deltaTime;
			if (!(repeatTimer > 0f))
			{
				TurnHeldBookPage();
				repeatsCompleted++;
				repeatTimer = pageTurnInterval;
			}
		}
	}

	public override void Stop(bool interrupted)
	{
		base.Context?.PlayBool("Reading", value: false);
		base.Context?.PlayBool("TakeBook", value: false);
		base.Stop(interrupted);
	}
}
