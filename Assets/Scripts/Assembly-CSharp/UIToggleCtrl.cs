using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class UIToggleCtrl : UICtrl, IPointerClickHandler, IEventSystemHandler, ISubmitHandler
{
	public GameObject objNormal;

	public GameObject objSelect;

	public GameObject objDisable;

	public Action<int> m_OnClick;

	public Action<int> m_OnClick2;

	public int index { get; private set; }

	public int toggleTag { get; private set; }

	public bool isDisable { get; private set; }

	public bool isOn { get; private set; }

	public void OnPointerClick(PointerEventData eventData)
	{
		if (m_OnClick != null)
		{
			m_OnClick(index);
		}
		if (m_OnClick2 != null)
		{
			m_OnClick2(index);
		}
	}

	public void SetIndex(int idx)
	{
		index = idx;
	}

	public void SetTag(int tag)
	{
		toggleTag = tag;
	}

	public void SetOnClick(Action<int> act)
	{
		m_OnClick = act;
	}

	public void SetOnClick2(Action<int> act)
	{
		m_OnClick2 = act;
	}

	public void SetOn(bool value)
	{
		if (!isDisable)
		{
			isOn = value;
			if (objSelect != null)
			{
				objSelect.SetActive(isOn);
			}
			if (objNormal != null)
			{
				objNormal.SetActive(!isOn);
			}
			if (objDisable != null)
			{
				objDisable.SetActive(value: false);
			}
		}
	}

	public void SetOff(bool value)
	{
		if (!isDisable)
		{
			isOn = !value;
			if (objSelect != null)
			{
				objSelect.SetActive(isOn);
			}
			if (objNormal != null)
			{
				objNormal.SetActive(!isOn);
			}
			if (objDisable != null)
			{
				objDisable.SetActive(value: false);
			}
		}
	}

	public void SetDisable(bool value)
	{
		if (isDisable == value)
		{
			return;
		}
		isDisable = value;
		if (isDisable)
		{
			if (objNormal != null)
			{
				objDisable.SetActive(value: true);
			}
			if (objSelect != null)
			{
				objSelect.SetActive(value: false);
			}
			if (objNormal != null)
			{
				objNormal.SetActive(value: false);
			}
		}
		else
		{
			if (objDisable != null)
			{
				objDisable.SetActive(value: false);
			}
			if (objSelect != null)
			{
				objSelect.SetActive(isOn);
			}
			if (objNormal != null)
			{
				objNormal.SetActive(!isOn);
			}
		}
	}

	public virtual void OnSubmit(BaseEventData eventData)
	{
		if (m_OnClick != null)
		{
			m_OnClick(index);
		}
		if (m_OnClick2 != null)
		{
			m_OnClick2(index);
		}
	}
}
