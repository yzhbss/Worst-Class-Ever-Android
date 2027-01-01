using Rewired;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class UIExtendMethod
{
	public static void AddCallback(this Button button, UnityAction action)
	{
		if (button == null)
		{
			DebugUtil.LogE("button is nil");
		}
		else
		{
			button.onClick.AddListener(action);
		}
	}

	public static void RemoveCallback(this Button button, UnityAction action)
	{
		if (button == null)
		{
			DebugUtil.LogE("button is nil");
		}
		else
		{
			button.onClick.RemoveListener(action);
		}
	}

	public static void RemoveAllCallback(this Button button)
	{
		if (button == null)
		{
			DebugUtil.LogE("button is nil");
		}
		else
		{
			button.onClick.RemoveAllListeners();
		}
	}

	public static void SetActive(this Button button, bool active)
	{
		if (button == null || button.gameObject == null)
		{
			DebugUtil.LogE("button is nil");
		}
		else
		{
			button.gameObject.SetActive(active);
		}
	}

	public static void AddCallback(this Toggle toggle, UnityAction<bool> callBack)
	{
		if (toggle == null)
		{
			DebugUtil.LogE("toggle is nil");
		}
		else
		{
			toggle.onValueChanged.AddListener(callBack);
		}
	}

	public static void RemoveCallback(this Toggle toggle, UnityAction<bool> callBack)
	{
		if (toggle == null)
		{
			DebugUtil.LogE("toggle is nil");
		}
		else
		{
			toggle.onValueChanged.RemoveListener(callBack);
		}
	}

	public static void RemoveAllCallback(this Toggle toggle)
	{
		if (toggle == null)
		{
			DebugUtil.LogE("toggle is nil");
		}
		else
		{
			toggle.onValueChanged.RemoveAllListeners();
		}
	}

	public static void AddCallback(this InputField inputField, UnityAction<string> callBack)
	{
		if (inputField == null)
		{
			DebugUtil.LogE("inputField is nil");
		}
		else
		{
			inputField.onValueChanged.AddListener(callBack);
		}
	}

	public static void RemoveCallback(this InputField inputField, UnityAction<string> callBack)
	{
		if (inputField == null)
		{
			DebugUtil.LogE("inputField is nil");
		}
		else
		{
			inputField.onValueChanged.RemoveListener(callBack);
		}
	}

	public static void RemoveAllCallback(this InputField inputField)
	{
		if (inputField == null)
		{
			DebugUtil.LogE("inputField is nil");
		}
		else
		{
			inputField.onValueChanged.RemoveAllListeners();
		}
	}

	public static void SetText(this Text text, string content)
	{
		if (text == null)
		{
			DebugUtil.LogE("text is nil");
			return;
		}
		text.SetActive(active: true);
		text.SetLocalizedContent(content);
	}

	public static void SetLocalizedContent(this Text text, string content)
	{
		SingletonT<LocalizationMgr>.Instance.ApplyLocalizedTextStyle(text, content);
		text.text = content;
	}

	public static void SetDropdownInteractable(this Dropdown dropdown, bool interactable)
	{
		if (dropdown.interactable && !interactable && dropdown.isActiveAndEnabled && dropdown.transform.Find("Dropdown List") != null)
		{
			dropdown.enabled = false;
			dropdown.enabled = true;
		}
		dropdown.interactable = interactable;
	}

	public static void RefreshLocalizedDropdownFont(this Dropdown dropdown)
	{
		if (dropdown is DropdownEx dropdownEx)
		{
			dropdownEx.RefreshLocalizedCaption(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage());
		}
		else if (dropdown.captionText != null)
		{
			SingletonT<LocalizationMgr>.Instance.ApplyLocalizedTextStyle(dropdown.captionText, dropdown.captionText.text);
		}
	}

	public static void SetTextKey(this Text text, string key)
	{
		if (text == null)
		{
			DebugUtil.LogE("text is nil");
			return;
		}
		text.SetActive(active: true);
		if (text is TextEx textEx)
		{
			textEx.SetKey(key);
		}
		else
		{
			text.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText(key));
		}
	}

	public static void SetActive(this Text text, bool active)
	{
		if (text == null)
		{
			DebugUtil.LogE("text is nil");
		}
		else
		{
			text.gameObject.SetActive(active);
		}
	}

	public static void SetValue(this Slider slider, float value)
	{
		if (slider == null)
		{
			DebugUtil.LogE("slider is nil");
		}
		else
		{
			slider.value = value;
		}
	}

	public static void SetActive(this Image image, bool active)
	{
		if (image == null)
		{
			DebugUtil.LogE("image is nil");
		}
		else
		{
			image.gameObject.SetActive(active);
		}
	}

	public static void SetSprite(this Image image, string spriteName, EUIAtlasType atlas)
	{
		if (image == null)
		{
			DebugUtil.LogE("image is nil");
			return;
		}
		image.SetActive(active: true);
		image.sprite = SingletonT<UIManager>.Instance.GetSpriteFromAtlas(spriteName, atlas);
	}

	public static void SetSprite(this Image image, Sprite sprite)
	{
		if (image == null)
		{
			DebugUtil.LogE("image is nil");
			return;
		}
		image.SetActive(active: true);
		image.sprite = sprite;
	}

	public static void ScrollWithGamepad(this ScrollRect scroll, UIWindow window)
	{
		if (scroll == null || !scroll.isActiveAndEnabled || scroll.viewport == null || scroll.content == null || InputManager.currentControllerType != ControllerType.Joystick)
		{
			return;
		}
		float num = scroll.content.rect.height - scroll.viewport.rect.height;
		if (!(num <= 0f))
		{
			float num2 = (MonoSingletonT<InputManager>.Instance.ActiveGamepad?.GetTemplate<IGamepadTemplate>())?.rightStick.value.y ?? 0f;
			if (!(Mathf.Abs(num2) <= 0.2f) && !(SingletonT<UIManager>.Instance.GetTopInputWindow() != window))
			{
				scroll.StopMovement();
				float num3 = num2 * 650f * Time.unscaledDeltaTime;
				scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + num3 / num);
			}
		}
	}

	public static void SetLocalPositionZ(this Transform transform, float z)
	{
		if (!(transform == null))
		{
			Vector3 localPosition = transform.localPosition;
			localPosition = new Vector3(localPosition.x, localPosition.y, z);
			transform.localPosition = localPosition;
		}
	}

	public static void SetLocalPositionY(this Transform transform, float y)
	{
		if (!(transform == null))
		{
			Vector3 localPosition = transform.localPosition;
			localPosition = new Vector3(localPosition.x, y, localPosition.z);
			transform.localPosition = localPosition;
		}
	}
}
