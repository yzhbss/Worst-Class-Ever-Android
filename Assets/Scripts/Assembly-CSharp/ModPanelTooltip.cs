using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.Modding;

public sealed class ModPanelTooltip : MonoBehaviour
{
	[SerializeField]
	private RectTransform mCanvasRect;

	[SerializeField]
	private RectTransform mPanel;

	[SerializeField]
	private ScrollRect mScroll;

	[SerializeField]
	private TextEx mText;

	[SerializeField]
	private float mMaximumHeight = 480f;

	private ModPanelHoverTarget owner;

	private PointerEventData pointerEvent;

	private readonly Vector3[] ownerCorners = new Vector3[4];

	private const float Padding = 20f;

	private const float PointerOffset = 16f;

	public void Show(ModPanelHoverTarget source, string content, PointerEventData pointer = null)
	{
		if (!(source == null) && !string.IsNullOrWhiteSpace(content))
		{
			owner = source;
			pointerEvent = pointer;
			mText.SetKey(ModText.Key("Value"), (content.Length <= 8000) ? content : (content.Substring(0, 7900) + "\n" + ModText.Get("Hint_Truncated")));
			float num = Mathf.Max(36f, mText.preferredHeight + 4f);
			mText.rectTransform.sizeDelta = new Vector2(0f, num);
			mPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(num + 40f, Mathf.Min(mMaximumHeight, mCanvasRect.rect.height - 40f)));
			mScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num);
			mScroll.verticalNormalizedPosition = 1f;
			mPanel.gameObject.SetActive(value: true);
			mPanel.SetAsLastSibling();
			Reposition();
		}
	}

	private void LateUpdate()
	{
		if (owner == null || !owner.isActiveAndEnabled)
		{
			Hide();
		}
		else if (mPanel.gameObject.activeSelf)
		{
			Reposition();
		}
	}

	private void Reposition()
	{
		float width = mPanel.rect.width;
		float height = mPanel.rect.height;
		float value;
		float num;
		if (pointerEvent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(mCanvasRect, pointerEvent.position, pointerEvent.enterEventCamera, out var localPoint))
		{
			value = localPoint.x + 16f;
			num = localPoint.y - 16f;
		}
		else
		{
			((RectTransform)owner.transform).GetWorldCorners(ownerCorners);
			Vector3 vector = mCanvasRect.InverseTransformPoint(ownerCorners[1]);
			value = vector.x;
			num = vector.y + height + 10f;
			if (num > mCanvasRect.rect.yMax - 16f)
			{
				num = vector.y - 12f;
			}
		}
		value = Mathf.Clamp(value, mCanvasRect.rect.xMin + 16f, mCanvasRect.rect.xMax - width - 16f);
		num = Mathf.Clamp(num, mCanvasRect.rect.yMin + height + 16f, mCanvasRect.rect.yMax - 16f);
		mPanel.anchoredPosition = new Vector2(value - mCanvasRect.rect.xMin, num - mCanvasRect.rect.yMax);
	}

	public void FollowPointer(ModPanelHoverTarget source, PointerEventData pointer)
	{
		if (owner == source)
		{
			pointerEvent = pointer;
		}
	}

	public void ScrollWithGamepad(UIWindow window)
	{
		if (mPanel.gameObject.activeSelf)
		{
			mScroll.ScrollWithGamepad(window);
		}
	}

	public bool Scroll(float amount)
	{
		if (!mPanel.gameObject.activeSelf || mScroll.content.rect.height <= mScroll.viewport.rect.height)
		{
			return false;
		}
		mScroll.StopMovement();
		float max = mScroll.content.rect.height - mScroll.viewport.rect.height;
		mScroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(mScroll.content.anchoredPosition.y - amount * 55f, 0f, max));
		return true;
	}

	public void Hide(ModPanelHoverTarget source = null)
	{
		if (!(source != null) || !(owner != source))
		{
			owner = null;
			pointerEvent = null;
			if (mPanel != null)
			{
				mPanel.gameObject.SetActive(value: false);
			}
		}
	}

	private void OnDisable()
	{
		Hide();
	}
}
