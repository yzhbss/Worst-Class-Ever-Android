using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UI_SettingDropBox : UI_SettingItem
{
	public Dropdown dropdown;

	private const int HoldToTalkOptionIndex = 0;

	private bool inited;

	private readonly Vector3[] popupCorners = new Vector3[4];

	private readonly Vector3[] viewportCorners = new Vector3[4];

	private void Awake()
	{
		dropdown.onValueChanged.AddListener(OnDropDownChanged);
	}

	private void OnEnable()
	{
		if (settingType == ESettingType.MicroActiveState)
		{
			MsgCenter.Register(292, RefreshMicrophoneBindingIcon);
			MsgCenter.Register(151, RefreshMicrophoneBindingIcon);
		}
	}

	private void OnDisable()
	{
		if (settingType == ESettingType.MicroActiveState)
		{
			MsgCenter.UnRegister(292, this);
			MsgCenter.UnRegister(151, this);
		}
	}

	private void RefreshMicrophoneBindingIcon()
	{
		if (dropdown is DropdownEx dropdownEx)
		{
			dropdownEx.SetOptionImage(0, MonoSingletonT<InputManager>.Instance.GetActionBindedKey(eCmdType.MicroActive));
		}
	}

	private void LateUpdate()
	{
		RectTransform rectTransform = dropdown.transform.Find("Dropdown List") as RectTransform;
		if (rectTransform == null || !rectTransform.gameObject.activeSelf)
		{
			return;
		}
		UI_SettingPanel componentInParent = GetComponentInParent<UI_SettingPanel>();
		ScrollRect scrollRect = ((componentInParent != null) ? componentInParent.GetComponentInChildren<ScrollRect>() : null);
		if (!(scrollRect == null) && !(scrollRect.viewport == null))
		{
			rectTransform.GetWorldCorners(popupCorners);
			scrollRect.viewport.GetWorldCorners(viewportCorners);
			Transform parent = rectTransform.parent;
			Vector3 vector = parent.InverseTransformPoint(viewportCorners[0]);
			Vector3 vector2 = parent.InverseTransformPoint(viewportCorners[2]);
			Vector3 vector3 = parent.InverseTransformPoint(popupCorners[0]);
			Vector3 vector4 = parent.InverseTransformPoint(popupCorners[2]);
			Vector2 zero = Vector2.zero;
			if (vector3.x < vector.x)
			{
				zero.x = vector.x - vector3.x;
			}
			else if (vector4.x > vector2.x)
			{
				zero.x = vector2.x - vector4.x;
			}
			if (vector3.y < vector.y)
			{
				zero.y = vector.y - vector3.y;
			}
			else if (vector4.y > vector2.y)
			{
				zero.y = vector2.y - vector4.y;
			}
			rectTransform.anchoredPosition += zero;
		}
	}

	public override void SetInfo(UI_SettingPanel settingPanel)
	{
		base.SetInfo(settingPanel);
		base.settingPanel = settingPanel;
		RefreshPanel();
		inited = true;
	}

	public void RefreshPanel()
	{
		string setting = SingletonT<SettingManager>.Instance.GetSetting(settingType);
		List<string> dropBoxItemList = GetDropBoxItemList();
		bool flag = settingType == ESettingType.Micro && !MonoSingletonT<VoiceManager>.Instance.SupportsMicrophoneSelection;
		if (settingType == ESettingType.Micro)
		{
			if (flag)
			{
				dropBoxItemList.Clear();
			}
			dropBoxItemList.Insert(0, "__system_default__");
		}
		List<string> list = new List<string>();
		foreach (string item in dropBoxItemList)
		{
			if (item == "__system_default__")
			{
				list.Add(SingletonT<LocalizationMgr>.Instance.GetText("UI_Setting_Micro_SystemDefault"));
			}
			else
			{
				list.TryAdd((settingType == ESettingType.Micro || settingType == ESettingType.Resolution) ? item : SingletonT<LocalizationMgr>.Instance.GetText(item));
			}
		}
		dropdown.ClearOptions();
		dropdown.AddOptions(list);
		dropdown.interactable = list.Count > 0 && !flag;
		if (list.Count == 0)
		{
			dropdown.captionText.text = string.Empty;
			RefreshCaptionFont();
			return;
		}
		int result = 0;
		if (settingType == ESettingType.Micro)
		{
			int num = dropBoxItemList.IndexOf(MonoSingletonT<VoiceManager>.Instance.ActiveMicrophoneName);
			result = ((!(setting == "__system_default__") && !MonoSingletonT<VoiceManager>.Instance.IsUsingDefaultMicrophone) ? (VoiceManager.UsesIndependentVoice ? num : (-1)) : 0);
			if (result < 0)
			{
				result = dropBoxItemList.IndexOf(setting);
				if (result < 0 && int.TryParse(setting, out var result2))
				{
					result = result2 + 1;
				}
			}
			if (result < 0)
			{
				result = num;
			}
		}
		else
		{
			int.TryParse(setting, out result);
		}
		result = Mathf.Clamp(result, 0, list.Count - 1);
		dropdown.SetValueWithoutNotify(result);
		dropdown.captionText.text = list[result];
		RefreshCaptionFont();
		if (settingType == ESettingType.MicroActiveState)
		{
			RefreshMicrophoneBindingIcon();
		}
	}

	public void OnDropDownChanged(int index)
	{
		if (!inited)
		{
			return;
		}
		RefreshCaptionFont();
		if ((settingType == ESettingType.Micro && !MonoSingletonT<VoiceManager>.Instance.SupportsMicrophoneSelection) || (settingType == ESettingType.MicroActiveState && index == 1 && !MonoSingletonT<VoiceManager>.Instance.SupportsVoiceActivation))
		{
			RefreshPanel();
			return;
		}
		if (settingType == ESettingType.Micro)
		{
			if (index < 0 || index >= dropdown.options.Count)
			{
				RefreshPanel();
				return;
			}
			string text = ((index == 0) ? "__system_default__" : dropdown.options[index].text);
			bool num = VoiceManager.UsesIndependentVoice && string.Equals(MonoSingletonT<VoiceManager>.Instance.RequestedMicrophoneName, text, StringComparison.Ordinal) && !string.Equals(MonoSingletonT<VoiceManager>.Instance.ActiveMicrophoneName, text, StringComparison.Ordinal);
			SingletonT<SettingManager>.Instance.SetDirtyData(settingType, text);
			if (num)
			{
				MonoSingletonT<VoiceManager>.Instance.ResetMicrophoneCapture();
			}
			if (VoiceManager.UsesIndependentVoice)
			{
				RefreshPanel();
			}
		}
		else
		{
			SingletonT<SettingManager>.Instance.SetDirtyData(settingType, index.ToString());
		}
		if (settingType == ESettingType.Language)
		{
			SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Setting);
		}
	}

	public List<string> GetDropBoxItemList()
	{
		switch (settingType)
		{
		case ESettingType.Language:
			return SettingManager.languageType;
		case ESettingType.GamepadSprintMode:
			return SettingManager.gamepadSprintModes;
		case ESettingType.ReduceCameraShake:
			return SettingManager.commonType;
		case ESettingType.WindowsType:
			return SettingManager.windowsType;
		case ESettingType.Resolution:
			return SettingManager.resolutionType;
		case ESettingType.VSync:
			return SettingManager.commonType;
		case ESettingType.FrameQuality:
			return SettingManager.frameQualityType;
		case ESettingType.ShadowQuality:
			return SettingManager.commonQualityType;
		case ESettingType.AntiAliasing:
			return SettingManager.antiAliasingType;
		case ESettingType.TextureQuality:
			return SettingManager.commonQualityType;
		case ESettingType.PlantQuality:
			return SettingManager.commonQualityType;
		case ESettingType.PostProcessQuality:
			return SettingManager.commonQualityType;
		case ESettingType.Micro:
		{
			List<string> list = new List<string>();
			MonoSingletonT<VoiceManager>.Instance.GetMicrophoneDevices(list);
			return list;
		}
		case ESettingType.MicroActiveState:
			return SettingManager.microActiveStateType;
		case ESettingType.EchoCancellation:
			return SettingManager.echoCancellationType;
		default:
			return new List<string>();
		}
	}

	public void AutoSetValue(int value)
	{
		dropdown.SetValueWithoutNotify(value);
		RefreshCaptionFont();
	}

	private void RefreshCaptionFont()
	{
		if (settingType == ESettingType.Language && dropdown is DropdownEx dropdownEx)
		{
			LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
			dropdownEx.RefreshLocalizedCaption(instance.GetCurrentLanguage(), instance.GetLanguageMenuFont());
		}
		else
		{
			dropdown.RefreshLocalizedDropdownFont();
		}
	}
}
