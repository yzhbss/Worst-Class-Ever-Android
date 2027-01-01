using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class RoomSettingButtonHint : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler
{
	private Action<RectTransform> mShow;

	private Action mHide;

	public void SetCallbacks(Action<RectTransform> show, Action hide)
	{
		mHide?.Invoke();
		mShow = show;
		mHide = hide;
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		Show();
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		mHide?.Invoke();
	}

	public void OnSelect(BaseEventData eventData)
	{
		Show();
	}

	internal void Show()
	{
		mShow?.Invoke((RectTransform)base.transform);
	}

	public void OnDeselect(BaseEventData eventData)
	{
		mHide?.Invoke();
	}

	private void OnDisable()
	{
		mHide?.Invoke();
	}
}
