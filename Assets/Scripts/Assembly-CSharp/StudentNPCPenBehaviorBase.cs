public abstract class StudentNPCPenBehaviorBase : StudentNPCBehaviorBase
{
	private PenComponent pen;

	private int holdVersion;

	public bool IsHoldingPen
	{
		get
		{
			if (pen != null && pen.HoldVersion == holdVersion)
			{
				return pen.IsHeldBy(base.Context?.Owner);
			}
			return false;
		}
	}

	protected abstract string AnimationParameter { get; }

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		pen = SeatInteractionUtility.GetUsablePen(context?.Owner, context?.NPC?.TargetChair?.config);
		if (pen != null && pen.BeginHolding(context.Owner, AnimationParameter))
		{
			holdVersion = pen.HoldVersion;
			return;
		}
		pen = null;
		context?.PlayBool(AnimationParameter, value: false);
	}

	public override void Stop(bool interrupted)
	{
		pen?.EndHolding(base.Context.Owner, holdVersion);
		pen = null;
		base.Stop(interrupted);
	}
}
