using UnityEngine;
using UnityEngine.UI;

public class UIKeyBindCtrl : UILableCtrl
{
	[HideInInspector]
	public eCmdType cmdType;

	[SerializeField]
	private Text bindingLabel;

	private void Start()
	{
		updateKeyShow();
	}

	public void UpdateCmdType(eCmdType type)
	{
		cmdType = type;
		updateKeyShow();
	}

	public void UpdateCmdType(eCmdType type, string descriptionKey)
	{
		UpdateCmdType(type);
		m_TextName.SetTextKey(descriptionKey);
	}

	public void updateKeyShow()
	{
		Sprite actionBindedKey = MonoSingletonT<InputManager>.Instance.GetActionBindedKey(cmdType);
		SetIcon(actionBindedKey);
		ShowIcon(actionBindedKey != null);
		if (bindingLabel != null)
		{
			bool flag = actionBindedKey == null && cmdType != eCmdType.Direct;
			bindingLabel.gameObject.SetActive(flag);
			if (flag)
			{
				string text = MonoSingletonT<InputManager>.Instance.BindingName(cmdType);
				bindingLabel.SetLocalizedContent((string.IsNullOrEmpty(text) || text == cmdType.ToString()) ? "—" : text);
			}
		}
	}
}
