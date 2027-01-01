public sealed class StudentNPCPenSpinningBehavior : StudentNPCPenBehaviorBase
{
	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.PenSpinning;

	protected override string AnimationParameter => "PlayPen";
}
