using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class RoomListNavigation : Selectable, ISubmitHandler, IEventSystemHandler
{
	private UILoginView login;

	protected override void Awake()
	{
		base.Awake();
		login = GetComponentInParent<UILoginView>(includeInactive: true);
		base.transition = Transition.None;
	}

	public override void OnSelect(BaseEventData eventData)
	{
		base.OnSelect(eventData);
		if (!(eventData is PointerEventData))
		{
			login.FocusCurrentRoom();
		}
	}

	public override void OnMove(AxisEventData eventData)
	{
		int num = ((eventData.moveDir == MoveDirection.Down) ? 1 : ((eventData.moveDir == MoveDirection.Up) ? (-1) : 0));
		if (num != 0 && login.MoveRoomSelection(num))
		{
			if (MonoSingletonT<InputManager>.Instance.ActionFromGamepad(eCmdType.UIVertical))
			{
				UIAudio.PlayHoverSfx(base.gameObject);
			}
			eventData.Use();
		}
		else
		{
			base.OnMove(eventData);
		}
	}

	public void OnSubmit(BaseEventData eventData)
	{
		if (IsActive() && IsInteractable())
		{
			login.SubmitFocusedRoom();
		}
	}
}
