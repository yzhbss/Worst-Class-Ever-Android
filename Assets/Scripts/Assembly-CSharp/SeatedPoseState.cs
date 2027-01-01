using UnityEngine;

public sealed class SeatedPoseState : StateMachineBehaviour
{
	internal static readonly int Ready = Animator.StringToHash("SeatPoseReady");

	public override void OnStateEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
	{
		animator.SetBool(Ready, value: true);
	}

	public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
	{
		animator.SetBool(Ready, value: false);
	}
}
