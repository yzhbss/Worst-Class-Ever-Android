using UnityEngine;
using UnityEngine.EventSystems;

public class CircleUIListItem : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
{
	[HideInInspector]
	public int Index;

	public STRect Rect;

	public object gameObjectBindScript;

	private CanvasGroup mCanvasGroup;

	[HideInInspector]
	public Vector2 DefaultSize;

	public bool UseSetActiveForDisplay = true;

	[HideInInspector]
	public CircleUIList mComUIListScript;

	private bool mIsInitialized;

	[SerializeField]
	private GameObject mSelectedGo;

	[SerializeField]
	private GameObject mUnSelectedGo;

	public void Initialize()
	{
		if (mIsInitialized)
		{
			return;
		}
		mIsInitialized = true;
		if (!UseSetActiveForDisplay)
		{
			mCanvasGroup = base.gameObject.GetComponent<CanvasGroup>();
			if (mCanvasGroup == null)
			{
				base.gameObject.AddComponent<CanvasGroup>();
			}
		}
		DefaultSize = GetDefaultSize();
		InitRectTransform();
		if (mSelectedGo != null)
		{
			mSelectedGo.gameObject.SetActive(value: false);
		}
		if (mUnSelectedGo != null)
		{
			mUnSelectedGo.gameObject.SetActive(value: true);
		}
	}

	public void ChangeDisplay(bool selected)
	{
		if (mSelectedGo != null)
		{
			mSelectedGo.gameObject.SetActive(selected);
		}
		if (mUnSelectedGo != null)
		{
			mUnSelectedGo.gameObject.SetActive(!selected);
		}
	}

	public void Enable(CircleUIList comUiListScript, int index, ref STRect rect, bool selected)
	{
		mComUIListScript = comUiListScript;
		Index = index;
		if (UseSetActiveForDisplay)
		{
			base.gameObject.SetActive(value: true);
		}
		else
		{
			mCanvasGroup.alpha = 1f;
			mCanvasGroup.blocksRaycasts = true;
		}
		SetRect(ref rect);
		ChangeDisplay(selected);
	}

	public void ReName(string name, int index)
	{
		base.gameObject.name = name + "_" + index;
	}

	public void Disable()
	{
		if (UseSetActiveForDisplay)
		{
			base.gameObject.SetActive(value: false);
			return;
		}
		mCanvasGroup.alpha = 0f;
		mCanvasGroup.blocksRaycasts = false;
	}

	private Vector2 GetDefaultSize()
	{
		return new Vector2(((RectTransform)base.gameObject.transform).rect.width, ((RectTransform)base.gameObject.transform).rect.height);
	}

	private void InitRectTransform()
	{
		RectTransform obj = base.gameObject.transform as RectTransform;
		obj.anchorMin = new Vector2(0f, 1f);
		obj.anchorMax = new Vector2(0f, 1f);
		obj.pivot = new Vector2(0f, 1f);
		obj.sizeDelta = DefaultSize;
		obj.localRotation = Quaternion.identity;
		obj.localScale = Vector3.one;
	}

	private void SetRect(ref STRect rect)
	{
		Rect = rect;
		RectTransform rectTransform = base.gameObject.transform as RectTransform;
		if (rectTransform != null)
		{
			rectTransform.sizeDelta = new Vector2(rect.Width, rect.Height);
			rectTransform.anchoredPosition = new Vector2(rect.Left, rect.Top);
		}
	}

	public void OnPointerClick(PointerEventData eventData)
	{
		if (!(mSelectedGo == null) && mComUIListScript != null)
		{
			mComUIListScript.SelectElement(Index);
		}
	}
}
