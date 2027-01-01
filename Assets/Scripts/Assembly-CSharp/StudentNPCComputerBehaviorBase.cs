public abstract class StudentNPCComputerBehaviorBase : StudentNPCBehaviorBase
{
	protected abstract string AnimationParameter { get; }

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		context?.PlayBool(AnimationParameter, value: true);
	}

	public override void Stop(bool interrupted)
	{
		base.Context?.PlayBool(AnimationParameter, value: false);
		base.Stop(interrupted);
	}
}
