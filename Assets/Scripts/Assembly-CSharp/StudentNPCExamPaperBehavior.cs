using System;
using UnityEngine;

public sealed class StudentNPCExamPaperBehavior : StudentNPCPenBehaviorBase
{
	[Serializable]
	public class Configuration
	{
		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMin = 45f;

		[SerializeField]
		[Range(0f, 90f)]
		private float headDownAngleMax = 55f;

		[SerializeField]
		[Range(0f, 1f)]
		private float writeProbability = 0.5f;

		[SerializeField]
		[Min(0f)]
		private float writeDelayMin = 1f;

		[SerializeField]
		[Min(0f)]
		private float writeDelayMax = 3f;

		[SerializeField]
		[Min(0.1f)]
		private float writeDurationMin = 2f;

		[SerializeField]
		[Min(0.1f)]
		private float writeDurationMax = 5f;

		public float HeadAngle()
		{
			return StudentNPCBehaviorRandom.Range(headDownAngleMin, headDownAngleMax);
		}

		public bool ShouldWrite()
		{
			return UnityEngine.Random.value < Mathf.Clamp01(writeProbability);
		}

		public float WriteDelay()
		{
			return Mathf.Max(0f, StudentNPCBehaviorRandom.Range(writeDelayMin, writeDelayMax));
		}

		public float WriteDuration()
		{
			return Mathf.Max(0.1f, StudentNPCBehaviorRandom.Range(writeDurationMin, writeDurationMax));
		}
	}

	private ExamPaperComponent paper;

	private Configuration configuration;

	private float headAngle;

	private bool writing;

	private bool waitingToWrite;

	private float writeAt;

	private float endsAt;

	private float writeDuration;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.ExamPaper;

	protected override string AnimationParameter => "PlayPen";

	public float RemainingDuration
	{
		get
		{
			if (!waitingToWrite)
			{
				return endsAt - Time.time;
			}
			return Mathf.Max(0.01f, writeAt - Time.time + writeDuration);
		}
	}

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		paper = context.NPC.TargetChair?.config?.GetExamPaperUnit()?.GetComponent<ExamPaperComponent>();
		configuration = context.Definition.ExamPaper;
		headAngle = configuration.HeadAngle();
		writing = false;
		waitingToWrite = configuration.ShouldWrite() && base.IsHoldingPen && paper != null && paper.CanBeUsedBy(context.Owner) && !paper.data.State.AreAllCompleted(paper.config.questions);
		writeDuration = configuration.WriteDuration();
		writeAt = Time.time + (waitingToWrite ? configuration.WriteDelay() : 0f);
		endsAt = writeAt + writeDuration;
	}

	public override void Update(float deltaTime)
	{
		if (!base.IsHoldingPen || paper == null || !paper.CanBeUsedBy(base.Context.Owner))
		{
			return;
		}
		MoveHeadToLocalEulerAngles(base.Context.NPC.DefaultHeadLocalEulerAngles + new Vector3(headAngle, 0f, 0f), 180f, deltaTime);
		if (waitingToWrite && Time.time >= writeAt)
		{
			waitingToWrite = false;
			if (!paper.data.State.AreAllCompleted(paper.config.questions))
			{
				writing = true;
				endsAt = Time.time + writeDuration;
				base.Context.PlayBool("Write", value: true);
			}
		}
	}

	public override void Stop(bool interrupted)
	{
		if (!interrupted && writing && base.IsHoldingPen)
		{
			paper?.CompleteRandomNpcAnswer(base.Context.Owner);
		}
		base.Context?.PlayBool("Write", value: false);
		writing = false;
		waitingToWrite = false;
		paper = null;
		base.Stop(interrupted);
	}
}
