using System;
using System.Collections.Generic;
using System.Globalization;

public class RoomRuleDataManager : SingletonT<RoomRuleDataManager>
{
	private readonly Dictionary<ERoomRuleId, RoomRuleData> mRuleDataDic = new Dictionary<ERoomRuleId, RoomRuleData>();

	private readonly Dictionary<ERoomRuleId, string> mCustomRuleValueDic = new Dictionary<ERoomRuleId, string>();

	private readonly Dictionary<RoomRuleData, (float Number, string Text)> mDefaultSliderText = new Dictionary<RoomRuleData, (float, string)>();

	private readonly Dictionary<ERoomRuleId, (string Text, int Integer, float Number)> mGameplayNumbers = new Dictionary<ERoomRuleId, (string, int, float)>();

	private readonly Dictionary<int, RoomRuleData> mItemRuleDataDic = new Dictionary<int, RoomRuleData>();

	private readonly Dictionary<int, string> mCustomItemRuleValueDic = new Dictionary<int, string>();

	private readonly Dictionary<ERoomRuleId, string> mDraftRuleValues = new Dictionary<ERoomRuleId, string>();

	private readonly Dictionary<int, string> mDraftItemValues = new Dictionary<int, string>();

	private readonly Dictionary<int, float> mItemWeightMultipliers = new Dictionary<int, float>();

	private ERoomRuleTab mCurrentTab;

	public ERoomRuleTab CurrentTab => mCurrentTab;

	public bool HasDraftValues
	{
		get
		{
			if (mDraftRuleValues.Count <= 0)
			{
				return mDraftItemValues.Count > 0;
			}
			return true;
		}
	}

	internal string SelectedLocalPresetId { get; set; }

	public IReadOnlyDictionary<int, float> ItemWeightMultipliers => mItemWeightMultipliers;

	public event Action RuleValuesChanged;

	public bool HasNonDefaultTelemetryRules()
	{
		if (mCurrentTab != ERoomRuleTab.Custom)
		{
			return false;
		}
		foreach (KeyValuePair<ERoomRuleId, RoomRuleData> item in mRuleDataDic)
		{
			if (!TelemetryRuleValuesEqual(GetValueForTab(item.Key, mCurrentTab), GetDefaultValue(item.Value)))
			{
				return true;
			}
		}
		foreach (KeyValuePair<int, RoomRuleData> item2 in mItemRuleDataDic)
		{
			if (!TelemetryRuleValuesEqual(GetItemValueForTab(item2.Key, mCurrentTab), GetDefaultValue(item2.Value)))
			{
				return true;
			}
		}
		return false;
	}

	private static bool TelemetryRuleValuesEqual(string current, string baseline)
	{
		if (string.Equals(current, baseline, StringComparison.Ordinal))
		{
			return true;
		}
		if (double.TryParse(current, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && double.TryParse(baseline, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && !double.IsNaN(result) && !double.IsInfinity(result))
		{
			return result == result2;
		}
		return false;
	}

	public void InitData(RoomRuleConfig ruleConfig)
	{
		SelectedLocalPresetId = null;
		mRuleDataDic.Clear();
		mDefaultSliderText.Clear();
		mGameplayNumbers.Clear();
		ClassroomManager.InvalidateMechanismProgress();
		mCustomRuleValueDic.Clear();
		mItemRuleDataDic.Clear();
		mCustomItemRuleValueDic.Clear();
		mItemWeightMultipliers.Clear();
		mDraftRuleValues.Clear();
		mDraftItemValues.Clear();
		mCurrentTab = ERoomRuleTab.Default;
		if (ruleConfig == null)
		{
			DebugUtil.LogE("[RoomRuleDataManager] RoomRuleConfig is nil");
			return;
		}
		IReadOnlyList<RoomRuleData> rules = ruleConfig.Rules;
		for (int i = 0; i < rules.Count; i++)
		{
			RoomRuleData roomRuleData = rules[i];
			if (roomRuleData == null)
			{
				DebugUtil.LogE($"[RoomRuleDataManager] 规则配置为空，Index:{i}");
			}
			else if (roomRuleData.Category == ERoomRuleCategory.Props)
			{
				if (roomRuleData.ItemID <= 0)
				{
					DebugUtil.LogE($"[RoomRuleDataManager] 道具 ItemID 未设置，Index:{i}");
				}
				else if (!mItemRuleDataDic.TryAdd(roomRuleData.ItemID, roomRuleData))
				{
					DebugUtil.LogE($"[RoomRuleDataManager] 存在重复道具 ID：{roomRuleData.ItemID}");
				}
			}
			else if (roomRuleData.RuleId == ERoomRuleId.None)
			{
				DebugUtil.LogE($"[RoomRuleDataManager] 非道具规则 RuleId 未设置，Index:{i}");
			}
			else if (!mRuleDataDic.TryAdd(roomRuleData.RuleId, roomRuleData))
			{
				DebugUtil.LogE($"[RoomRuleDataManager] 存在重复规则 ID：{roomRuleData.RuleId}");
			}
		}
		RefreshItemWeightMultipliers();
	}

	public void ClearRoomData()
	{
		SelectedLocalPresetId = null;
		mCustomRuleValueDic.Clear();
		mCustomItemRuleValueDic.Clear();
		mDraftRuleValues.Clear();
		mDraftItemValues.Clear();
		mCurrentTab = ERoomRuleTab.Default;
		ClassroomManager.InvalidateMechanismProgress();
		RefreshItemWeightMultipliers();
		RuleValuesChanged?.Invoke();
	}

	public bool CanSetInClassState()
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass)
		{
			return true;
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomSetting_P_Operation_No");
		return false;
	}

	public bool CanSetInHost()
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return true;
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomSettting_P_CanotOperation");
		return false;
	}

	public bool TryGetRuleData(ERoomRuleId ruleId, out RoomRuleData ruleData)
	{
		return mRuleDataDic.TryGetValue(ruleId, out ruleData);
	}

	public bool TryGetRuleData(ERoomRuleCategory category, ERoomRuleId ruleId, int itemId, out RoomRuleData ruleData)
	{
		if (category != ERoomRuleCategory.Props)
		{
			return mRuleDataDic.TryGetValue(ruleId, out ruleData);
		}
		return mItemRuleDataDic.TryGetValue(itemId, out ruleData);
	}

	public float GetItemWeightMultiplier(int itemId)
	{
		if (!mItemWeightMultipliers.TryGetValue(itemId, out var value))
		{
			return 1f;
		}
		return value;
	}

	private void RefreshItemWeightMultipliers()
	{
		mItemWeightMultipliers.Clear();
		foreach (int key in mItemRuleDataDic.Keys)
		{
			UpdateItemWeightMultiplier(key);
		}
	}

	private void UpdateItemWeightMultiplier(int itemId)
	{
		RoomRuleData roomRuleData = mItemRuleDataDic[itemId];
		string itemValueForTab = GetItemValueForTab(itemId, mCurrentTab);
		float num = 1f;
		if (float.TryParse(itemValueForTab, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !float.IsNaN(result) && !float.IsInfinity(result))
		{
			num = Math.Max(0f, roomRuleData.IsPercentage ? (result / 100f) : result);
		}
		if (num == 1f)
		{
			mItemWeightMultipliers.Remove(itemId);
		}
		else
		{
			mItemWeightMultipliers[itemId] = num;
		}
	}

	public float GetSliderMaxValue(RoomRuleData ruleData)
	{
		if (ruleData.Category != ERoomRuleCategory.Props && ruleData.RuleId == ERoomRuleId.ClassTeacherCount)
		{
			int num = (MonoSingletonT<RoomManager>.IsSingletonActive() ? MonoSingletonT<RoomManager>.Instance.PlayerLimit : 8);
			return Math.Max(0, num - 1);
		}
		return ruleData.MaxValue;
	}

	public bool TryGetSliderRange(RoomRuleData ruleData, out float minValue, out float maxValue, bool useRoomCapacity = true)
	{
		minValue = 0f;
		maxValue = 0f;
		if (ruleData == null || ruleData.ValueType != ERoomRuleValueType.Slider)
		{
			return false;
		}
		maxValue = GetSliderMaxValue(ruleData);
		minValue = ruleData.MinValue;
		if (!useRoomCapacity && ruleData.Category != ERoomRuleCategory.Props && ruleData.RuleId == ERoomRuleId.ClassTeacherCount)
		{
			minValue = 0f;
			maxValue = 7f;
		}
		if (float.IsNaN(minValue) || float.IsInfinity(minValue) || float.IsNaN(maxValue) || float.IsInfinity(maxValue))
		{
			return false;
		}
		minValue = Math.Min(minValue, maxValue);
		if (ruleData.WholeNumbers)
		{
			minValue = (float)Math.Ceiling(minValue);
			maxValue = (float)Math.Floor(maxValue);
		}
		return minValue <= maxValue;
	}

	public bool TryNormalizeSliderValue(RoomRuleData ruleData, float input, out float value, bool useRoomCapacity = true)
	{
		value = 0f;
		if (float.IsNaN(input) || float.IsInfinity(input) || !TryGetSliderRange(ruleData, out var minValue, out var maxValue, useRoomCapacity))
		{
			return false;
		}
		value = (ruleData.WholeNumbers ? ((float)Math.Round(input)) : input);
		value = Math.Min(maxValue, Math.Max(minValue, value));
		return true;
	}

	private string ClampTeacherCount(ERoomRuleId ruleId, string value)
	{
		if (ruleId == ERoomRuleId.ClassTeacherCount && mRuleDataDic.TryGetValue(ruleId, out var value2) && int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			int num = (int)GetSliderMaxValue(value2);
			int val = Math.Min((int)value2.MinValue, num);
			return Math.Min(num, Math.Max(val, result)).ToString(CultureInfo.InvariantCulture);
		}
		return value;
	}

	public int GetCurrentIntValue(ERoomRuleId ruleId)
	{
		return GetCurrentNumbers(ruleId).Integer;
	}

	public float GetCurrentFloatValue(ERoomRuleId ruleId)
	{
		float item = GetCurrentNumbers(ruleId).Number;
		if (mRuleDataDic.TryGetValue(ruleId, out var value) && value != null && value.IsPercentage)
		{
			return item / 100f;
		}
		return item;
	}

	public bool GetCurrentBoolValue(ERoomRuleId ruleId)
	{
		return GetCurrentIntValue(ruleId) == 1;
	}

	public string GetValueForTab(ERoomRuleId ruleId, ERoomRuleTab tab)
	{
		if (tab == ERoomRuleTab.Custom && mCustomRuleValueDic.TryGetValue(ruleId, out var value))
		{
			return ClampTeacherCount(ruleId, value);
		}
		if (!mRuleDataDic.TryGetValue(ruleId, out var value2) || value2 == null)
		{
			return null;
		}
		return GetDefaultValue(value2);
	}

	public string GetValueForTab(ERoomRuleCategory category, ERoomRuleId ruleId, int itemId, ERoomRuleTab tab)
	{
		if (category != ERoomRuleCategory.Props)
		{
			return GetValueForTab(ruleId, tab);
		}
		return GetItemValueForTab(itemId, tab);
	}

	private string GetItemValueForTab(int itemId, ERoomRuleTab tab)
	{
		if (tab == ERoomRuleTab.Custom && mCustomItemRuleValueDic.TryGetValue(itemId, out var value))
		{
			return value;
		}
		if (!mItemRuleDataDic.TryGetValue(itemId, out var value2))
		{
			return null;
		}
		return GetDefaultValue(value2);
	}

	public string GetDraftValueForTab(ERoomRuleCategory category, ERoomRuleId ruleId, int itemId, ERoomRuleTab tab)
	{
		if (tab == ERoomRuleTab.Custom)
		{
			string value2;
			if (category == ERoomRuleCategory.Props)
			{
				if (mDraftItemValues.TryGetValue(itemId, out var value))
				{
					return value;
				}
			}
			else if (mDraftRuleValues.TryGetValue(ruleId, out value2))
			{
				return ClampTeacherCount(ruleId, value2);
			}
		}
		return GetValueForTab(category, ruleId, itemId, tab);
	}

	public void SetDraftValue(ERoomRuleCategory category, ERoomRuleId ruleId, int itemId, string value)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || !TryGetRuleData(category, ruleId, itemId, out var ruleData))
		{
			return;
		}
		if (category != ERoomRuleCategory.Props)
		{
			value = ClampTeacherCount(ruleId, value);
		}
		if (!IsValidRuleValue(ruleData, value))
		{
			return;
		}
		string valueForTab = GetValueForTab(category, ruleId, itemId, ERoomRuleTab.Custom);
		bool flag = value == valueForTab || (ruleData.ValueType == ERoomRuleValueType.Slider && float.TryParse(valueForTab, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && float.Parse(value, CultureInfo.InvariantCulture) == result);
		if (category == ERoomRuleCategory.Props)
		{
			if (flag)
			{
				mDraftItemValues.Remove(itemId);
			}
			else
			{
				mDraftItemValues[itemId] = value;
			}
		}
		else if (flag)
		{
			mDraftRuleValues.Remove(ruleId);
		}
		else
		{
			mDraftRuleValues[ruleId] = value;
		}
	}

	public void DiscardDraftValues()
	{
		mDraftRuleValues.Clear();
		mDraftItemValues.Clear();
	}

	public bool TryRestoreDefaultRules(out List<RoomRuleValue> values)
	{
		values = null;
		if (!CanSetInHost() || !CanSetInClassState())
		{
			return false;
		}
		List<RoomRuleValue> list = BuildRuleValuesSnapshot(fromDraft: false, fromDefaults: true);
		if (!TryApplyRuleValues(isCustomRules: false, list))
		{
			return false;
		}
		values = list;
		return true;
	}

	public bool TrySaveRules(ERoomRuleTab tab, out List<RoomRuleValue> values)
	{
		if (tab == ERoomRuleTab.Custom && HasDraftValues)
		{
			return TrySaveDraftValues(out values);
		}
		values = null;
		if (!CanSetInHost() || !CanSetInClassState())
		{
			return false;
		}
		values = GetRuleValuesSnapshot();
		SetCurrentTab(tab);
		return true;
	}

	public bool TrySaveDraftValues(out List<RoomRuleValue> values)
	{
		values = null;
		if (!CanSetInHost() || !CanSetInClassState())
		{
			return false;
		}
		List<RoomRuleValue> list = BuildRuleValuesSnapshot(fromDraft: true);
		if (!TryApplyRuleValues(isCustomRules: true, list))
		{
			return false;
		}
		values = list;
		return true;
	}

	public void SetCurrentTab(ERoomRuleTab tab)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && mCurrentTab != tab)
		{
			mCurrentTab = tab;
			ClassroomManager.InvalidateMechanismProgress();
			RefreshItemWeightMultipliers();
			RuleValuesChanged?.Invoke();
		}
	}

	public void SetCustomValue(ERoomRuleId ruleId, string value)
	{
		if (!mRuleDataDic.TryGetValue(ruleId, out var value2))
		{
			return;
		}
		value = ClampTeacherCount(ruleId, value);
		if (IsValidRuleValue(value2, value))
		{
			mCustomRuleValueDic[ruleId] = value;
			if (ruleId == ERoomRuleId.ClassWZDDD)
			{
				ClassroomManager.InvalidateMechanismProgress();
			}
		}
	}

	public void SetCustomValue(ERoomRuleCategory category, ERoomRuleId ruleId, int itemId, string value)
	{
		RoomRuleData value2;
		if (category != ERoomRuleCategory.Props)
		{
			SetCustomValue(ruleId, value);
		}
		else if (mItemRuleDataDic.TryGetValue(itemId, out value2) && IsValidRuleValue(value2, value))
		{
			mCustomItemRuleValueDic[itemId] = value;
			if (mCurrentTab == ERoomRuleTab.Custom)
			{
				UpdateItemWeightMultiplier(itemId);
			}
		}
	}

	public void ResetCustomValuesToDefault()
	{
		ClassroomManager.InvalidateMechanismProgress();
		mCustomRuleValueDic.Clear();
		foreach (KeyValuePair<ERoomRuleId, RoomRuleData> item in mRuleDataDic)
		{
			mCustomRuleValueDic[item.Key] = GetDefaultValue(item.Value);
		}
		mCustomItemRuleValueDic.Clear();
		foreach (KeyValuePair<int, RoomRuleData> item2 in mItemRuleDataDic)
		{
			mCustomItemRuleValueDic[item2.Key] = GetDefaultValue(item2.Value);
		}
		RefreshItemWeightMultipliers();
	}

	public List<RoomRuleValue> GetRuleValuesSnapshot()
	{
		return BuildRuleValuesSnapshot(fromDraft: false);
	}

	internal List<RoomRuleValue> GetPresetSnapshot()
	{
		return BuildRuleValuesSnapshot(fromDraft: true);
	}

	internal bool TryLoadPresetDraft(IReadOnlyList<RoomRuleValue> values)
	{
		if (!CanSetInHost() || !CanSetInClassState())
		{
			return false;
		}
		Dictionary<(ERoomRuleCategory, int), string> dictionary = new Dictionary<(ERoomRuleCategory, int), string>();
		foreach (RoomRuleValue value3 in values)
		{
			int item = ((value3.Category == ERoomRuleCategory.Props) ? value3.ItemID : ((int)value3.RuleId));
			dictionary.TryAdd((value3.Category, item), value3.Value);
		}
		List<RoomRuleValue> list = BuildRuleValuesSnapshot(fromDraft: false, fromDefaults: true);
		for (int i = 0; i < list.Count; i++)
		{
			RoomRuleValue value = list[i];
			int item2 = ((value.Category == ERoomRuleCategory.Props) ? value.ItemID : ((int)value.RuleId));
			if (dictionary.TryGetValue((value.Category, item2), out var value2) && TryGetRuleData(value.Category, value.RuleId, value.ItemID, out var ruleData))
			{
				value.Value = GetValidSnapshotValue(ruleData, value2);
				list[i] = value;
			}
		}
		DiscardDraftValues();
		foreach (RoomRuleValue item3 in list)
		{
			SetDraftValue(item3.Category, item3.RuleId, item3.ItemID, item3.Value);
		}
		return true;
	}

	private List<RoomRuleValue> BuildRuleValuesSnapshot(bool fromDraft, bool fromDefaults = false)
	{
		List<RoomRuleValue> list = new List<RoomRuleValue>(mRuleDataDic.Count + mItemRuleDataDic.Count);
		foreach (KeyValuePair<ERoomRuleId, RoomRuleData> item in mRuleDataDic)
		{
			string value;
			if (fromDraft)
			{
				value = GetDraftValueForTab(item.Value.Category, item.Key, 0, ERoomRuleTab.Custom);
			}
			else if (fromDefaults || !mCustomRuleValueDic.TryGetValue(item.Key, out value))
			{
				value = GetDefaultValue(item.Value, useRoomCapacity: false);
			}
			string validSnapshotValue = GetValidSnapshotValue(item.Value, value, fromDraft);
			if (!fromDraft && !fromDefaults && validSnapshotValue != value)
			{
				mCustomRuleValueDic[item.Key] = validSnapshotValue;
			}
			list.Add(new RoomRuleValue
			{
				Category = item.Value.Category,
				RuleId = item.Key,
				Value = validSnapshotValue
			});
		}
		bool flag = false;
		foreach (KeyValuePair<int, RoomRuleData> item2 in mItemRuleDataDic)
		{
			string text = (fromDraft ? GetDraftValueForTab(ERoomRuleCategory.Props, ERoomRuleId.None, item2.Key, ERoomRuleTab.Custom) : GetItemValueForTab(item2.Key, (!fromDefaults) ? ERoomRuleTab.Custom : ERoomRuleTab.Default));
			string validSnapshotValue2 = GetValidSnapshotValue(item2.Value, text);
			if (!fromDraft && !fromDefaults && validSnapshotValue2 != text)
			{
				mCustomItemRuleValueDic[item2.Key] = validSnapshotValue2;
				flag = true;
			}
			list.Add(new RoomRuleValue
			{
				Category = ERoomRuleCategory.Props,
				RuleId = ERoomRuleId.None,
				ItemID = item2.Key,
				Value = validSnapshotValue2
			});
		}
		if (flag)
		{
			RefreshItemWeightMultipliers();
		}
		return list;
	}

	private string GetValidSnapshotValue(RoomRuleData ruleData, string value, bool useRoomCapacity = true)
	{
		if (IsValidRuleValue(ruleData, value, useRoomCapacity))
		{
			return value;
		}
		if (ruleData.ValueType == ERoomRuleValueType.Slider && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && TryNormalizeSliderValue(ruleData, result, out var value2, useRoomCapacity))
		{
			return value2.ToString("R", CultureInfo.InvariantCulture);
		}
		string defaultValue = GetDefaultValue(ruleData, useRoomCapacity);
		if (IsValidRuleValue(ruleData, defaultValue, useRoomCapacity))
		{
			return defaultValue;
		}
		throw new InvalidOperationException($"房间规则没有合法值，RuleId:{ruleData.RuleId}, ItemID:{ruleData.ItemID}");
	}

	public bool TryApplyRuleValues(bool isCustomRules, List<RoomRuleValue> values)
	{
		if (values == null || values.Count != mRuleDataDic.Count + mItemRuleDataDic.Count)
		{
			return false;
		}
		Dictionary<ERoomRuleId, string> dictionary = new Dictionary<ERoomRuleId, string>(values.Count);
		Dictionary<int, string> dictionary2 = new Dictionary<int, string>(mItemRuleDataDic.Count);
		for (int i = 0; i < values.Count; i++)
		{
			RoomRuleValue roomRuleValue = values[i];
			RoomRuleData value2;
			if (roomRuleValue.Category == ERoomRuleCategory.Props)
			{
				if (!mItemRuleDataDic.TryGetValue(roomRuleValue.ItemID, out var value) || !IsValidRuleValue(value, roomRuleValue.Value) || !dictionary2.TryAdd(roomRuleValue.ItemID, roomRuleValue.Value))
				{
					return false;
				}
			}
			else if (!mRuleDataDic.TryGetValue(roomRuleValue.RuleId, out value2) || value2.Category != roomRuleValue.Category || !IsValidRuleValue(value2, roomRuleValue.Value, useRoomCapacity: false) || !dictionary.TryAdd(roomRuleValue.RuleId, roomRuleValue.Value))
			{
				return false;
			}
		}
		mCustomRuleValueDic.Clear();
		foreach (KeyValuePair<ERoomRuleId, string> item in dictionary)
		{
			mCustomRuleValueDic[item.Key] = item.Value;
		}
		mCustomItemRuleValueDic.Clear();
		foreach (KeyValuePair<int, string> item2 in dictionary2)
		{
			mCustomItemRuleValueDic[item2.Key] = item2.Value;
		}
		mDraftRuleValues.Clear();
		mDraftItemValues.Clear();
		ClassroomManager.InvalidateMechanismProgress();
		mCurrentTab = (isCustomRules ? ERoomRuleTab.Custom : ERoomRuleTab.Default);
		RefreshItemWeightMultipliers();
		RuleValuesChanged?.Invoke();
		return true;
	}

	private (string Text, int Integer, float Number) GetCurrentNumbers(ERoomRuleId ruleId)
	{
		string valueForTab = GetValueForTab(ruleId, mCurrentTab);
		if (valueForTab == null)
		{
			return default;
		}
		if (mGameplayNumbers.TryGetValue(ruleId, out (string, int, float) value) && value.Item1 == valueForTab)
		{
			return value;
		}
		int.TryParse(valueForTab, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result);
		float.TryParse(valueForTab, NumberStyles.Float, CultureInfo.InvariantCulture, out var result2);
		return mGameplayNumbers[ruleId] = (valueForTab, result, result2);
	}

	private bool IsValidRuleValue(RoomRuleData ruleData, string value, bool useRoomCapacity = true)
	{
		if (ruleData.ValueType == ERoomRuleValueType.Slider)
		{
			if (!TryGetSliderRange(ruleData, out var minValue, out var maxValue, useRoomCapacity) || !float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || float.IsNaN(result) || float.IsInfinity(result) || result < minValue || result > maxValue)
			{
				return false;
			}
			if (ruleData.WholeNumbers)
			{
				return (double)result == Math.Round(result);
			}
			return true;
		}
		if (ruleData.Options == null)
		{
			return false;
		}
		for (int i = 0; i < ruleData.Options.Count; i++)
		{
			if (ruleData.Options[i] != null && ruleData.Options[i].Value == value)
			{
				return true;
			}
		}
		return false;
	}

	private string GetDefaultValue(RoomRuleData ruleData, bool useRoomCapacity = true)
	{
		if (ruleData.ValueType == ERoomRuleValueType.Slider)
		{
			float num = (TryNormalizeSliderValue(ruleData, ruleData.DefaultValue, out var value, useRoomCapacity) ? value : ruleData.DefaultValue);
			if (mDefaultSliderText.TryGetValue(ruleData, out (float, string) value2) && value2.Item1.Equals(num))
			{
				return value2.Item2;
			}
			string text = num.ToString("R", CultureInfo.InvariantCulture);
			mDefaultSliderText[ruleData] = (num, text);
			return text;
		}
		if (ruleData.Options == null || ruleData.Options.Count <= 0)
		{
			return string.Empty;
		}
		return ruleData.Options[0].Value;
	}
}
