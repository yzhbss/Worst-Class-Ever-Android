using System;
using System.Collections.Generic;
using System.Globalization;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

public class RuleItem : MonoBehaviour
{
	[SerializeField]
	[Tooltip("非道具规则的标识；道具分类忽略该字段。")]
	private ERoomRuleId mRuleId;

	[SerializeField]
	[Tooltip("道具选择 Props 并填写 ItemID；其他分类按 RuleId 匹配。")]
	private ERoomRuleCategory mCategory;

	[SerializeField]
	[Tooltip("道具规则对应的道具 ID，仅 Props 分类使用。")]
	private int mItemID;

	[SerializeField]
	[Tooltip("规则名称文本。")]
	private Text mNameTxt;

	[SerializeField]
	private Button mNameButton;

	[SerializeField]
	[Tooltip("滑动条控件。")]
	private Slider mSlider;

	[SerializeField]
	[Tooltip("滑动条当前值输入框。")]
	private InputField mSliderValueTxt;

	[SerializeField]
	[Tooltip("下拉框控件。")]
	private Dropdown mDropdown;

	[SerializeField]
	[Tooltip("滑动条区域。")]
	private GameObject mSliderRoot;

	[SerializeField]
	[Tooltip("下拉框区域。")]
	private GameObject mDropdownRoot;

	private RoomRuleData mRuleData;

	private Action<RuleItem> mValueChanged;

	private bool mRefreshing;

	private float mSliderValue;

	private string mDropdownValue;

	private ELanguage? mDropdownLanguage;

	public Button NameButton => mNameButton;

	public ERoomRuleId RuleId => mRuleId;

	public ERoomRuleCategory Category
	{
		get
		{
			if (mRuleData == null)
			{
				return mCategory;
			}
			return mRuleData.Category;
		}
	}

	public int ItemID => mItemID;

	public void ConfigureRuleIdentity(RoomRuleData rule)
	{
		mRuleId = rule.RuleId;
		mCategory = rule.Category;
		mItemID = rule.ItemID;
	}

	private bool TrySetSliderValue(float value)
	{
		RoomRuleDataManager instance = SingletonT<RoomRuleDataManager>.Instance;
		if (mRuleData == null || !instance.TryNormalizeSliderValue(mRuleData, value, out var value2) || !instance.TryGetSliderRange(mRuleData, out var minValue, out var maxValue))
		{
			return false;
		}
		bool flag = mRefreshing;
		mRefreshing = true;
		try
		{
			if (mSlider != null)
			{
				mSlider.wholeNumbers = mRuleData.WholeNumbers;
				mSlider.minValue = minValue;
				mSlider.maxValue = maxValue;
				mSlider.SetValueWithoutNotify(value2);
				mSliderValue = mSlider.value;
			}
			else
			{
				mSliderValue = value2;
			}
			UpdateSliderText();
			return true;
		}
		finally
		{
			mRefreshing = flag;
		}
	}

	public void InitData(RoomRuleDataManager ruleDataManager, Action<RuleItem> valueChanged)
	{
		if (ruleDataManager == null || !ruleDataManager.TryGetRuleData(mCategory, mRuleId, mItemID, out var ruleData) || ruleData == null)
		{
			mRuleData = null;
			mValueChanged = null;
			base.gameObject.SetActive(value: false);
			Debug.LogWarning($"规则项 {base.name} 未找到配置，Category:{mCategory}, RuleId:{mRuleId}, ItemID:{mItemID}", this);
		}
		else
		{
			base.gameObject.SetActive(value: true);
			BindRuleData(ruleData, valueChanged);
		}
	}

	private void BindRuleData(RoomRuleData ruleData, Action<RuleItem> valueChanged)
	{
		mRuleData = ruleData;
		mValueChanged = valueChanged;
		mNameTxt.SetTextKey(ruleData.GetNameKey());
		bool flag = mRefreshing;
		mRefreshing = true;
		if (ruleData.ValueType == ERoomRuleValueType.Slider)
		{
			if (mSliderValueTxt != null)
			{
				bool flag2 = ruleData.IsPercentage || ruleData.IsSeconds;
				mSliderValueTxt.contentType = ((!flag2) ? (ruleData.WholeNumbers ? InputField.ContentType.IntegerNumber : InputField.ContentType.DecimalNumber) : InputField.ContentType.Standard);
				mSliderValueTxt.characterValidation = ((!flag2) ? (ruleData.WholeNumbers ? InputField.CharacterValidation.Integer : InputField.CharacterValidation.Decimal) : InputField.CharacterValidation.None);
			}
			if (mSliderRoot != null)
			{
				mSliderRoot.SafeSetActive(isActive: true);
			}
			if (mDropdownRoot != null)
			{
				mDropdownRoot.SafeSetActive(isActive: false);
			}
			TrySetSliderValue(ruleData.DefaultValue);
		}
		else
		{
			if (mSliderRoot != null)
			{
				mSliderRoot.SafeSetActive(isActive: false);
			}
			if (mDropdownRoot != null)
			{
				mDropdownRoot.SafeSetActive(isActive: true);
			}
			if (mDropdown != null)
			{
				mDropdown.ClearOptions();
				mDropdownLanguage = null;
				mDropdownValue = ((ruleData.Options != null && ruleData.Options.Count > 0) ? ruleData.Options[0].Value : string.Empty);
				RefreshDropdownOptions(SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage());
			}
		}
		mRefreshing = flag;
	}

	internal void RefreshDropdownOptions(ELanguage language)
	{
		RoomRuleData roomRuleData = mRuleData;
		if (roomRuleData == null || roomRuleData.ValueType != ERoomRuleValueType.Dropdown || mDropdown == null || mDropdownLanguage == language)
		{
			return;
		}
		LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
		List<RoomRuleOption> options = mRuleData.Options;
		int num = 0;
		while (options != null && num < options.Count)
		{
			string text = instance.GetText(options[num].DisplayKey, language);
			if (num < mDropdown.options.Count)
			{
				mDropdown.options[num].text = text;
			}
			else
			{
				mDropdown.options.Add(new Dropdown.OptionData(text));
			}
			num++;
		}
		if (mDropdown is DropdownEx dropdownEx)
		{
			dropdownEx.RefreshLocalizedOptions(language);
		}
		else
		{
			mDropdown.RefreshShownValue();
			if (mDropdown.captionText != null)
			{
				instance.ApplyLocalizedTextStyle(mDropdown.captionText, language, mDropdown.captionText.text);
			}
		}
		mDropdownLanguage = language;
	}

	public void SetInteractable(bool interactable)
	{
		interactable = interactable && MonoSingletonT<NetManager>.Instance.IsHost();
		if (mSlider != null)
		{
			mSlider.interactable = interactable;
		}
		if (mSliderValueTxt != null)
		{
			mSliderValueTxt.interactable = interactable;
		}
		if (mDropdown != null)
		{
			mDropdown.SetDropdownInteractable(interactable);
		}
	}

	public void ResetToDefault()
	{
		if (mRuleData == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		bool flag = mRefreshing;
		mRefreshing = true;
		if (mRuleData.ValueType == ERoomRuleValueType.Slider)
		{
			if (!TrySetSliderValue(mRuleData.DefaultValue))
			{
				mRefreshing = flag;
				return;
			}
		}
		else if (mDropdown != null)
		{
			mDropdownValue = ((mRuleData.Options != null && mRuleData.Options.Count > 0) ? mRuleData.Options[0].Value : string.Empty);
			mDropdown.SetValueWithoutNotify(0);
			mDropdown.RefreshShownValue();
			mDropdown.RefreshLocalizedDropdownFont();
		}
		mRefreshing = flag;
		mValueChanged?.Invoke(this);
	}

	public string GetCurrentValue()
	{
		if (mRuleData == null || mRuleData.ValueType != ERoomRuleValueType.Slider)
		{
			return mDropdownValue;
		}
		return mSliderValue.ToString("R", CultureInfo.InvariantCulture);
	}

	public void SetCurrentValue(string value)
	{
		if (mRuleData == null)
		{
			return;
		}
		bool flag = mRefreshing;
		mRefreshing = true;
		if (mRuleData.ValueType == ERoomRuleValueType.Slider)
		{
			if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				mRefreshing = flag;
				return;
			}
			TrySetSliderValue(result);
		}
		else if (mRuleData.Options != null)
		{
			for (int i = 0; i < mRuleData.Options.Count; i++)
			{
				if (!(mRuleData.Options[i].Value != value))
				{
					mDropdownValue = value;
					if (mDropdown != null)
					{
						mDropdown.SetValueWithoutNotify(i);
						mDropdown.RefreshShownValue();
						mDropdown.RefreshLocalizedDropdownFont();
					}
					break;
				}
			}
		}
		mRefreshing = flag;
	}

	public void SetHintCallbacks(Action<RoomRuleData, RectTransform> show, Action hide)
	{
		if (mNameTxt == null)
		{
			return;
		}
		mNameTxt.raycastTarget = true;
		RoomSettingButtonHint roomSettingButtonHint = mNameTxt.GetComponent<RoomSettingButtonHint>();
		if (roomSettingButtonHint == null)
		{
			roomSettingButtonHint = mNameTxt.gameObject.AddComponent<RoomSettingButtonHint>();
		}
		roomSettingButtonHint.SetCallbacks((RectTransform target) =>
		{
			if (mRuleData != null)
			{
				show?.Invoke(mRuleData, target);
			}
		}, hide);
	}

	internal void SetNavigation(GeneratedNavigation navigation, Selectable up, Selectable down, Selectable left, Selectable right)
	{
		navigation.Set(mNameButton, up, down, left, right);
		if (mSliderRoot.activeSelf)
		{
			navigation.Set(mSlider, up, down);
		}
		if (mDropdownRoot.activeSelf)
		{
			navigation.Set(mDropdown, up, down, left, right);
		}
	}

	private void EditFocusedRule()
	{
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			if (mSliderRoot.activeSelf && mSlider.IsInteractable())
			{
				mSlider.Select();
			}
			else if (mDropdownRoot.activeSelf && mDropdown.IsInteractable())
			{
				mDropdown.Select();
				mDropdown.Show();
			}
		}
	}

	private void Awake()
	{
		mNameButton.onClick.AddListener(EditFocusedRule);
		if (mSlider != null)
		{
			mSlider.onValueChanged.AddListener(OnSliderValueChanged);
		}
		if (mSliderValueTxt != null)
		{
			mSliderValueTxt.onEndEdit.AddListener(OnSliderValueInputEndEdit);
		}
		if (mDropdown != null)
		{
			mDropdown.onValueChanged.AddListener(OnDropdownValueChanged);
		}
	}

	private void OnDestroy()
	{
		if (mSlider != null)
		{
			mSlider.onValueChanged.RemoveListener(OnSliderValueChanged);
		}
		if (mSliderValueTxt != null)
		{
			mSliderValueTxt.onEndEdit.RemoveListener(OnSliderValueInputEndEdit);
		}
		if (mDropdown != null)
		{
			mDropdown.onValueChanged.RemoveListener(OnDropdownValueChanged);
		}
	}

	private void OnSliderValueChanged(float value)
	{
		if (!mRefreshing && mRuleData != null && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
			{
				TrySetSliderValue(mSliderValue);
			}
			else if (!TrySetSliderValue(value))
			{
				TrySetSliderValue(mSliderValue);
			}
			else
			{
				mValueChanged?.Invoke(this);
			}
		}
	}

	private void OnDropdownValueChanged(int index)
	{
		mDropdown.RefreshLocalizedDropdownFont();
		if (mRefreshing || mRuleData == null || mRuleData.Options == null || index < 0 || index >= mRuleData.Options.Count || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
		{
			int valueWithoutNotify = 0;
			for (int i = 0; i < mRuleData.Options.Count; i++)
			{
				if (mRuleData.Options[i].Value == mDropdownValue)
				{
					valueWithoutNotify = i;
					break;
				}
			}
			mDropdown.SetValueWithoutNotify(valueWithoutNotify);
			mDropdown.RefreshShownValue();
			mDropdown.RefreshLocalizedDropdownFont();
		}
		else
		{
			mDropdownValue = mRuleData.Options[index].Value;
			mValueChanged?.Invoke(this);
		}
	}

	private void OnSliderValueInputEndEdit(string input)
	{
		if (mRefreshing || mRuleData == null || mRuleData.ValueType != ERoomRuleValueType.Slider || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
		{
			TrySetSliderValue(mSliderValue);
			return;
		}
		if (input != null)
		{
			input = input.Trim();
			if ((mRuleData.IsPercentage && input.EndsWith("%", StringComparison.Ordinal)) || (mRuleData.IsSeconds && input.EndsWith("s", StringComparison.OrdinalIgnoreCase)))
			{
				input = input.Substring(0, input.Length - 1).TrimEnd();
			}
		}
		if (!float.TryParse(input, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || float.IsNaN(result) || float.IsInfinity(result))
		{
			UpdateSliderText();
		}
		else if (!TrySetSliderValue(result))
		{
			UpdateSliderText();
		}
		else
		{
			mValueChanged?.Invoke(this);
		}
	}

	private void UpdateSliderText()
	{
		if (mSliderValueTxt != null)
		{
			string text = mSliderValue.ToString("0.##", CultureInfo.InvariantCulture);
			if (mRuleData != null && mRuleData.IsPercentage)
			{
				text += "%";
			}
			else if (mRuleData != null && mRuleData.IsSeconds)
			{
				text += "s";
			}
			mSliderValueTxt.SetTextWithoutNotify(text);
		}
	}
}
