using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class ModPanelHoverTarget : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerMoveHandler, ISelectHandler, IDeselectHandler, IScrollHandler
{
	private ModPanelTooltip tooltip;

	private string content;

	private string selectionContent;

	private bool hovered;

	private bool selected;

	private PointerEventData pointerEvent;

	public void Bind(ModPanelTooltip target, string value, string focusedText = null)
	{
		bool flag = InputManager.currentControllerType == ControllerType.Joystick && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == base.gameObject;
		string text = focusedText ?? value;
		if (target == tooltip && value == content && selectionContent == text && selected == flag)
		{
			return;
		}
		tooltip = target;
		content = value;
		selectionContent = text;
		selected = flag;
		if (base.isActiveAndEnabled)
		{
			if (selected)
			{
				tooltip?.Show(this, selectionContent);
			}
			else if (hovered)
			{
				tooltip?.Show(this, content, pointerEvent);
			}
		}
	}

	public void Clear()
	{
		tooltip?.Hide(this);
		tooltip = null;
		content = null;
		selectionContent = null;
		hovered = (selected = false);
		pointerEvent = null;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		hovered = true;
		pointerEvent = eventData;
		tooltip?.Show(this, content, eventData);
	}

	public void OnPointerMove(PointerEventData eventData)
	{
		pointerEvent = eventData;
		if (hovered)
		{
			tooltip?.FollowPointer(this, eventData);
		}
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		hovered = false;
		pointerEvent = null;
		if (selected)
		{
			tooltip?.Show(this, selectionContent);
		}
		else
		{
			tooltip?.Hide(this);
		}
	}

	public void OnSelect(BaseEventData eventData)
	{
		selected = InputManager.currentControllerType == ControllerType.Joystick;
		if (selected)
		{
			tooltip?.Show(this, selectionContent);
		}
	}

	public void OnDeselect(BaseEventData eventData)
	{
		selected = false;
		if (!hovered)
		{
			tooltip?.Hide(this);
		}
	}

	public void OnScroll(PointerEventData eventData)
	{
		if (!(tooltip != null) || !tooltip.Scroll(eventData.scrollDelta.y))
		{
			GetComponentInParent<ScrollRect>()?.OnScroll(eventData);
		}
	}

	private void OnDisable()
	{
		Clear();
	}
}
