using UnityEngine;

public class UIDynamicToggleGroup : UIToggleGroup
{
	public bool usePrefabAsFirster = true;

	[SerializeField]
	public UIToggleCtrl m_TogglePrefab;

	private bool m_NeedCache;

	protected override void Initialize()
	{
		base.Initialize();
		if (usePrefabAsFirster && !toggles.Contains(m_TogglePrefab))
		{
			toggles.Add(m_TogglePrefab);
		}
	}

	public UIToggleCtrl GetToggleByIdx(int idx)
	{
		if (idx < toggles.Count)
		{
			return toggles[idx];
		}
		return CreateToggle(idx);
	}

	public UIToggleCtrl GetToggleOfCache()
	{
		if (toggles.Count == 0)
		{
			return CreateToggle(0);
		}
		for (int i = 0; i < toggles.Count; i++)
		{
			if (!toggles[i].gameObject.activeSelf)
			{
				return toggles[i];
			}
		}
		return CreateToggle(0);
	}

	public UIToggleCtrl CreateToggle()
	{
		if (!m_TogglePrefab.isActiveAndEnabled && usePrefabAsFirster)
		{
			return m_TogglePrefab;
		}
		UIToggleCtrl component = Object.Instantiate(m_TogglePrefab.gameObject, m_TogglePrefab.transform.parent).GetComponent<UIToggleCtrl>();
		component.SetIndex(0);
		if (clickReturnOnTwoParams)
		{
			component.SetOnClick2(base.OnClick2);
		}
		else
		{
			component.SetOnClick(base.OnClick);
		}
		toggles.Add(component);
		return component;
	}

	private UIToggleCtrl CreateToggle(int idx)
	{
		if (idx == 0 && usePrefabAsFirster)
		{
			return m_TogglePrefab;
		}
		UIToggleCtrl component = Object.Instantiate(m_TogglePrefab.gameObject, m_TogglePrefab.transform.parent).GetComponent<UIToggleCtrl>();
		component.SetIndex(idx);
		if (clickReturnOnTwoParams)
		{
			component.SetOnClick2(base.OnClick2);
		}
		else
		{
			component.SetOnClick(base.OnClick);
		}
		toggles.Add(component);
		return component;
	}

	public void RemoveToggle(int tag)
	{
		UIToggleCtrl uIToggleCtrl = toggles.Find((UIToggleCtrl t) => t.toggleTag == tag);
		if (uIToggleCtrl != null)
		{
			RemoveToggle(uIToggleCtrl);
		}
	}

	public void RemoveToggle(UIToggleCtrl ctrl)
	{
		if (toggles.Count <= 1 && usePrefabAsFirster)
		{
			m_TogglePrefab.SetVisible(value: false);
		}
		else if (toggles.Contains(ctrl))
		{
			if (m_NeedCache)
			{
				ctrl.SetVisible(value: false);
				return;
			}
			toggles.Remove(ctrl);
			ctrl.Back();
		}
	}

	public void Clear()
	{
		if (m_TogglePrefab.GetVisible())
		{
			m_TogglePrefab.SetVisible(value: false);
		}
		if (toggles.Count != 0 && (!usePrefabAsFirster || toggles.Count > 1))
		{
			int num = (usePrefabAsFirster ? 1 : 0);
			for (int num2 = toggles.Count - 1; num2 >= num; num2--)
			{
				RemoveToggle(toggles[num2]);
			}
		}
	}
}
