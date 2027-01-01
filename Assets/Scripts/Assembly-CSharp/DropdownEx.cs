using UnityEngine;
using UnityEngine.UI;

public class DropdownEx : Dropdown
{
	[SerializeField]
	private bool useProjectNavigation = true;

	private ELanguage? localizedLanguage;

	private Font fixedOptionFont;

	private int nextOptionIndex;

	internal void RefreshLocalizedCaption(ELanguage language, Font optionFont = null)
	{
		localizedLanguage = language;
		fixedOptionFont = optionFont;
		if (base.captionText != null)
		{
			ApplyOptionTextStyle(base.captionText, base.captionText.text);
		}
	}

	internal void RefreshLocalizedOptions(ELanguage language)
	{
		RefreshShownValue();
		RefreshLocalizedCaption(language);
		Transform transform = base.transform.Find("Dropdown List");
		if (transform == null)
		{
			return;
		}
		DropdownItem[] componentsInChildren = transform.GetComponentsInChildren<DropdownItem>();
		for (int i = 0; i < componentsInChildren.Length && i < base.options.Count; i++)
		{
			Text text = componentsInChildren[i].text;
			if (!(text == null))
			{
				text.text = base.options[i].text;
				ApplyOptionTextStyle(text, text.text);
			}
		}
	}

	private void ApplyOptionTextStyle(Text label, string value)
	{
		LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
		if (fixedOptionFont != null)
		{
			instance.ApplyLocalizedTextStyle(label, value, fixedOptionFont);
		}
		else
		{
			instance.ApplyLocalizedTextStyle(label, localizedLanguage.Value, value);
		}
	}

	protected override GameObject CreateDropdownList(GameObject template)
	{
		nextOptionIndex = 0;
		return base.CreateDropdownList(template);
	}

	protected override DropdownItem CreateItem(DropdownItem itemTemplate)
	{
		DropdownItem dropdownItem = base.CreateItem(itemTemplate);
		if (localizedLanguage.HasValue && dropdownItem.text != null && nextOptionIndex < base.options.Count)
		{
			ApplyOptionTextStyle(dropdownItem.text, base.options[nextOptionIndex].text);
		}
		nextOptionIndex++;
		return dropdownItem;
	}

	public void SetOptionImage(int index, Sprite sprite)
	{
		if (index < 0 || index >= base.options.Count)
		{
			return;
		}
		base.options[index].image = sprite;
		RefreshShownValue();
		Transform transform = base.transform.Find("Dropdown List");
		if (!(transform == null))
		{
			DropdownItem[] componentsInChildren = transform.GetComponentsInChildren<DropdownItem>();
			if (index < componentsInChildren.Length && componentsInChildren[index].image != null)
			{
				componentsInChildren[index].image.sprite = sprite;
				componentsInChildren[index].image.enabled = sprite != null;
			}
		}
	}

	public override Selectable FindSelectableOnDown()
	{
		if (!useProjectNavigation)
		{
			return base.FindSelectableOnDown();
		}
		if (base.navigation.mode == Navigation.Mode.None)
		{
			return null;
		}
		if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
		{
			return base.navigation.selectOnDown;
		}
		return UINavigationTool.FindInDirection(ENavigationDir.Down, this);
	}

	public override Selectable FindSelectableOnUp()
	{
		if (!useProjectNavigation)
		{
			return base.FindSelectableOnUp();
		}
		if (base.navigation.mode == Navigation.Mode.None)
		{
			return null;
		}
		if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
		{
			return base.navigation.selectOnUp;
		}
		return UINavigationTool.FindInDirection(ENavigationDir.Up, this);
	}

	public override Selectable FindSelectableOnLeft()
	{
		if (!useProjectNavigation)
		{
			return base.FindSelectableOnLeft();
		}
		if (base.navigation.mode == Navigation.Mode.None)
		{
			return null;
		}
		if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
		{
			return base.navigation.selectOnLeft;
		}
		return UINavigationTool.FindInDirection(ENavigationDir.Left, this);
	}

	public override Selectable FindSelectableOnRight()
	{
		if (!useProjectNavigation)
		{
			return base.FindSelectableOnRight();
		}
		if (base.navigation.mode == Navigation.Mode.None)
		{
			return null;
		}
		if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
		{
			return base.navigation.selectOnRight;
		}
		return UINavigationTool.FindInDirection(ENavigationDir.Right, this);
	}
}
