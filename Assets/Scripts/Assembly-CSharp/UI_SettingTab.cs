using UnityEngine;
using UnityEngine.UI;

public class UI_SettingTab : MonoBehaviour
{
	public Image selected;

	public Image unselected;

	public void SetState(bool active)
	{
		selected.SafeSetActive(active);
		unselected.SafeSetActive(!active);
	}
}
