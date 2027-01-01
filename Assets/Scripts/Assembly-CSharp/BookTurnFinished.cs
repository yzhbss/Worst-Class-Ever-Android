using UnityEngine;

public sealed class BookTurnFinished : StateMachineBehaviour
{
	public override void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
	{
		animator.GetComponentInParent<BookPageView>()?.FinishTurn();
	}
}
