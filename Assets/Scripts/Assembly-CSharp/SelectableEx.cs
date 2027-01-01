using UnityEngine.UI;

public class SelectableEx : Selectable
{
	public override Selectable FindSelectableOnDown()
	{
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
