using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Animator))]
public sealed class BusDoorAnimation : MonoBehaviour
{
	private static readonly int OpenDoor = Animator.StringToHash("openDoor");

	private static readonly int CloseDoor = Animator.StringToHash("closeDoor");

	private Animator doorAnimator;

	private void Start()
	{
		doorAnimator = GetComponent<Animator>();
		ListenForClassState();
	}

	private void OnEnable()
	{
		if (doorAnimator != null)
		{
			ListenForClassState();
		}
	}

	private void ListenForClassState()
	{
		MsgCenter.Register<EClassroomState>(301, ApplyClassState);
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
			if (curState != EClassroomState.BeforeClass)
			{
				ApplyClassState(curState);
			}
		}
	}

	private void OnDisable()
	{
		if (doorAnimator != null)
		{
			MsgCenter.UnRegister(301, this);
		}
	}

	private void ApplyClassState(EClassroomState state)
	{
		bool flag = state != EClassroomState.Classing;
		doorAnimator.ResetTrigger(flag ? CloseDoor : OpenDoor);
		doorAnimator.SetTrigger(flag ? OpenDoor : CloseDoor);
	}
}
