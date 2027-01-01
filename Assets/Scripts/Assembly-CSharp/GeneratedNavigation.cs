using System.Collections.Generic;
using UnityEngine.UI;

internal sealed class GeneratedNavigation
{
	private readonly Dictionary<Selectable, Navigation> generated = new Dictionary<Selectable, Navigation>();

	public void Set(Selectable control, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
	{
		if (!(control == null))
		{
			Navigation navigation = control.navigation;
			if (navigation.mode == Navigation.Mode.Automatic || (generated.TryGetValue(control, out var value) && navigation.Equals(value)))
			{
				Navigation value2 = (control.navigation = new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnUp = up,
					selectOnDown = down,
					selectOnLeft = left,
					selectOnRight = right
				});
				generated[control] = value2;
			}
		}
	}
}
