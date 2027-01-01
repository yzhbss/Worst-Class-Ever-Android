using System;
using UnityEngine;
using UnityEngine.UI;

public class UIWindow : UICtrl
{
	public bool isFullScreen;

	public bool isShowAnim;

	protected Action openAction;

	protected Action closeAction;

	protected Canvas canvas;

	protected GraphicRaycaster raycast;

	[SerializeField]
	protected int mOpenUISoundID = 1034;

	[SerializeField]
	protected int mCloseUISoundID = 1035;

	public GameObject defaultSelectedObject;

	public CanvasGroup canvasGroup;

	private IUIParam mUIParam;

	public EUIWindowType m_WindowType { get; protected set; }

	public ECanvasOrderType m_CanvasOrder { get; protected set; }

	public bool isCloseAnimPlayed { get; private set; }

	public void SetUIParam(IUIParam param)
	{
		mUIParam = param;
	}

	protected override void Initialize()
	{
		base.Initialize();
		canvas = GetComponent<Canvas>();
		canvasGroup = base.gameObject.GetOrAddComponent<CanvasGroup>();
	}

	protected override void OnActive()
	{
		isCloseAnimPlayed = false;
		base.OnActive();
		OnActive(mUIParam);
		PlayOpenAnim();
		PlayOpenUISound();
	}

	protected virtual void OnActive(IUIParam param)
	{
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		PlayCloseUISound();
		isCloseAnimPlayed = false;
	}

	public virtual void CloseWindow()
	{
		if (base.isActiveAndEnabled)
		{
			PlayCloseAnim();
		}
	}

	public int GetCanvasOrder()
	{
		if (canvas == null)
		{
			canvas = GetComponent<Canvas>();
		}
		return canvas.sortingOrder;
	}

	protected virtual void PlayOpenAnim()
	{
		if (!isShowAnim)
		{
			OnOpenAnimPlayComplete();
			return;
		}
		if (raycast == null)
		{
			raycast = GetComponent<GraphicRaycaster>();
		}
		if ((bool)raycast)
		{
			raycast.enabled = false;
		}
		PlayAnim("Open", OnOpenAnimPlayComplete);
	}

	protected virtual void PlayOpenUISound()
	{
		if (mOpenUISoundID > 0)
		{
			_ = m_CanvasOrder;
			_ = 500;
		}
	}

	protected virtual void PlayCloseUISound()
	{
		if (mCloseUISoundID > 0)
		{
			_ = m_CanvasOrder;
			_ = 500;
		}
	}

	protected virtual void OnOpenAnimPlayComplete()
	{
		if (raycast == null)
		{
			raycast = GetComponent<GraphicRaycaster>();
		}
		if ((bool)raycast)
		{
			raycast.enabled = true;
		}
		if (openAction != null)
		{
			openAction();
			openAction = null;
		}
		TrySetDefaultSelect();
		MsgCenter.Broadcast(201, (int)m_WindowType);
	}

	protected virtual void PlayCloseAnim()
	{
		if (!isShowAnim)
		{
			OnCloseAnimPlayComplete();
			return;
		}
		if (raycast == null)
		{
			raycast = GetComponent<GraphicRaycaster>();
		}
		if ((bool)raycast)
		{
			raycast.enabled = false;
		}
		PlayAnim("Close", OnCloseAnimPlayComplete);
	}

	protected virtual void OnCloseAnimPlayComplete()
	{
		isCloseAnimPlayed = true;
		if (raycast == null)
		{
			raycast = GetComponent<GraphicRaycaster>();
		}
		if ((bool)raycast)
		{
			raycast.enabled = true;
		}
		if (closeAction != null)
		{
			closeAction();
			closeAction = null;
		}
		SingletonT<UIManager>.Instance.CloseUI(m_WindowType);
	}

	public virtual void UIBack()
	{
		CloseWindow();
	}

	public virtual void TrySetDefaultSelect()
	{
		if (!SingletonT<UIManager>.Instance.isInIgnoreList(m_WindowType))
		{
			GameObject gameObject = FindDefaultSelectable();
			if (gameObject != null)
			{
				SingletonT<UIManager>.Instance.AddSelectObject(m_WindowType, gameObject);
			}
		}
	}

	public virtual GameObject FindDefaultSelectable()
	{
		if (defaultSelectedObject != null && CanSelect(defaultSelectedObject.GetComponent<Selectable>()))
		{
			return defaultSelectedObject;
		}
		Selectable[] componentsInChildren = GetComponentsInChildren<Selectable>();
		foreach (Selectable selectable in componentsInChildren)
		{
			if (CanSelect(selectable))
			{
				return selectable.gameObject;
			}
		}
		return null;
		static bool CanSelect(Selectable item)
		{
			if (item != null && item.isActiveAndEnabled && item.IsInteractable())
			{
				return item.navigation.mode != Navigation.Mode.None;
			}
			return false;
		}
	}
}
