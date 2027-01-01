using UnityEngine;
using UnityEngine.UI;

public class UI_SettingItem : MonoBehaviour
{
	public ESettingType settingType;

	public Image selectBg;

	public Image unselectBg;

	protected UI_SettingPanel settingPanel;

	public virtual void SetInfo(UI_SettingPanel settingPanel)
	{
	}
}
