using Rewired;
using UnityEngine;
using UnityEngine.UI;

public class UIKeyTipsCtrl : UILableCtrl
{
	public eCmdType cmdType;

	public string descStr;

	public Slider pressProgress;

	public float pressDuration;

	public bool onlyJoyStick = true;

	protected override void Initialize()
	{
		base.Initialize();
		MsgCenter.Register(151, UpdateKeyTips);
		UpdateKeyTips();
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
		MsgCenter.UnRegister(151, this);
	}

	private void UpdateKeyTips()
	{
		if (onlyJoyStick && InputManager.currentControllerType != ControllerType.Joystick)
		{
			ShowIcon(show: false);
			return;
		}
		Sprite actionBindedKey = MonoSingletonT<InputManager>.Instance.GetActionBindedKey(cmdType);
		SetIcon(actionBindedKey);
		ShowIcon(actionBindedKey != null);
		if (m_TextName != null && !string.IsNullOrEmpty(descStr))
		{
			m_TextName.SetTextKey(descStr);
		}
	}

	public void PressProgress(float holdTime)
	{
		if (!(pressProgress == null))
		{
			if (pressDuration <= 0f)
			{
				pressProgress.value = ((holdTime > 0f) ? 1f : 0f);
			}
			else
			{
				pressProgress.value = Mathf.Clamp01(holdTime / pressDuration);
			}
		}
	}
}
