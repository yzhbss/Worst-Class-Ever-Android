using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ScrollViewSelectable : MonoBehaviour
{
	public ScrollRect scrollRect;

	public RectTransform content;

	public bool horizontal = true;

	public bool vertical = true;

	private GameObject lastSelection;

	private readonly Vector3[] corners = new Vector3[4];

	private void OnDisable()
	{
		lastSelection = null;
	}

	private void LateUpdate()
	{
		EventSystem current = EventSystem.current;
		GameObject gameObject = ((current != null) ? current.currentSelectedGameObject : null);
		if (gameObject == lastSelection)
		{
			return;
		}
		lastSelection = gameObject;
		if (gameObject == null || content == null || scrollRect == null)
		{
			return;
		}
		RectTransform rectTransform = gameObject.transform as RectTransform;
		if (rectTransform == null || !rectTransform.IsChildOf(content))
		{
			return;
		}
		ScrollRect componentInParent = rectTransform.GetComponentInParent<ScrollRect>();
		if (componentInParent == null || componentInParent.content == null || !rectTransform.IsChildOf(componentInParent.content))
		{
			return;
		}
		Canvas.ForceUpdateCanvases();
		RectTransform rectTransform2 = ((componentInParent.viewport != null) ? componentInParent.viewport : ((RectTransform)componentInParent.transform));
		Bounds bounds = BoundsInViewport(rectTransform, rectTransform2);
		Bounds bounds2 = BoundsInViewport(componentInParent.content, rectTransform2);
		Rect rect = rectTransform2.rect;
		if (horizontal && componentInParent.horizontal)
		{
			float num = ScrollOffset(bounds.min.x, bounds.max.x, rect.xMin, rect.xMax);
			float num2 = bounds2.size.x - rect.width;
			if (num2 > 0f && num != 0f)
			{
				componentInParent.horizontalNormalizedPosition = Mathf.Clamp01(componentInParent.horizontalNormalizedPosition + num / num2);
			}
		}
		if (vertical && componentInParent.vertical)
		{
			float num3 = ScrollOffset(bounds.min.y, bounds.max.y, rect.yMin, rect.yMax);
			float num4 = bounds2.size.y - rect.height;
			if (num4 > 0f && num3 != 0f)
			{
				componentInParent.verticalNormalizedPosition = Mathf.Clamp01(componentInParent.verticalNormalizedPosition + num3 / num4);
			}
		}
	}

	private Bounds BoundsInViewport(RectTransform item, RectTransform viewport)
	{
		item.GetWorldCorners(corners);
		Bounds result = new Bounds(viewport.InverseTransformPoint(corners[0]), Vector3.zero);
		for (int i = 1; i < corners.Length; i++)
		{
			result.Encapsulate(viewport.InverseTransformPoint(corners[i]));
		}
		return result;
	}

	private static float ScrollOffset(float itemMin, float itemMax, float viewMin, float viewMax)
	{
		if (itemMin < viewMin)
		{
			return itemMin - viewMin;
		}
		if (itemMax > viewMax)
		{
			return itemMax - viewMax;
		}
		return 0f;
	}
}
