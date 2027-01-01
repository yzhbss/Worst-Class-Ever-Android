using UnityEngine;
using UnityEngine.EventSystems;

public class UI_ModSliderCommit : MonoBehaviour, IPointerDownHandler, IEventSystemHandler, IPointerUpHandler, IEndDragHandler, IDeselectHandler
{
	public UI_ModSettingRow row;

	public void OnPointerDown(PointerEventData eventData)
	{
		row.BeginPointer();
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		row.EndPointer();
	}

	public void OnEndDrag(PointerEventData eventData)
	{
		row.EndPointer();
	}

	public void OnDeselect(BaseEventData eventData)
	{
		row.CommitPending();
	}
}
