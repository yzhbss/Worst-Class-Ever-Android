using UnityEngine;

public sealed class StudentNPCArtBoardBehavior : StudentNPCBehaviorBase
{
	private DoodleBoardComponent board;

	private Transform head;

	private Quaternion lookRotation;

	private float sketchSeconds;

	private double fill;

	private float timeUntilSample;

	public override StudentNPCBehaviorType BehaviorType { get; }

	public StudentNPCArtBoardBehavior(StudentNPCBehaviorType type)
	{
		BehaviorType = type;
	}

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		board = context.NPC.TargetChair.config.DrawingBoard;
		head = context.HeadTransform;
		if (head != null)
		{
			Vector3 forward = board.SketchCenter - head.position;
			forward.y = 0f;
			lookRotation = ((forward.sqrMagnitude > 0.0001f) ? Quaternion.LookRotation(forward) : Quaternion.Euler(0f, context.Owner.transform.eulerAngles.y, 0f));
		}
		if (BehaviorType == StudentNPCBehaviorType.Sketch)
		{
			fill = board.State.homeFill;
			sketchSeconds = board.GetNpcSketchSeconds(context.NPC.ArtBehaviorPool);
			context.Owner.GetComponent<AnimationComponent>()?.SetArtPenPose(ArtPenPose.Drawing);
		}
	}

	public override void Update(float deltaTime)
	{
		bool flag = board.CanViewNpcSketch(base.Context.Owner);
		if (BehaviorType == StudentNPCBehaviorType.Sketch)
		{
			board.SetNpcSketchRate(base.Context.Owner.UID, flag ? (board.State.CompletionFill / sketchSeconds) : 0f);
		}
		if (!flag)
		{
			return;
		}
		if (head != null)
		{
			Transform parent = head.parent;
			Quaternion target = ((parent != null) ? (Quaternion.Inverse(parent.rotation) * lookRotation) : lookRotation);
			base.Context.NPC.MoveHeadTowards(target, 120f, deltaTime);
		}
		if (BehaviorType != StudentNPCBehaviorType.Sketch)
		{
			return;
		}
		float completionFill = board.State.CompletionFill;
		fill += (double)deltaTime * (double)completionFill / (double)sketchSeconds;
		bool flag2 = (float)fill >= completionFill;
		timeUntilSample -= deltaTime;
		if (!(timeUntilSample > 0f) || flag2)
		{
			timeUntilSample = 0.1f;
			PublishProgress();
			if (flag2)
			{
				fill = board.State.homeFill;
				base.Context.CompleteCurrentBehavior();
			}
		}
	}

	private void PublishProgress()
	{
		board.SetNpcSketchFill(Mathf.Clamp01((float)fill));
	}

	public override void Stop(bool interrupted)
	{
		if (BehaviorType == StudentNPCBehaviorType.Sketch)
		{
			if (board.CanViewNpcSketch(base.Context.Owner))
			{
				PublishProgress();
			}
			board.SetNpcSketchRate(base.Context.Owner.UID, 0f);
			base.Context.Owner.GetComponent<AnimationComponent>()?.SetArtPenPose(ArtPenPose.None);
		}
		base.Stop(interrupted);
	}
}
