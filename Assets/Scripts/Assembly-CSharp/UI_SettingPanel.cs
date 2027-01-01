using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_SettingPanel : UIPanel
{
	private ScrollViewSelectable navigationScroll;

	private readonly GeneratedNavigation navigation = new GeneratedNavigation();

	public Selectable FirstNavigationControl { get; protected set; }

	public virtual void RebuildNavigation()
	{
		if (navigationScroll == null)
		{
			navigationScroll = GetComponentInChildren<ScrollViewSelectable>(includeInactive: true);
		}
		FirstNavigationControl = null;
		if (navigationScroll == null || navigationScroll.content == null)
		{
			return;
		}
		List<List<Selectable>> list = new List<List<Selectable>>();
		foreach (Transform item in navigationScroll.content)
		{
			if (!item.gameObject.activeInHierarchy)
			{
				continue;
			}
			List<Selectable> list2 = new List<Selectable>();
			Selectable[] componentsInChildren = item.GetComponentsInChildren<Selectable>();
			foreach (Selectable selectable in componentsInChildren)
			{
				if (selectable.isActiveAndEnabled && selectable.interactable && selectable.navigation.mode != Navigation.Mode.None && !(selectable is Scrollbar) && !(selectable.GetComponentInParent<ScrollRect>() != navigationScroll.scrollRect))
				{
					list2.Add(selectable);
				}
			}
			if (list2.Count != 0)
			{
				list.Add(list2);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		FirstNavigationControl = list[0][0];
		for (int j = 0; j < list.Count; j++)
		{
			List<Selectable> list3 = list[j];
			for (int k = 0; k < list3.Count; k++)
			{
				navigation.Set(list3[k], (j == 0) ? null : list[j - 1][Mathf.Min(k, list[j - 1].Count - 1)], (j + 1 == list.Count) ? null : list[j + 1][Mathf.Min(k, list[j + 1].Count - 1)], (k == 0) ? null : list3[k - 1], (k + 1 == list3.Count) ? null : list3[k + 1]);
			}
		}
	}

	public void ResetScrollToTop()
	{
		ScrollRect componentInChildren = GetComponentInChildren<ScrollRect>(includeInactive: true);
		if (!(componentInChildren == null) && !(componentInChildren.content == null))
		{
			Canvas.ForceUpdateCanvases();
			LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)componentInChildren.transform);
			componentInChildren.StopMovement();
			componentInChildren.verticalNormalizedPosition = 1f;
			Vector2 anchoredPosition = componentInChildren.content.anchoredPosition;
			anchoredPosition.y = 0f;
			componentInChildren.content.anchoredPosition = anchoredPosition;
			componentInChildren.Rebuild(CanvasUpdate.PostLayout);
			if (componentInChildren.verticalScrollbar != null)
			{
				componentInChildren.verticalScrollbar.SetValueWithoutNotify(1f);
			}
		}
	}

	public virtual void SetInfo()
	{
	}

	public virtual void OnDropDownIndexChanged(ESettingType type, int index)
	{
	}

	public virtual void OnSliderValueChanged(ESettingType type, float value)
	{
	}
}
