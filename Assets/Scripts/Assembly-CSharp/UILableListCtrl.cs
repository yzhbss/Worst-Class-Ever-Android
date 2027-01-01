using System;
using System.Collections.Generic;
using UnityEngine;

public class UILableListCtrl : UICtrl
{
	public bool usePrefabAsFirster = true;

	[SerializeField]
	public UILableCtrl m_LablePrefab;

	[HideInInspector]
	public List<UILableCtrl> m_Lables = new List<UILableCtrl>();

	private Action<UILableCtrl> m_OnClick;

	private Action<UILableCtrl> m_OnRightClick;

	private Action<UILableCtrl> m_OnMouseEnter;

	private Action<UILableCtrl> m_OnMouseExit;

	private bool m_NeedCache;

	protected override void Initialize()
	{
		base.Initialize();
		if (usePrefabAsFirster && !m_Lables.Contains(m_LablePrefab))
		{
			m_Lables.Add(m_LablePrefab);
		}
	}

	public void SetNeedCache(bool cache)
	{
		m_NeedCache = cache;
	}

	public void SetOnClick(Action<UILableCtrl> act)
	{
		m_OnClick = act;
		if (m_LablePrefab != null)
		{
			m_LablePrefab.SetOnClick(act);
		}
	}

	public void SetOnRightClick(Action<UILableCtrl> act)
	{
		m_OnRightClick = act;
		if (m_LablePrefab != null)
		{
			m_LablePrefab.SetOnRightClick(act);
		}
	}

	public void SetOnMouseEnter(Action<UILableCtrl> act)
	{
		m_OnMouseEnter = act;
		if (m_LablePrefab != null)
		{
			m_LablePrefab.SetOnMouseEnter(act);
		}
	}

	public void SetOnMouseExit(Action<UILableCtrl> act)
	{
		m_OnMouseExit = act;
		if (m_LablePrefab != null)
		{
			m_LablePrefab.SetOnMouseExit(act);
		}
	}

	public UILableCtrl GetCtrlByIdx(int idx)
	{
		if (idx < m_Lables.Count)
		{
			return m_Lables[idx];
		}
		return CreateCtrl(idx);
	}

	public UILableCtrl GetCtrlOfCache()
	{
		if (m_Lables.Count == 0)
		{
			return CreateCtrl(GetLength());
		}
		for (int i = 0; i < m_Lables.Count; i++)
		{
			if (m_Lables[i] != null && !m_Lables[i].gameObject.activeSelf)
			{
				return m_Lables[i];
			}
		}
		return CreateCtrl(GetLength());
	}

	public UILableCtrl CreateCtrl()
	{
		if (!m_LablePrefab.isActiveAndEnabled && usePrefabAsFirster)
		{
			return m_LablePrefab;
		}
		UILableCtrl component = UnityEngine.Object.Instantiate(m_LablePrefab.gameObject, m_LablePrefab.transform.parent).GetComponent<UILableCtrl>();
		if (m_OnClick != null)
		{
			component.SetOnClick(m_OnClick);
		}
		if (m_OnRightClick != null)
		{
			component.SetOnRightClick(m_OnRightClick);
		}
		if (m_OnMouseEnter != null)
		{
			component.SetOnMouseEnter(m_OnMouseEnter);
		}
		if (m_OnMouseExit != null)
		{
			component.SetOnMouseExit(m_OnMouseExit);
		}
		m_Lables.Add(component);
		return component;
	}

	private UILableCtrl CreateCtrl(int idx)
	{
		if (idx == 0 && usePrefabAsFirster)
		{
			return m_LablePrefab;
		}
		UILableCtrl component = UnityEngine.Object.Instantiate(m_LablePrefab.gameObject, m_LablePrefab.transform.parent).GetComponent<UILableCtrl>();
		if (m_OnClick != null)
		{
			component.SetOnClick(m_OnClick);
		}
		if (m_OnRightClick != null)
		{
			component.SetOnRightClick(m_OnRightClick);
		}
		if (m_OnMouseEnter != null)
		{
			component.SetOnMouseEnter(m_OnMouseEnter);
		}
		if (m_OnMouseExit != null)
		{
			component.SetOnMouseExit(m_OnMouseExit);
		}
		m_Lables.Add(component);
		return component;
	}

	public int GetLength()
	{
		return m_Lables.Count;
	}

	public void RemoveCtrl(int id)
	{
		UILableCtrl uILableCtrl = m_Lables.Find((UILableCtrl c) => c.m_ID == id);
		if (uILableCtrl != null)
		{
			RemoveCtrl(uILableCtrl);
		}
	}

	public void RemoveCtrl(UILableCtrl ctrl)
	{
		if (m_Lables.Count <= 1 && usePrefabAsFirster)
		{
			m_LablePrefab.SetVisible(value: false);
		}
		else if (m_Lables.Contains(ctrl))
		{
			if (m_NeedCache)
			{
				ctrl.SetVisible(value: false);
				return;
			}
			m_Lables.Remove(ctrl);
			ctrl.Back();
		}
	}

	public void Clear()
	{
		if (m_LablePrefab.GetVisible())
		{
			m_LablePrefab.SetVisible(value: false);
		}
		if (m_Lables.Count != 0 && (!usePrefabAsFirster || m_Lables.Count > 1))
		{
			int num = (usePrefabAsFirster ? 1 : 0);
			for (int num2 = m_Lables.Count - 1; num2 >= num; num2--)
			{
				RemoveCtrl(m_Lables[num2]);
			}
		}
	}
}
