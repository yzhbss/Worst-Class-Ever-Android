using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;

public class UI_SettingSlider : UI_SettingItem
{
	public Text title;

	public Slider slider;

	public InputField inputField;

	public float min;

	public float max;

	private string mDisplayedInputText = string.Empty;

	private float CurrentMaximum
	{
		get
		{
			if (settingType != ESettingType.MicroEnhanced)
			{
				return max;
			}
			return Mathf.Min(max, 12f);
		}
	}

	private float CurrentMinimum
	{
		get
		{
			if (settingType != ESettingType.MicroEnhanced)
			{
				return min;
			}
			return Mathf.Max(min, -12f);
		}
	}

	private void Awake()
	{
		inputField.contentType = InputField.ContentType.Custom;
		inputField.onValidateInput = ValidateInput;
		inputField.onEndEdit.AddListener(OnInputFieldValueChanged);
		if (settingType == ESettingType.RenderScale)
		{
			((SliderEx)slider).PointerReleased += CommitRenderScale;
		}
	}

	public override void SetInfo(UI_SettingPanel settingPanel)
	{
		string text = SingletonT<SettingManager>.Instance.GetSetting(settingType);
		base.SetInfo(settingPanel);
		if (max == 0f && min == 0f)
		{
			return;
		}
		if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !float.IsNaN(result) && !float.IsInfinity(result))
		{
			float currentMaximum = CurrentMaximum;
			float currentMinimum = CurrentMinimum;
			if (settingType == ESettingType.MicroEnhanced)
			{
				result = Mathf.Clamp(result, currentMinimum, currentMaximum);
				text = result.ToString("F2", CultureInfo.InvariantCulture);
			}
			float num = ((currentMaximum > currentMinimum) ? ((result - currentMinimum) / (currentMaximum - currentMinimum)) : 0f);
			slider.SetValueWithoutNotify((settingType == ESettingType.RenderScale) ? result : num);
		}
		inputField.text = text;
		mDisplayedInputText = text;
	}

	internal void StepValue(int direction)
	{
		if (settingType == ESettingType.RenderScale)
		{
			slider.value += direction;
			return;
		}
		float num = Mathf.Lerp(CurrentMinimum, CurrentMaximum, slider.normalizedValue);
		float value = ((settingType == ESettingType.MaxFrame) ? (Mathf.Round(num) + (float)direction) : ((Mathf.Round(num * 100f) + (float)direction) / 100f));
		value = Mathf.Clamp(value, CurrentMinimum, CurrentMaximum);
		if (!Mathf.Approximately(num, value))
		{
			SaveValue(value);
		}
	}

	private char ValidateInput(string text, int charIndex, char addedChar)
	{
		if (settingType == ESettingType.MicroEnhanced)
		{
			if (addedChar == '-' && charIndex == 0 && !text.Contains("-"))
			{
				return addedChar;
			}
			if (charIndex == 0 && text.StartsWith("-", StringComparison.Ordinal))
			{
				return '\0';
			}
		}
		if (addedChar >= '0' && addedChar <= '9')
		{
			return addedChar;
		}
		if (settingType != ESettingType.MaxFrame && settingType != ESettingType.RenderScale && addedChar == '.' && !text.Contains("."))
		{
			return addedChar;
		}
		return '\0';
	}

	public void OnSliderValueChanged()
	{
		if (settingType == ESettingType.RenderScale)
		{
			mDisplayedInputText = slider.value.ToString("F0", CultureInfo.InvariantCulture);
			inputField.SetTextWithoutNotify(mDisplayedInputText);
			if (!((SliderEx)slider).IsPointerPressed)
			{
				CommitRenderScale();
			}
		}
		else
		{
			float currentMinimum = CurrentMinimum;
			float value = currentMinimum + (CurrentMaximum - currentMinimum) * slider.value;
			SaveValue(value);
		}
	}

	private void OnInputFieldValueChanged(string value)
	{
		if (settingType == ESettingType.RenderScale)
		{
			if (!inputField.wasCanceled && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				slider.SetValueWithoutNotify(result);
				CommitRenderScale();
			}
			mDisplayedInputText = slider.value.ToString("F0", CultureInfo.InvariantCulture);
			inputField.SetTextWithoutNotify(mDisplayedInputText);
		}
		else if ((settingType != ESettingType.MicroEnhanced && !SettingManager.IsStickDeadZone(settingType)) || (!inputField.wasCanceled && !string.Equals(value, mDisplayedInputText, StringComparison.Ordinal)))
		{
			if (!float.TryParse(value, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var result2) || float.IsNaN(result2) || float.IsInfinity(result2))
			{
				result2 = CurrentMinimum;
			}
			SaveValue(result2);
		}
	}

	private void SaveValue(float value)
	{
		float currentMaximum = CurrentMaximum;
		float currentMinimum = CurrentMinimum;
		value = Mathf.Clamp(value, currentMinimum, currentMaximum);
		if (settingType == ESettingType.MaxFrame)
		{
			value = Mathf.Floor(value);
		}
		string text = ((settingType == ESettingType.MaxFrame) ? "F0" : "F2");
		string text2 = value.ToString(text, CultureInfo.InvariantCulture);
		slider.SetValueWithoutNotify((currentMaximum > currentMinimum) ? ((value - currentMinimum) / (currentMaximum - currentMinimum)) : 0f);
		inputField.SetTextWithoutNotify(text2);
		mDisplayedInputText = text2;
		SingletonT<SettingManager>.Instance.SetDirtyData(settingType, text2);
	}

	private void CommitRenderScale()
	{
		string text = slider.value.ToString("F0", CultureInfo.InvariantCulture);
		SettingManager instance = SingletonT<SettingManager>.Instance;
		if (instance.GetSetting(settingType) != text)
		{
			instance.SetDirtyData(settingType, text);
		}
	}
}
