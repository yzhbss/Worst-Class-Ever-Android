using System;
using System.Collections.Generic;

public class UIToggleGroup : UICtrl
{
	public List<UIToggleCtrl> toggles;

	public bool clickReturnOnTwoParams;

	protected Action<int> m_OnClick;

	protected Action<int, bool> m_OnClick2;

	public int Count => toggles.Count;

	protected override void Initialize()
	{
		base.Initialize();
		for (int i = 0; i < toggles.Count; i++)
		{
			toggles[i].SetIndex(i);
			if (clickReturnOnTwoParams)
			{
				toggles[i].SetOnClick2(OnClick2);
			}
			else
			{
				toggles[i].SetOnClick(OnClick);
			}
		}
	}

	public void SetOnClick(Action<int> act)
	{
		m_OnClick = act;
	}

	public void SetOnClick2(Action<int, bool> act)
	{
		m_OnClick2 = act;
	}

	public void SetToggleOn(int idx)
	{
		OnClick(idx);
	}

	public void SetTargetToggleOn(int index)
	{
		if (!toggles[index].isDisable)
		{
			toggles[index].SetOn(value: true);
		}
	}

	public void SetTargetToggleOff(int idx)
	{
		if (!toggles[idx].isDisable)
		{
			toggles[idx].SetOff(value: true);
		}
	}

	public void SetToggleDisable(int idx, bool value)
	{
		toggles[idx].SetDisable(value);
	}

	protected void OnClick(int idx)
	{
		if (toggles[idx].isDisable)
		{
			return;
		}
		foreach (UIToggleCtrl toggle in toggles)
		{
			toggle.SetOn(toggle.index == idx);
		}
		if (m_OnClick != null)
		{
			m_OnClick(idx);
		}
	}

	protected void OnClick2(int idx)
	{
		if (!toggles[idx].isDisable)
		{
			if (toggles[idx].isOn)
			{
				toggles[idx].SetOn(value: false);
			}
			else
			{
				toggles[idx].SetOn(value: true);
			}
			if (m_OnClick2 != null)
			{
				m_OnClick2(idx, toggles[idx].isOn);
			}
		}
	}
}
