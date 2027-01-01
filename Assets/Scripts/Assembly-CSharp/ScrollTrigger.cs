using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ScrollTrigger : EventTrigger, IDragHandler, IEventSystemHandler, IBeginDragHandler, IEndDragHandler, IScrollHandler
{
	public ScrollRect scrollRect;

	private void Start()
	{
		scrollRect = base.gameObject.GetComponentInParent<ScrollRect>();
	}

	public override void OnDrag(PointerEventData eventData)
	{
		if (scrollRect != null)
		{
			scrollRect.OnDrag(eventData);
		}
	}

	public override void OnBeginDrag(PointerEventData eventData)
	{
		if (scrollRect != null)
		{
			scrollRect.OnBeginDrag(eventData);
		}
	}

	public override void OnInitializePotentialDrag(PointerEventData eventData)
	{
		if (scrollRect != null)
		{
			scrollRect.OnInitializePotentialDrag(eventData);
		}
	}

	public override void OnEndDrag(PointerEventData eventData)
	{
		if (scrollRect != null)
		{
			scrollRect.OnEndDrag(eventData);
		}
	}

	public override void OnScroll(PointerEventData eventData)
	{
		if (scrollRect != null)
		{
			scrollRect.OnScroll(eventData);
		}
	}
}
