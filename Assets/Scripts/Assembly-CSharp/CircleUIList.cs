using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class CircleUIList : MonoBehaviour
{
	public enum EUIListType
	{
		Vertical = 0,
		Horizontal = 1,
		VerticalGrid = 2,
		HorizontalGrid = 3
	}

	public delegate object OnBindItemDelegate(GameObject itemObject);

	public delegate void OnItemSelectedDelegate(CircleUIListItem item);

	public delegate void OnItemUpdateDelegate(CircleUIListItem item);

	public delegate void OnItemRecycleDelegate(CircleUIListItem item);

	[HideInInspector]
	public OnBindItemDelegate OnBindItem;

	[HideInInspector]
	public OnItemSelectedDelegate OnItemSelected;

	[HideInInspector]
	public OnItemRecycleDelegate OnItemRecycle;

	[HideInInspector]
	public OnItemUpdateDelegate OnItemUpdate;

	private bool mIsInitialized;

	[SerializeField]
	private EUIListType mListType = EUIListType.Horizontal;

	[SerializeField]
	private bool mIsAlwaysDisptachSelectEvt = true;

	[SerializeField]
	private bool mAutoCenteredElements;

	[SerializeField]
	[Tooltip("仅纵向列表生效：第一项固定在底部，后续项向上排列，优先于自动居中。")]
	private bool mBottomToTop;

	private string mExternalElementPrefabPath;

	private List<CircleUIListItem> mElementScripts;

	private List<CircleUIListItem> mUnUsedElementScripts;

	private ScrollRect mScrollRect;

	private Scrollbar mScrollBar;

	private Vector2 mScrollAreaSize;

	[SerializeField]
	private GameObject mElementTemplate;

	private GameObject mContent;

	private Vector2 mContentSize;

	private Vector2 mItemTotalSize;

	private RectTransform mContentRectTransform;

	private string mElementName;

	private Vector2 mElementDefaultSize;

	private List<STRect> mElementsRect;

	private int mElementAmount;

	[SerializeField]
	private float mElementLayoutOffset;

	[SerializeField]
	private Vector2 mElementPadding;

	[SerializeField]
	private Vector2 mElementSpacing;

	private int mSelectedElementIndex = -1;

	private int mLastSelectedElementIndex = -1;

	private Vector2 mLastContentPosition;

	private Vector2 mScrollValue;

	[SerializeField]
	private GameObject mZeroTipGo;

	private bool IsBottomToTop
	{
		get
		{
			if (mBottomToTop)
			{
				return mListType == EUIListType.Vertical;
			}
			return false;
		}
	}

	public void Initialize()
	{
		if (mIsInitialized)
		{
			return;
		}
		mIsInitialized = true;
		mSelectedElementIndex = -1;
		mLastSelectedElementIndex = -1;
		if (mScrollRect == null)
		{
			mScrollRect = base.gameObject.GetComponentInChildren<ScrollRect>();
		}
		if (mScrollRect == null)
		{
			Debug.LogError("mScrollRect is null");
			return;
		}
		RectTransform rectTransform = mScrollRect.transform as RectTransform;
		if (IsBottomToTop && mScrollRect.viewport != null)
		{
			rectTransform = mScrollRect.viewport;
		}
		mScrollAreaSize = new Vector2(rectTransform.rect.width, rectTransform.rect.height);
		mContent = mScrollRect.content.gameObject;
		if (mScrollBar == null)
		{
			mScrollBar = GetComponentInChildren<Scrollbar>();
		}
		if (mListType == EUIListType.Vertical || mListType == EUIListType.VerticalGrid)
		{
			if (mScrollBar != null)
			{
				mScrollBar.direction = Scrollbar.Direction.BottomToTop;
			}
			mScrollRect.horizontal = false;
			mScrollRect.vertical = true;
			mScrollRect.horizontalScrollbar = null;
			mScrollRect.verticalScrollbar = mScrollBar;
		}
		else if (mListType == EUIListType.Horizontal || mListType == EUIListType.HorizontalGrid)
		{
			if (mScrollBar != null)
			{
				mScrollBar.direction = Scrollbar.Direction.LeftToRight;
			}
			mScrollRect.horizontal = true;
			mScrollRect.vertical = false;
			mScrollRect.horizontalScrollbar = mScrollBar;
			mScrollRect.verticalScrollbar = null;
		}
		mElementScripts = new List<CircleUIListItem>();
		mUnUsedElementScripts = new List<CircleUIListItem>();
		mElementsRect = new List<STRect>();
		CircleUIListItem circleUIListItem;
		if (mElementTemplate != null)
		{
			circleUIListItem = mElementTemplate.GetComponent<CircleUIListItem>();
			if (circleUIListItem == null)
			{
				Debug.LogError("mElementTemplate 上面要挂载 CircleUIListItem");
			}
			circleUIListItem.Initialize();
			mElementName = mElementTemplate.name;
			mElementDefaultSize = circleUIListItem.DefaultSize;
			mElementTemplate.name = mElementName + "_Template";
			if (mElementTemplate != null)
			{
				mElementTemplate.name = mElementName + "_Template";
			}
		}
		else
		{
			circleUIListItem = GetComponentInChildren<CircleUIListItem>();
			if (circleUIListItem == null)
			{
				Debug.LogError("item is nil");
				return;
			}
			circleUIListItem.Initialize();
			mElementTemplate = circleUIListItem.gameObject;
			mElementName = circleUIListItem.gameObject.name;
			mElementDefaultSize = circleUIListItem.DefaultSize;
			mElementTemplate.name = mElementName + "_Template";
			if (mElementTemplate != null)
			{
				mElementTemplate.name = mElementName + "_Template";
			}
		}
		if (mElementTemplate == null || circleUIListItem == null)
		{
			return;
		}
		if (circleUIListItem.UseSetActiveForDisplay)
		{
			mElementTemplate.SetActive(value: false);
		}
		else
		{
			if (!mElementTemplate.activeSelf)
			{
				mElementTemplate.SetActive(value: true);
			}
			CanvasGroup canvasGroup = mElementTemplate.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = mElementTemplate.AddComponent<CanvasGroup>();
			}
			canvasGroup.alpha = 0f;
			canvasGroup.blocksRaycasts = false;
		}
		if (!(mContent == null))
		{
			mContentRectTransform = mContent.transform as RectTransform;
			if (mContentRectTransform != null)
			{
				mContentRectTransform.pivot = new Vector2(0f, 1f);
				mContentRectTransform.anchorMin = new Vector2(0f, 1f);
				mContentRectTransform.anchorMax = new Vector2(0f, 1f);
				mContentRectTransform.anchoredPosition = Vector2.zero;
				mContentRectTransform.localRotation = Quaternion.identity;
				mContentRectTransform.localScale = Vector3.one;
				mLastContentPosition = mContentRectTransform.anchoredPosition;
			}
			if (IsBottomToTop)
			{
				mContentSize = Vector2.zero;
			}
			SetElementAmount(mElementAmount);
		}
	}

	public void UnInitialize()
	{
		mIsInitialized = false;
		ClearData();
	}

	public void ClearData()
	{
		OnBindItem = null;
		OnItemUpdate = null;
		OnItemSelected = null;
		OnItemRecycle = null;
		mSelectedElementIndex = -1;
		mLastSelectedElementIndex = -1;
	}

	public void Update()
	{
		if (mIsInitialized && base.gameObject.activeInHierarchy)
		{
			UpdateElementsScroll();
			DetectScroll();
		}
	}

	private void DetectScroll()
	{
		if (mContentRectTransform.anchoredPosition != mLastContentPosition)
		{
			if (mListType == EUIListType.Horizontal || mListType == EUIListType.HorizontalGrid)
			{
				float x = ((mContentSize.x != mScrollAreaSize.x) ? (mContentRectTransform.anchoredPosition.x / (mContentSize.x - mScrollAreaSize.x)) : 0f);
				OnScrollValueChanged(new Vector2(x, 0f));
			}
			else if (mListType == EUIListType.Vertical || mListType == EUIListType.VerticalGrid)
			{
				float y = ((mContentSize.y != mScrollAreaSize.y) ? (mContentRectTransform.anchoredPosition.y / (mContentSize.y - mScrollAreaSize.y)) : 0f);
				OnScrollValueChanged(new Vector2(0f, y));
			}
			mLastContentPosition = mContentRectTransform.anchoredPosition;
		}
	}

	private void OnScrollValueChanged(Vector2 value)
	{
		mScrollValue = value;
	}

	private void UpdateElementsScroll()
	{
		int num = 0;
		while (num < mElementScripts.Count)
		{
			if (!IsRectInScrollArea(ref mElementScripts[num].Rect))
			{
				RecycleElement(mElementScripts[num], disableElement: true);
			}
			else
			{
				num++;
			}
		}
		for (int i = 0; i < mElementAmount; i++)
		{
			if (i >= mElementsRect.Count)
			{
				continue;
			}
			STRect rect = mElementsRect[i];
			if (!IsRectInScrollArea(ref rect))
			{
				continue;
			}
			bool flag = false;
			for (int j = 0; j < mElementScripts.Count; j++)
			{
				if (mElementScripts[j].Index == i)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				CreateElement(i, ref rect);
			}
		}
	}

	public void SetElementAmount(int elementAmount, bool forceSetScroll = false)
	{
		if (mElementAmount < 0)
		{
			mElementAmount = 0;
		}
		mElementAmount = elementAmount;
		if (mZeroTipGo != null)
		{
			mZeroTipGo.gameObject.SetActive(mElementAmount <= 0);
		}
		RecycleElement(disableElement: false);
		ProcessElements(forceSetScroll);
		ProcessUnUsedElement();
	}

	public void SelectElement(int index, bool invokeItemSelect = true)
	{
		mLastSelectedElementIndex = mSelectedElementIndex;
		mSelectedElementIndex = index;
		if (mSelectedElementIndex == mLastSelectedElementIndex && !mIsAlwaysDisptachSelectEvt)
		{
			return;
		}
		if (mLastSelectedElementIndex >= 0)
		{
			CircleUIListItem element = GetElement(mLastSelectedElementIndex);
			if (element != null)
			{
				element.ChangeDisplay(selected: false);
			}
		}
		if (mSelectedElementIndex >= 0)
		{
			CircleUIListItem element2 = GetElement(mSelectedElementIndex);
			if (element2 != null)
			{
				element2.ChangeDisplay(selected: true);
			}
			if (invokeItemSelect)
			{
				OnItemSelected?.Invoke(element2);
			}
		}
	}

	private STRect GetElementRect(int index)
	{
		if (index >= 0 && index < mElementAmount)
		{
			return mElementsRect[index];
		}
		return default;
	}

	public void EnsureElementVisable(int index)
	{
		if (mListType == EUIListType.Vertical || mListType == EUIListType.VerticalGrid)
		{
			STRect elementRect = GetElementRect(index);
			float y = (IsBottomToTop ? Mathf.Clamp((float)(-elementRect.Bottom) - mScrollAreaSize.y, 0f, Mathf.Max(0f, mContentSize.y - mScrollAreaSize.y)) : ((float)(-elementRect.Top)));
			mContentRectTransform.anchoredPosition = new Vector2(mContentRectTransform.anchoredPosition.x, y);
		}
		else if (mListType == EUIListType.Horizontal || mListType == EUIListType.HorizontalGrid)
		{
			STRect elementRect2 = GetElementRect(index);
			mContentRectTransform.anchoredPosition = new Vector2(-elementRect2.Left, mContentRectTransform.anchoredPosition.y);
		}
	}

	public void RevealVerticalElement(int index)
	{
		if (index >= 0 && index < mElementAmount)
		{
			STRect sTRect = mElementsRect[index];
			Vector2 anchoredPosition = mContentRectTransform.anchoredPosition;
			float num = ((mScrollRect.viewport != null) ? mScrollRect.viewport.rect.height : mScrollAreaSize.y);
			float num2 = -sTRect.Top;
			float num3 = -sTRect.Bottom;
			if (anchoredPosition.y > num2)
			{
				anchoredPosition.y = num2;
			}
			else if (anchoredPosition.y + num < num3)
			{
				anchoredPosition.y = num3 - num;
			}
			anchoredPosition.y = Mathf.Clamp(anchoredPosition.y, 0f, Mathf.Max(0f, mContentSize.y - num));
			mScrollRect.StopMovement();
			mContentRectTransform.anchoredPosition = anchoredPosition;
			UpdateElementsScroll();
		}
	}

	private CircleUIListItem GetElement(int index)
	{
		if (index >= 0 && index < mElementAmount)
		{
			for (int i = 0; i < mElementScripts.Count; i++)
			{
				if (mElementScripts[i].Index == index)
				{
					return mElementScripts[i];
				}
			}
		}
		return null;
	}

	private void RecycleElement(bool disableElement)
	{
		if (mElementScripts == null)
		{
			return;
		}
		while (mElementScripts.Count > 0)
		{
			CircleUIListItem circleUIListItem = mElementScripts[0];
			mElementScripts.RemoveAt(0);
			if (disableElement)
			{
				circleUIListItem.Disable();
			}
			if (OnItemRecycle != null)
			{
				OnItemRecycle(circleUIListItem);
			}
			mUnUsedElementScripts.Add(circleUIListItem);
		}
	}

	private void RecycleElement(CircleUIListItem elementScript, bool disableElement)
	{
		if (disableElement)
		{
			elementScript.Disable();
		}
		if (OnItemRecycle != null)
		{
			OnItemRecycle(elementScript);
		}
		mElementScripts.Remove(elementScript);
		mUnUsedElementScripts.Add(elementScript);
	}

	private void ProcessElements(bool forceSetScroll)
	{
		if (IsBottomToTop)
		{
			ProcessBottomToTopElements(forceSetScroll);
			return;
		}
		mContentSize = Vector2.zero;
		mItemTotalSize = Vector2.zero;
		Vector2 offset = Vector2.zero;
		if (mListType == EUIListType.Vertical || mListType == EUIListType.VerticalGrid)
		{
			offset.y += mElementLayoutOffset;
		}
		else
		{
			offset.x += mElementLayoutOffset;
		}
		offset.x += mElementPadding.x;
		offset.y -= mElementPadding.y;
		for (int i = 0; i < mElementAmount; i++)
		{
			STRect rect = LayoutElement(ref mContentSize, ref mItemTotalSize, ref offset);
			if (i < mElementsRect.Count)
			{
				mElementsRect[i] = rect;
			}
			else
			{
				mElementsRect.Add(rect);
			}
			if (IsRectInScrollArea(ref rect))
			{
				CreateElement(i, ref rect);
			}
		}
		if (mListType == EUIListType.Vertical || mListType == EUIListType.VerticalGrid)
		{
			mContentSize.y += mElementPadding.y;
			mItemTotalSize.y += mElementPadding.y;
		}
		else
		{
			mContentSize.x += mElementPadding.x;
			mItemTotalSize.x += mElementPadding.x;
		}
		ResizeContent(ref mContentSize, resetPosition: false, forceSetScroll);
	}

	private void ProcessBottomToTopElements(bool forceSetScroll)
	{
		float num = Mathf.Max(0f, mContentSize.y - mScrollAreaSize.y - mContentRectTransform.anchoredPosition.y);
		mContentSize = Vector2.zero;
		mItemTotalSize = Vector2.zero;
		Vector2 offset = new Vector2(mElementPadding.x, mElementLayoutOffset - mElementPadding.y);
		for (int i = 0; i < mElementAmount; i++)
		{
			STRect sTRect = LayoutElement(ref mContentSize, ref mItemTotalSize, ref offset);
			if (i < mElementsRect.Count)
			{
				mElementsRect[i] = sTRect;
			}
			else
			{
				mElementsRect.Add(sTRect);
			}
		}
		mContentSize.y += mElementPadding.y;
		mItemTotalSize.y += mElementPadding.y;
		int num2 = Mathf.FloorToInt(Mathf.Max(mScrollAreaSize.y, mContentSize.y));
		ResizeContent(ref mContentSize, resetPosition: false, forceSetScroll);
		float y = Mathf.Max(0f, mContentSize.y - mScrollAreaSize.y - num);
		mScrollRect.StopMovement();
		mContentRectTransform.anchoredPosition = new Vector2(0f, y);
		if (!forceSetScroll)
		{
			mScrollRect.enabled = mContentSize.x > mScrollAreaSize.x || mContentSize.y > mScrollAreaSize.y;
		}
		for (int j = 0; j < mElementAmount; j++)
		{
			STRect rect = mElementsRect[j];
			rect.Top = -num2 - rect.Bottom;
			rect.Bottom = rect.Top - rect.Height;
			rect.Center = new Vector2(rect.Center.x, (float)rect.Top - (float)rect.Height * 0.5f);
			mElementsRect[j] = rect;
			if (IsRectInScrollArea(ref rect))
			{
				CreateElement(j, ref rect);
			}
		}
	}

	private void ProcessUnUsedElement()
	{
		if (mUnUsedElementScripts != null && mUnUsedElementScripts.Count > 0)
		{
			for (int i = 0; i < mUnUsedElementScripts.Count; i++)
			{
				mUnUsedElementScripts[i].Disable();
			}
		}
	}

	private void ResizeContent(ref Vector2 size, bool resetPosition, bool forceSetScroll)
	{
		if (mContentSize.x > mScrollAreaSize.x || mContentSize.y > mScrollAreaSize.y)
		{
			if (!mScrollRect.enabled && !forceSetScroll)
			{
				mScrollRect.enabled = true;
			}
		}
		else if ((double)Mathf.Abs(mContentRectTransform.anchoredPosition.x) < 0.001 && (double)Mathf.Abs(mContentRectTransform.anchoredPosition.y) < 0.001 && mScrollRect.enabled && !forceSetScroll)
		{
			mScrollRect.enabled = false;
		}
		float x = 0f;
		float y = 0f;
		if (mAutoCenteredElements && !IsBottomToTop)
		{
			if (mListType == EUIListType.Vertical && size.y < mScrollAreaSize.y)
			{
				y = (size.y - mScrollAreaSize.y) / 2f;
			}
			else if (mListType == EUIListType.Horizontal && size.x < mScrollAreaSize.x)
			{
				x = (mScrollAreaSize.x - size.x) / 2f;
			}
			else if (mListType == EUIListType.VerticalGrid && size.x < mScrollAreaSize.x)
			{
				x = (mScrollAreaSize.x - size.x) / 2f;
			}
		}
		if (size.x < mScrollAreaSize.x)
		{
			size.x = mScrollAreaSize.x;
		}
		if (size.y < mScrollAreaSize.y)
		{
			size.y = mScrollAreaSize.y;
		}
		if (mContentRectTransform != null)
		{
			mContentRectTransform.sizeDelta = size;
			if (resetPosition)
			{
				mContentRectTransform.anchoredPosition = Vector2.zero;
			}
			if (mAutoCenteredElements && !IsBottomToTop)
			{
				mContentRectTransform.anchoredPosition = new Vector2(x, y);
			}
		}
	}

	private bool IsRectInScrollArea(ref STRect rect)
	{
		Vector2 zero = Vector2.zero;
		zero.x = mContentRectTransform.anchoredPosition.x + (float)rect.Left;
		zero.y = mContentRectTransform.anchoredPosition.y + (float)rect.Top;
		if (zero.x + (float)rect.Width >= 0f && zero.x <= mScrollAreaSize.x)
		{
			if (zero.y - (float)rect.Height <= 0f)
			{
				return zero.y >= 0f - mScrollAreaSize.y;
			}
			return false;
		}
		return false;
	}

	private STRect LayoutElement(ref Vector2 contentSize, ref Vector2 itemTotalSize, ref Vector2 offset)
	{
		STRect result = default;
		result.Width = (int)mElementDefaultSize.x;
		result.Height = (int)mElementDefaultSize.y;
		result.Left = (int)offset.x;
		result.Top = (int)offset.y;
		result.Right = result.Left + result.Width;
		result.Bottom = result.Top - result.Height;
		result.Center = new Vector2((float)result.Left + (float)result.Width * 0.5f, (float)result.Top - (float)result.Height * 0.5f);
		if ((float)result.Right > contentSize.x)
		{
			contentSize.x = result.Right;
			itemTotalSize.x = result.Right;
		}
		if ((float)(-result.Bottom) > contentSize.y)
		{
			contentSize.y = -result.Bottom;
			itemTotalSize.y = -result.Bottom;
		}
		switch (mListType)
		{
		case EUIListType.Vertical:
			offset.y -= (float)result.Height + mElementSpacing.y;
			return result;
		case EUIListType.Horizontal:
			offset.x += (float)result.Width + mElementSpacing.x;
			return result;
		case EUIListType.VerticalGrid:
			offset.x += (float)result.Width + mElementSpacing.x;
			if (offset.x + (float)result.Width > mScrollAreaSize.x)
			{
				offset.x = mElementPadding.x;
				offset.y -= (float)result.Height + mElementSpacing.y;
			}
			return result;
		case EUIListType.HorizontalGrid:
			offset.y -= (float)result.Height + mElementSpacing.y;
			if (0f - offset.y + (float)result.Height > mScrollAreaSize.y)
			{
				offset.y = mElementPadding.y;
				offset.x += (float)result.Width + mElementSpacing.x;
			}
			return result;
		default:
			return result;
		}
	}

	private GameObject InstantiateElement(GameObject gameObject)
	{
		GameObject gameObject2 = Object.Instantiate(gameObject);
		if (gameObject2 != null)
		{
			gameObject2.transform.SetParent(gameObject2.transform.parent);
		}
		RectTransform rectTransform = gameObject.transform as RectTransform;
		RectTransform rectTransform2 = gameObject2.transform as RectTransform;
		if (rectTransform != null && rectTransform2 != null)
		{
			rectTransform2.pivot = rectTransform.pivot;
			rectTransform2.anchorMin = rectTransform.anchorMin;
			rectTransform2.anchorMax = rectTransform.anchorMax;
			rectTransform2.offsetMin = rectTransform.offsetMin;
			rectTransform2.offsetMax = rectTransform.offsetMax;
			rectTransform2.localPosition = rectTransform.localPosition;
			rectTransform2.localRotation = rectTransform.localRotation;
			rectTransform2.localScale = rectTransform.localScale;
		}
		return gameObject2;
	}

	private CircleUIListItem CreateElement(int index, ref STRect rect)
	{
		CircleUIListItem circleUIListItem = null;
		if (mUnUsedElementScripts.Count > 0)
		{
			circleUIListItem = mUnUsedElementScripts[0];
			mUnUsedElementScripts.RemoveAt(0);
		}
		else if (mElementTemplate != null)
		{
			GameObject obj = InstantiateElement(mElementTemplate);
			obj.transform.SetParent(mContent.transform);
			obj.transform.localScale = Vector3.one;
			obj.transform.SetLocalPositionZ(0f);
			circleUIListItem = obj.GetComponent<CircleUIListItem>();
		}
		if (circleUIListItem != null)
		{
			if (OnBindItem != null && circleUIListItem.gameObjectBindScript == null)
			{
				circleUIListItem.gameObjectBindScript = OnBindItem(circleUIListItem.gameObject);
			}
			circleUIListItem.Initialize();
			circleUIListItem.Enable(this, index, ref rect, IsSelectedIndex(index));
			mElementScripts.Add(circleUIListItem);
			OnItemUpdate?.Invoke(circleUIListItem);
		}
		return circleUIListItem;
	}

	public Vector2 GetItemTotalSize()
	{
		return mItemTotalSize;
	}

	private bool IsSelectedIndex(int index)
	{
		return mSelectedElementIndex == index;
	}
}
