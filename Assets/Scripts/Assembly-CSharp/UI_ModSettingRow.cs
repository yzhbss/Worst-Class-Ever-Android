using System;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using WorstClassEver.ModAPI;
using WorstClassEver.Modding;

public class UI_ModSettingRow : MonoBehaviour
{
	public Text title;

	public Dropdown dropdown;

	public Slider slider;

	public InputField inputField;

	private ModSettingEntry entry;

	private UI_ModSettingsPanel panel;

	private Action<int> selectMod;

	private bool pending;

	private bool pointerDown;

	private float lastChange;

	private string displayed;

	private readonly Vector3[] popupCorners = new Vector3[4];

	private readonly Vector3[] boundsCorners = new Vector3[4];

	public ModSettingEntry Entry => entry;

	private void Awake()
	{
		if (dropdown != null)
		{
			dropdown.onValueChanged.AddListener(OnOptionChanged);
		}
		if (slider != null)
		{
			slider.onValueChanged.AddListener(OnSliderChanged);
			if (inputField != null)
			{
				inputField.contentType = InputField.ContentType.Standard;
				inputField.onEndEdit.AddListener(OnEndEdit);
			}
		}
	}

	public void Bind(UI_ModSettingsPanel owner, ModSettingEntry value)
	{
		panel = owner;
		entry = value;
		selectMod = null;
		if (title == null || (dropdown == null && (slider == null || inputField == null)))
		{
			throw new InvalidOperationException("模组设置控件引用不完整。");
		}
		SetText(title, entry.Definition.LabelKey);
		if (dropdown != null)
		{
			dropdown.ClearOptions();
			dropdown.AddOptions(entry.Definition.Options.Select((ModSettingOption option) => SingletonT<LocalizationMgr>.Instance.GetText(option.LabelKey)).ToList());
		}
		else
		{
			slider.minValue = 0f;
			slider.maxValue = Mathf.Ceil((entry.Definition.Maximum - entry.Definition.Minimum) / entry.Definition.Step);
			slider.wholeNumbers = true;
		}
		RefreshValue();
	}

	public void BindSelector(UI_ModSettingsPanel owner, string[] names, int index, Action<int> callback)
	{
		panel = owner;
		entry = null;
		selectMod = callback;
		SetText(title, "UI_ModSettings_CurrentMod");
		dropdown.ClearOptions();
		dropdown.AddOptions(names.ToList());
		dropdown.SetValueWithoutNotify(index);
		dropdown.RefreshLocalizedDropdownFont();
	}

	private static void SetText(Text label, string key)
	{
		if (label is TextEx textEx)
		{
			textEx.SetKey(key);
		}
		else
		{
			label.text = SingletonT<LocalizationMgr>.Instance.GetText(key);
		}
	}

	private void OnOptionChanged(int index)
	{
		try
		{
			ChangeOption(index);
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void ChangeOption(int index)
	{
		if (entry == null)
		{
			selectMod?.Invoke(index);
		}
		else if (index >= 0 && index < entry.Definition.Options.Length)
		{
			Save(entry.Definition.Options[index].Value);
		}
	}

	private void OnSliderChanged(float step)
	{
		try
		{
			ChangeSlider(step);
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void ChangeSlider(float step)
	{
		if (entry != null)
		{
			string raw = ((double)entry.Definition.Minimum + (double)step * (double)entry.Definition.Step).ToString(CultureInfo.InvariantCulture);
			ModSettingsSession.TryNormalize(entry.Definition, raw, out var value);
			inputField.SetTextWithoutNotify(value);
			displayed = value;
			pending = true;
			lastChange = Time.unscaledTime;
		}
	}

	private void OnEndEdit(string value)
	{
		try
		{
			EndEdit(value);
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void EndEdit(string value)
	{
		if (entry != null)
		{
			if (inputField.wasCanceled)
			{
				pending = false;
				RefreshValue();
			}
			else if (pending || value != displayed)
			{
				Save(value);
			}
		}
	}

	public void BeginPointer()
	{
		pointerDown = true;
	}

	public void EndPointer()
	{
		pointerDown = false;
		CommitPending();
	}

	public void CommitPending()
	{
		try
		{
			CommitPendingCore();
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void CommitPendingCore()
	{
		if (entry != null && inputField != null && (pending || inputField.text != displayed))
		{
			Save(inputField.text);
		}
	}

	private void Save(string value)
	{
		pending = false;
		bool flag = entry.TrySetValue(value, out var errorKey);
		if (!flag && UI_ModSettingsPanel.IsFatalError(errorKey))
		{
			panel.ShowFailure(new InvalidOperationException(errorKey));
			return;
		}
		RefreshValue();
		panel.ReportChange(entry, flag ? null : errorKey);
	}

	private void RefreshValue()
	{
		if (dropdown != null)
		{
			int b = Array.FindIndex(entry.Definition.Options, (ModSettingOption option) => option.Value == entry.Value);
			dropdown.SetValueWithoutNotify(Mathf.Max(0, b));
			dropdown.RefreshLocalizedDropdownFont();
		}
		else
		{
			double num = double.Parse(entry.Value, CultureInfo.InvariantCulture);
			slider.SetValueWithoutNotify((num >= (double)entry.Definition.Maximum) ? slider.maxValue : ((float)((num - (double)entry.Definition.Minimum) / (double)entry.Definition.Step)));
			inputField.SetTextWithoutNotify(entry.Value);
			displayed = entry.Value;
		}
	}

	private void Update()
	{
		try
		{
			UpdateValue();
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void UpdateValue()
	{
		if (pending && !pointerDown && Time.unscaledTime - lastChange >= 0.25f)
		{
			CommitPending();
		}
		if (entry != null && !pending && !pointerDown && (inputField == null || !inputField.isFocused))
		{
			if (inputField != null && displayed != entry.Value)
			{
				RefreshValue();
			}
			else if (dropdown != null && dropdown.options.Count > dropdown.value && entry.Definition.Options[dropdown.value].Value != entry.Value)
			{
				RefreshValue();
			}
		}
	}

	private void LateUpdate()
	{
		try
		{
			PositionPopup();
		}
		catch (Exception exception)
		{
			ReportFailure(exception);
		}
	}

	private void PositionPopup()
	{
		if (dropdown == null || panel == null || panel.popupBounds == null)
		{
			return;
		}
		RectTransform rectTransform = dropdown.transform.Find("Dropdown List") as RectTransform;
		if (!(rectTransform == null) && rectTransform.gameObject.activeSelf)
		{
			rectTransform.GetWorldCorners(popupCorners);
			panel.popupBounds.GetWorldCorners(boundsCorners);
			Vector3 vector = rectTransform.parent.InverseTransformPoint(boundsCorners[0]);
			Vector3 vector2 = rectTransform.parent.InverseTransformPoint(boundsCorners[2]);
			Vector3 vector3 = rectTransform.parent.InverseTransformPoint(popupCorners[0]);
			Vector3 vector4 = rectTransform.parent.InverseTransformPoint(popupCorners[2]);
			Vector2 zero = Vector2.zero;
			if (vector3.y < vector.y)
			{
				zero.y = vector.y - vector3.y;
			}
			else if (vector4.y > vector2.y)
			{
				zero.y = vector2.y - vector4.y;
			}
			if (vector3.x < vector.x)
			{
				zero.x = vector.x - vector3.x;
			}
			else if (vector4.x > vector2.x)
			{
				zero.x = vector2.x - vector4.x;
			}
			rectTransform.anchoredPosition += zero;
		}
	}

	public void Detach()
	{
		pending = false;
		pointerDown = false;
		entry = null;
		panel = null;
		selectMod = null;
	}

	private void ReportFailure(Exception exception)
	{
		pending = false;
		pointerDown = false;
		if (panel != null && entry != null)
		{
			panel.ReportRowFailure(this, exception);
		}
		else
		{
			Debug.LogWarning("[Mods] 设置选择器异常：" + exception);
		}
	}

	private void OnDisable()
	{
		pointerDown = false;
		CommitPending();
	}
}
