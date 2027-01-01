using System;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UILableCtrl : UICtrl, IPointerClickHandler, IEventSystemHandler, IPointerEnterHandler, IPointerExitHandler, ISelectHandler, IDeselectHandler, ISubmitHandler
{
	public Image m_Icon;

	public Image m_ImgSelect;

	public Text m_TextName;

	public GameObject m_LockObj;

	public GameObject borderObj;

	public bool m_CanSelect = true;

	public bool highLightOnMouseEnter;

	private bool _showBorderOnMouseIn = true;

	public Action<UILableCtrl> m_OnClick;

	private Action<UILableCtrl> m_OnRightClick;

	private Action<UILableCtrl> m_OnMouseEnter;

	private Action<UILableCtrl> m_OnMouseExit;

	private SelectableEx selectComp;

	private bool m_IsHovering;

	public int Index { get; private set; }

	public bool m_bSelect { get; private set; }

	public bool m_Locked { get; private set; }

	protected override void Initialize()
	{
		base.Initialize();
		if (selectComp == null && m_CanSelect)
		{
			selectComp = base.gameObject.GetOrAddComponent<SelectableEx>();
			if (selectComp == null)
			{
				return;
			}
			selectComp.interactable = true;
			selectComp.transition = Selectable.Transition.None;
		}
		if (highLightOnMouseEnter)
		{
			SetOnMouseEnter(ShowSelectHighlight);
			SetOnMouseExit(HideSelectHighlight);
		}
	}

	protected override void OnActive()
	{
		base.OnActive();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		m_Locked = false;
		m_bSelect = false;
		m_IsHovering = false;
	}

	public void SetIndex(int idx)
	{
		Index = idx;
	}

	public void SetID(int id)
	{
		base.m_ID = id;
	}

	public void SetUID(ulong uid)
	{
		base.m_uID = uid;
	}

	public void SetSelectableActive(bool active)
	{
		m_CanSelect = active;
		if (selectComp != null)
		{
			selectComp.interactable = active;
		}
	}

	public void SetOnClick(Action<UILableCtrl> act)
	{
		m_OnClick = act;
	}

	public void SetOnRightClick(Action<UILableCtrl> act)
	{
		m_OnRightClick = act;
	}

	public void SetOnMouseEnter(Action<UILableCtrl> act)
	{
		m_OnMouseEnter = act;
	}

	public void SetOnMouseExit(Action<UILableCtrl> act)
	{
		m_OnMouseExit = act;
	}

	public virtual void OnPointerEnter(PointerEventData eventData)
	{
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			return;
		}
		bool num = !m_IsHovering;
		m_IsHovering = true;
		if (num)
		{
			UIAudio.PlayHoverSfx(base.gameObject);
		}
		if (m_OnMouseEnter != null)
		{
			m_OnMouseEnter(this);
		}
		if (_showBorderOnMouseIn)
		{
			SetBorderObjState(state: true);
		}
		if (m_CanSelect)
		{
			UIWindow componentInParent = GetComponentInParent<UIWindow>();
			if (componentInParent != null && selectComp != null && selectComp.IsInteractable())
			{
				SingletonT<UIManager>.Instance.SwitchSelectObject(componentInParent.m_WindowType, base.gameObject);
			}
		}
	}

	public virtual void OnPointerExit(PointerEventData eventData)
	{
		m_IsHovering = false;
		if (InputManager.currentControllerType != ControllerType.Joystick || !(EventSystem.current?.currentSelectedGameObject == base.gameObject))
		{
			if (m_OnMouseExit != null)
			{
				m_OnMouseExit(this);
			}
			if (_showBorderOnMouseIn)
			{
				SetBorderObjState(state: false);
			}
		}
	}

	public virtual void SetBorderObjState(bool state)
	{
		if (borderObj != null)
		{
			borderObj.SafeSetActive(state);
		}
	}

	public virtual void OnPointerClick(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left || eventData.button == PointerEventData.InputButton.Middle)
		{
			if (m_OnClick != null)
			{
				m_OnClick(this);
			}
		}
		else if (eventData.button == PointerEventData.InputButton.Right)
		{
			if (m_OnRightClick != null)
			{
				m_OnRightClick(this);
			}
			else if (m_OnClick != null)
			{
				m_OnClick(this);
			}
		}
		OnPointerEnter(eventData);
	}

	public virtual void OnSelect(BaseEventData eventData)
	{
		if (InputManager.currentControllerType != ControllerType.Joystick)
		{
			return;
		}
		if (m_OnMouseEnter != null)
		{
			m_OnMouseEnter(this);
		}
		if (_showBorderOnMouseIn)
		{
			SetBorderObjState(state: true);
		}
		if (m_CanSelect)
		{
			UIWindow componentInParent = GetComponentInParent<UIWindow>();
			if (componentInParent != null)
			{
				SingletonT<UIManager>.Instance.SwitchSelectObject(componentInParent.m_WindowType, base.gameObject);
			}
		}
	}

	public virtual void OnDeselect(BaseEventData eventData)
	{
		if (m_OnMouseExit != null)
		{
			m_OnMouseExit(this);
		}
		if (_showBorderOnMouseIn)
		{
			SetBorderObjState(state: false);
		}
	}

	public virtual void OnSubmit(BaseEventData eventData)
	{
		if (m_OnClick != null)
		{
			m_OnClick(this);
		}
	}

	public virtual void Clear()
	{
		SetName(string.Empty);
		SetIcon(null);
		ShowIcon(show: false);
		ShowNameText(show: false);
		SetBorderObjState(state: false);
		SetIconColor(Color.white);
		SetNameColor(Color.white);
		SetIconFillAmount(1f);
		base.m_ID = 0;
		base.m_uID = 0uL;
	}

	public void SetIcon(Sprite sprite)
	{
		if (m_Icon != null)
		{
			m_Icon.sprite = sprite;
		}
	}

	public void SetIcon(string file, EUIAtlasType atlas)
	{
		if (m_Icon != null)
		{
			m_Icon.sprite = SingletonT<UIManager>.Instance.GetSpriteFromAtlas(file, atlas);
		}
	}

	public void SetIconColor(Color color)
	{
		if (m_Icon != null)
		{
			m_Icon.color = color;
		}
	}

	public void SetNameColor(Color color)
	{
		if (m_TextName != null)
		{
			m_TextName.color = color;
		}
	}

	public void SetIconFillAmount(float fill)
	{
		if (m_Icon != null)
		{
			m_Icon.fillAmount = fill;
		}
	}

	public void ShowIcon(bool show)
	{
		if (m_Icon != null && m_Icon.gameObject.activeSelf != show)
		{
			m_Icon.gameObject.SetActive(show);
		}
	}

	public void ShowNameText(bool show)
	{
		if (m_TextName != null && m_TextName.gameObject.activeSelf != show)
		{
			m_TextName.gameObject.SetActive(show);
		}
	}

	public void SetName(string desc)
	{
		if (m_TextName != null)
		{
			m_TextName.SetLocalizedContent(desc);
		}
	}

	public void SetSelect(bool value)
	{
		if (m_ImgSelect != null && m_ImgSelect.gameObject.activeSelf != value)
		{
			m_ImgSelect.gameObject.SetActive(value);
		}
		m_bSelect = value;
	}

	public void SetLocked(bool locked)
	{
		if (m_LockObj != null)
		{
			m_LockObj.SetActive(locked);
		}
		m_Locked = locked;
	}

	public bool IsLocked()
	{
		return m_Locked;
	}

	public void ShowSelectHighlight(UILableCtrl ctrl)
	{
		m_ImgSelect.SafeSetActive(active: true);
	}

	public void HideSelectHighlight(UILableCtrl ctrl)
	{
		m_ImgSelect.SafeSetActive(active: false);
	}
}
