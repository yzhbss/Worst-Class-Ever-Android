using System;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RoomRulePanel : UIPanel
{
	[SerializeField]
	[Tooltip("默认规则页签。")]
	private Toggle mDefaultToggle;

	[SerializeField]
	[Tooltip("自定义规则页签。")]
	private Toggle mCustomToggle;

	[SerializeField]
	[Tooltip("重置自定义规则，启用默认规则并同步。")]
	private Button mRecoverDefaultButton;

	[SerializeField]
	[Tooltip("保存并同步房规草稿。")]
	private Button mSyncDataBtn;

	[SerializeField]
	private TextEx mSaveLabel;

	[SerializeField]
	private Outline mSaveLabelOutline;

	[SerializeField]
	private Color mSaveLabelColor = Color.white;

	[SerializeField]
	private Color mUnchangedLabelColor = new Color(0.439f, 0.231f, 0.133f, 1f);

	public const string SaveKey = "UI_RoomSettting_P_Rule_Save";

	[SerializeField]
	[Tooltip("所有规则共用的条目 Prefab，具体身份和值由配置绑定。")]
	private RuleItem mRuleItemTemplate;

	[SerializeField]
	private RectTransform mClassRoot;

	[SerializeField]
	private RectTransform mPropsRoot;

	[SerializeField]
	private RectTransform mTeacherRoot;

	[SerializeField]
	private RectTransform mStudentRoot;

	[SerializeField]
	private RoomRulePresetPanel mRulePresets;

	private readonly List<RuleItem> mRuleItems = new List<RuleItem>();

	private RoomRuleDataManager mRuleDataManager;

	private bool mDataInitialized;

	private bool mInitialized;

	private bool mApplyingRuleValues;

	private bool mRulesEditable;

	private ERoomRuleTab mViewingTab;

	private int mDisplayedPlayerLimit;

	private RectTransform mHintRoot;

	private Text mHintText;

	private RectTransform mHintTarget;

	private readonly Vector3[] mHintCorners = new Vector3[4];

	private readonly List<List<RuleItem>> mNavigationRows = new List<List<RuleItem>>();

	private readonly GeneratedNavigation mNavigation = new GeneratedNavigation();

	private Selectable mPageTab;

	private static readonly Vector2 HintTextAnchorMin = new Vector2(0.14f, 0.22f);

	private static readonly Vector2 HintTextAnchorMax = new Vector2(0.86f, 0.88f);

	public Selectable FirstRule
	{
		get
		{
			if (mViewingTab != ERoomRuleTab.Custom)
			{
				return mDefaultToggle;
			}
			return mCustomToggle;
		}
	}

	public bool HasUnsavedChanges
	{
		get
		{
			if (mInitialized && MonoSingletonT<NetManager>.Instance.IsHost())
			{
				if (mViewingTab == mRuleDataManager.CurrentTab)
				{
					if (mViewingTab == ERoomRuleTab.Custom)
					{
						return mRuleDataManager.HasDraftValues;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	internal bool IsPresetListOpen => mRulePresets?.IsListOpen ?? false;

	public void SetHintTemplate(GameObject template)
	{
		if (!(template == null) && !(mHintRoot != null))
		{
			mHintRoot = UnityEngine.Object.Instantiate(template, base.transform).GetComponent<RectTransform>();
			mHintRoot.name = "RuleHint";
			mHintText = mHintRoot.GetComponentInChildren<Text>(includeInactive: true);
			CanvasGroup canvasGroup = mHintRoot.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = mHintRoot.gameObject.AddComponent<CanvasGroup>();
			}
			canvasGroup.blocksRaycasts = false;
			canvasGroup.interactable = false;
			if (mHintText != null)
			{
				RectTransform rectTransform = mHintText.rectTransform;
				rectTransform.anchorMin = HintTextAnchorMin;
				rectTransform.anchorMax = HintTextAnchorMax;
				rectTransform.offsetMin = Vector2.zero;
				rectTransform.offsetMax = Vector2.zero;
				mHintText.horizontalOverflow = HorizontalWrapMode.Wrap;
				mHintText.verticalOverflow = VerticalWrapMode.Overflow;
				mHintText.resizeTextForBestFit = false;
				mHintText.alignment = TextAnchor.UpperLeft;
			}
			HideRuleHint();
		}
	}

	private void ShowRuleHint(RoomRuleData rule, RectTransform target)
	{
		if (!(mHintRoot == null) && !(mHintText == null) && !(target == null))
		{
			string key = ((rule.Category == ERoomRuleCategory.Props) ? "UI_RoomSettting_P_Props_Hint" : (rule.GetNameKey() + "_Hint"));
			string text = SingletonT<LocalizationMgr>.Instance.GetText(key);
			mHintRoot.gameObject.SetActive(value: true);
			mHintRoot.SetAsLastSibling();
			mHintRoot.pivot = new Vector2(0f, 1f);
			mHintRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, 420f);
			mHintText.SetText(text);
			float x = mHintRoot.rect.width * (HintTextAnchorMax.x - HintTextAnchorMin.x);
			TextGenerationSettings generationSettings = mHintText.GetGenerationSettings(new Vector2(x, 0f));
			float size = Mathf.Ceil((mHintText.cachedTextGeneratorForLayout.GetPreferredHeight(text, generationSettings) / mHintText.pixelsPerUnit + 4f) / (HintTextAnchorMax.y - HintTextAnchorMin.y));
			mHintRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size);
			mHintTarget = target;
			PositionRuleHint();
		}
	}

	private void PositionRuleHint()
	{
		if (!(mHintTarget == null) && mHintRoot.gameObject.activeSelf)
		{
			mHintRoot.position = mHintTarget.TransformPoint(new Vector3(mHintTarget.rect.xMin, mHintTarget.rect.yMin - 8f));
			RectTransform rectTransform = (RectTransform)base.transform;
			mHintRoot.GetWorldCorners(mHintCorners);
			Vector3 vector = rectTransform.InverseTransformPoint(mHintCorners[0]);
			Vector3 vector2 = rectTransform.InverseTransformPoint(mHintCorners[2]);
			float x = Mathf.Max(0f, rectTransform.rect.xMin - vector.x) - Mathf.Max(0f, vector2.x - rectTransform.rect.xMax);
			float y = Mathf.Max(0f, rectTransform.rect.yMin - vector.y) - Mathf.Max(0f, vector2.y - rectTransform.rect.yMax);
			mHintRoot.position += rectTransform.TransformVector(new Vector3(x, y));
		}
	}

	private void HideRuleHint()
	{
		mHintTarget = null;
		if (mHintRoot != null)
		{
			mHintRoot.gameObject.SetActive(value: false);
		}
	}

	private void OnEnable()
	{
		Canvas.willRenderCanvases += PositionRuleHint;
	}

	private void OnDisable()
	{
		Canvas.willRenderCanvases -= PositionRuleHint;
		HideRuleHint();
	}

	public void InitData()
	{
		if (!mDataInitialized)
		{
			mRuleDataManager = SingletonT<RoomRuleDataManager>.Instance;
			mRulePresets?.Initialize(mRuleDataManager, () =>
			{
				SelectTab(mViewingTab);
			}, WireRuleNavigation);
			CreateConfiguredRuleItems();
			InitializeRuleItems();
			mDataInitialized = true;
		}
	}

	private void CreateConfiguredRuleItems()
	{
		HashSet<ERoomRuleId> hashSet = new HashSet<ERoomRuleId>();
		HashSet<int> hashSet2 = new HashSet<int>();
		foreach (RoomRuleData rule in ConfigManager.RoomRuleConfig.Rules)
		{
			if (rule != null && mRuleDataManager.TryGetRuleData(rule.Category, rule.RuleId, rule.ItemID, out var _))
			{
				if (!((rule.Category == ERoomRuleCategory.Props) ? hashSet2.Add(rule.ItemID) : hashSet.Add(rule.RuleId)))
				{
					Debug.LogError($"房间规则配置重复，RuleId:{rule.RuleId}, ItemID:{rule.ItemID}", this);
					continue;
				}
				if (mRuleItemTemplate == null)
				{
					Debug.LogError("[Port] RoomRulePanel.mRuleItemTemplate 为空，跳过规则项实例化");
					break;
				}
				RuleItem ruleItem = UnityEngine.Object.Instantiate(mRuleItemTemplate, GetCategoryRoot(rule.Category));
				ruleItem.name = "RuleItem_" + ((rule.Category == ERoomRuleCategory.Props) ? rule.ItemID.ToString() : rule.RuleId.ToString());
				ruleItem.ConfigureRuleIdentity(rule);
				ruleItem.gameObject.SetActive(value: true);
				mRuleItems.Add(ruleItem);
			}
		}
		RefreshRuleListLayout();
	}

	private static int ColumnCount(RectTransform root, GridLayoutGroup grid)
	{
		if (grid.constraint != GridLayoutGroup.Constraint.FixedColumnCount)
		{
			return Mathf.Max(1, Mathf.FloorToInt((root.rect.width - (float)grid.padding.horizontal + grid.spacing.x) / (grid.cellSize.x + grid.spacing.x)));
		}
		return Mathf.Max(1, grid.constraintCount);
	}

	private RectTransform GetCategoryRoot(ERoomRuleCategory category)
	{
		return category switch
		{
			ERoomRuleCategory.Class => mClassRoot, 
			ERoomRuleCategory.Props => mPropsRoot, 
			ERoomRuleCategory.Teacher => mTeacherRoot, 
			ERoomRuleCategory.Student => mStudentRoot, 
			_ => throw new ArgumentOutOfRangeException("category", category, null), 
		};
	}

	private void RefreshRuleListLayout()
	{
		RectTransform[] array = new RectTransform[4] { mClassRoot, mPropsRoot, mTeacherRoot, mStudentRoot };
		RectTransform rectTransform = (RectTransform)mClassRoot.parent;
		VerticalLayoutGroup component = rectTransform.GetComponent<VerticalLayoutGroup>();
		float num = (float)component.padding.vertical + component.spacing * (float)(array.Length - 1);
		RectTransform[] array2 = array;
		foreach (RectTransform root in array2)
		{
			GridLayoutGroup component2 = root.GetComponent<GridLayoutGroup>();
			int num2 = ColumnCount(root, component2);
			int num3 = Mathf.CeilToInt((float)mRuleItems.FindAll((RuleItem item) => item.transform.parent == root).Count / (float)num2);
			float num4 = (float)component2.padding.vertical + (float)num3 * component2.cellSize.y + (float)Mathf.Max(0, num3 - 1) * component2.spacing.y;
			root.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num4);
			num += num4;
			LayoutRebuilder.MarkLayoutForRebuild(root);
		}
		rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, num);
		LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
	}

	private void InitializeRuleItems()
	{
		for (int i = 0; i < mRuleItems.Count; i++)
		{
			RuleItem ruleItem = mRuleItems[i];
			if (ruleItem != null)
			{
				ruleItem.InitData(mRuleDataManager, OnRuleValueChanged);
				ruleItem.SetHintCallbacks(ShowRuleHint, HideRuleHint);
			}
		}
	}

	public void InitPanel()
	{
		if (!mInitialized)
		{
			mInitialized = true;
			if (!mDataInitialized)
			{
				InitData();
			}
			mRuleDataManager.RuleValuesChanged += OnSynchronizedRuleValuesChanged;
			MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged += OnRoomSettingsChanged;
			MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
			mDefaultToggle?.onValueChanged.AddListener(OnDefaultToggleChanged);
			mCustomToggle?.onValueChanged.AddListener(OnCustomToggleChanged);
			mRecoverDefaultButton?.onClick.AddListener(OnRecoverDefaultClick);
			mSyncDataBtn?.onClick.AddListener(OnSyncDataClick);
			RefreshDropdownOptions();
			SelectSavedOrDraftTab();
		}
	}

	private void OnSettingChanged(ESettingType type, string _)
	{
		if (type == ESettingType.Language)
		{
			HideRuleHint();
			RefreshDropdownOptions();
		}
	}

	private void RefreshDropdownOptions()
	{
		ELanguage currentLanguage = SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage();
		foreach (RuleItem mRuleItem in mRuleItems)
		{
			if (mRuleItem != null)
			{
				mRuleItem.RefreshDropdownOptions(currentLanguage);
			}
		}
	}

	public void FreshPanel(Selectable pageTab)
	{
		base.gameObject.SetActive(value: true);
		if (!mInitialized)
		{
			InitPanel();
		}
		else if (mRulesEditable != MonoSingletonT<NetManager>.Instance.IsHost())
		{
			SelectTab(mViewingTab);
		}
		mPageTab = pageTab;
		LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)mClassRoot.parent);
		mNavigationRows.Clear();
		foreach (RectTransform item in mClassRoot.parent)
		{
			GridLayoutGroup component = item.GetComponent<GridLayoutGroup>();
			if (component == null)
			{
				continue;
			}
			int num = ColumnCount(item, component);
			int num2 = 0;
			foreach (Transform item2 in item)
			{
				if (item2.gameObject.activeSelf && item2.TryGetComponent<RuleItem>(out var component2))
				{
					if (num2++ % num == 0)
					{
						mNavigationRows.Add(new List<RuleItem>(num));
					}
					mNavigationRows[mNavigationRows.Count - 1].Add(component2);
				}
			}
		}
		WireRuleNavigation();
	}

	private Button NameAt(int row, int column)
	{
		List<RuleItem> list = mNavigationRows[row];
		return list[Mathf.Min(column, list.Count - 1)].NameButton;
	}

	private static Button AvailableButton(Button button)
	{
		if (!button.isActiveAndEnabled || !button.interactable)
		{
			return null;
		}
		return button;
	}

	private void WireRuleNavigation()
	{
		if (mPageTab == null)
		{
			return;
		}
		Button button = AvailableButton(mRecoverDefaultButton);
		Button button2 = AvailableButton(mSyncDataBtn);
		Selectable selectable = mRulePresets?.ListButton;
		Selectable selectable2 = mRulePresets?.SaveButton ?? selectable;
		int num = mNavigationRows.Count - 1;
		Selectable down = ((num >= 0) ? NameAt(0, 0) : (selectable ?? button ?? button2));
		Selectable down2 = ((num >= 0) ? NameAt(0, 1) : (selectable2 ?? button2 ?? button));
		mNavigation.Set(mDefaultToggle, mPageTab, down, null, mCustomToggle);
		mNavigation.Set(mCustomToggle, mPageTab, down2, mDefaultToggle);
		for (int i = 0; i <= num; i++)
		{
			List<RuleItem> list = mNavigationRows[i];
			for (int j = 0; j < list.Count; j++)
			{
				Selectable up = ((i > 0) ? ((Selectable)NameAt(i - 1, j)) : ((Selectable)((j == 0) ? mDefaultToggle : mCustomToggle)));
				Selectable down3 = ((i < num) ? NameAt(i + 1, j) : ((j == 0) ? (selectable ?? button ?? button2) : (selectable2 ?? button2 ?? button)));
				Selectable left = ((j > 0) ? list[j - 1].NameButton : FirstRule);
				Selectable right = ((j + 1 < list.Count) ? list[j + 1].NameButton : (selectable2 ?? button2 ?? button));
				list[j].SetNavigation(mNavigation, up, down3, left, right);
			}
		}
		Selectable selectable3 = ((num >= 0) ? NameAt(num, 0) : FirstRule);
		Selectable selectable4 = ((num >= 0) ? NameAt(num, 1) : FirstRule);
		mRulePresets?.WireNavigation(mNavigation, selectable3, selectable4, button ?? button2, button2 ?? button);
		if (button != null)
		{
			mNavigation.Set(button, selectable ?? selectable3, null, null, button2);
		}
		if (button2 != null)
		{
			mNavigation.Set(button2, selectable2 ?? selectable4, null, button);
		}
	}

	internal bool TryExitRuleEditor()
	{
		if (InputManager.currentControllerType != ControllerType.Joystick)
		{
			return false;
		}
		Button button = RuleNameForEditor(EventSystem.current?.currentSelectedGameObject);
		if (button == null)
		{
			return false;
		}
		button.Select();
		return true;
	}

	internal bool TryClosePresetList()
	{
		return mRulePresets?.TryCloseList() ?? false;
	}

	private Button RuleNameForEditor(GameObject selected)
	{
		if (selected == null || !selected.transform.IsChildOf(base.transform))
		{
			return null;
		}
		RuleItem componentInParent = selected.GetComponentInParent<RuleItem>();
		if (!(componentInParent != null) || !(selected != componentInParent.NameButton.gameObject))
		{
			return null;
		}
		return componentInParent.NameButton;
	}

	public void SelectSavedOrDraftTab()
	{
		SelectTab((MonoSingletonT<NetManager>.Instance.IsHost() && mRuleDataManager.HasDraftValues) ? ERoomRuleTab.Custom : mRuleDataManager.CurrentTab);
	}

	private string GetDisplayedRuleValue(RuleItem item, ERoomRuleTab tab)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return mRuleDataManager.GetValueForTab(item.Category, item.RuleId, item.ItemID, tab);
		}
		return mRuleDataManager.GetDraftValueForTab(item.Category, item.RuleId, item.ItemID, tab);
	}

	public void SelectTab(ERoomRuleTab tab)
	{
		bool flag = mViewingTab != tab;
		if (flag)
		{
			HideRuleHint();
		}
		mDisplayedPlayerLimit = MonoSingletonT<RoomManager>.Instance.PlayerLimit;
		mViewingTab = tab;
		mApplyingRuleValues = true;
		try
		{
			bool flag2 = tab == ERoomRuleTab.Custom;
			if (mDefaultToggle != null)
			{
				mDefaultToggle.SetIsOnWithoutNotify(!flag2);
			}
			if (mCustomToggle != null)
			{
				mCustomToggle.SetIsOnWithoutNotify(flag2);
			}
			for (int i = 0; i < mRuleItems.Count; i++)
			{
				RuleItem ruleItem = mRuleItems[i];
				if (ruleItem != null && ruleItem.gameObject.activeSelf)
				{
					ruleItem.SetCurrentValue(GetDisplayedRuleValue(ruleItem, tab));
				}
			}
			SetCustomTabState(flag2, flag);
		}
		finally
		{
			mApplyingRuleValues = false;
		}
	}

	public void UnInitPanel()
	{
		if (mInitialized)
		{
			mInitialized = false;
			mRuleDataManager.RuleValuesChanged -= OnSynchronizedRuleValuesChanged;
			MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged -= OnRoomSettingsChanged;
			MsgCenter.UnRegister(1001, this);
			mDefaultToggle?.onValueChanged.RemoveListener(OnDefaultToggleChanged);
			mCustomToggle?.onValueChanged.RemoveListener(OnCustomToggleChanged);
			mRecoverDefaultButton?.onClick.RemoveListener(OnRecoverDefaultClick);
			mSyncDataBtn?.onClick.RemoveListener(OnSyncDataClick);
			base.gameObject.SetActive(value: false);
		}
	}

	private void OnDefaultToggleChanged(bool isOn)
	{
		if (isOn)
		{
			OnTabSelected(ERoomRuleTab.Default);
		}
	}

	private void OnCustomToggleChanged(bool isOn)
	{
		if (isOn)
		{
			OnTabSelected(ERoomRuleTab.Custom);
		}
	}

	private void OnTabSelected(ERoomRuleTab tab)
	{
		if (!mApplyingRuleValues)
		{
			SelectTab(tab);
		}
	}

	private void SetCustomTabState(bool customTabSelected, bool tabChanged)
	{
		bool flag = MonoSingletonT<NetManager>.Instance.IsHost();
		bool num = mRulesEditable && !flag;
		mRulesEditable = flag;
		Button button = AvailableButton(mRecoverDefaultButton);
		Button button2 = AvailableButton(mSyncDataBtn);
		UIManager instance = SingletonT<UIManager>.Instance;
		UIWindow topInputWindow = instance.GetTopInputWindow();
		bool flag2 = topInputWindow != null && topInputWindow.m_WindowType != EUIWindowType.RoomSetting;
		GameObject gameObject = (flag2 ? instance.GetSavedSelection(EUIWindowType.RoomSetting) : EventSystem.current?.currentSelectedGameObject);
		Selectable selectable = (num ? RuleNameForEditor(gameObject) : null);
		if (mDefaultToggle != null)
		{
			mDefaultToggle.interactable = true;
		}
		if (mCustomToggle != null)
		{
			mCustomToggle.interactable = true;
		}
		for (int i = 0; i < mRuleItems.Count; i++)
		{
			if (mRuleItems[i] != null && mRuleItems[i].gameObject.activeSelf)
			{
				mRuleItems[i].SetInteractable(flag);
			}
		}
		if (mRecoverDefaultButton != null)
		{
			mRecoverDefaultButton.gameObject.SetActive(customTabSelected);
			mRecoverDefaultButton.interactable = customTabSelected & flag;
		}
		bool visible = customTabSelected & flag;
		bool flag3 = mRulePresets?.SetVisible(visible) ?? false;
		UpdateSaveState();
		if (!base.gameObject.activeInHierarchy)
		{
			return;
		}
		Button button3 = AvailableButton(mRecoverDefaultButton);
		Button button4 = AvailableButton(mSyncDataBtn);
		if ((tabChanged | flag3) || button != button3 || button2 != button4)
		{
			WireRuleNavigation();
			if (tabChanged && mPageTab != null)
			{
				GetComponentInParent<UIRoomSettingView>()?.RefreshHeaderNavigation();
			}
		}
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			if ((gameObject == mSyncDataBtn.gameObject && button4 == null) || (gameObject == mRecoverDefaultButton.gameObject && button3 == null))
			{
				selectable = FirstRule;
			}
			if (selectable != null && (flag2 || selectable.IsInteractable()))
			{
				instance.SwitchSelectObject(EUIWindowType.RoomSetting, selectable.gameObject);
			}
		}
	}

	private void UpdateSaveState()
	{
		bool hasUnsavedChanges = HasUnsavedChanges;
		if (mSyncDataBtn != null)
		{
			mSyncDataBtn.interactable = hasUnsavedChanges;
		}
		if (mSaveLabel != null)
		{
			mSaveLabel.color = (hasUnsavedChanges ? mSaveLabelColor : mUnchangedLabelColor);
		}
		if (mSaveLabelOutline != null)
		{
			mSaveLabelOutline.enabled = hasUnsavedChanges;
		}
	}

	private void OnRecoverDefaultClick()
	{
		if (mInitialized && MonoSingletonT<NetManager>.Instance.IsHost() && mViewingTab == ERoomRuleTab.Custom && mRuleDataManager.TryRestoreDefaultRules(out var values))
		{
			mRulePresets?.ClearSelection();
			PublishSavedRules(values);
		}
	}

	private void OnRuleValueChanged(RuleItem item)
	{
		if (mApplyingRuleValues || mRuleDataManager == null || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (!mRuleDataManager.CanSetInClassState())
		{
			SelectTab(mViewingTab);
			return;
		}
		if (item != null)
		{
			string currentValue = item.GetCurrentValue();
			if (RoomRuleSyncTrace.Enabled)
			{
				RoomRuleSyncTrace.RecordEdit(item, GetDisplayedRuleValue(item, mViewingTab), currentValue);
			}
			mRuleDataManager.SetDraftValue(item.Category, item.RuleId, item.ItemID, currentValue);
		}
		SelectTab(ERoomRuleTab.Custom);
	}

	private void OnSyncDataClick()
	{
		TrySaveChanges();
	}

	public bool TrySaveChanges()
	{
		if (!HasUnsavedChanges || !mRuleDataManager.TrySaveRules(mViewingTab, out var values))
		{
			return false;
		}
		PublishSavedRules(values);
		return true;
	}

	private void PublishSavedRules(List<RoomRuleValue> values)
	{
		SelectTab(mRuleDataManager.CurrentTab);
		RoomRuleSettings_S2C message = new RoomRuleSettings_S2C
		{
			NotifyRulesChanged = true,
			IsCustomRules = (mRuleDataManager.CurrentTab == ERoomRuleTab.Custom),
			RuleValues = values
		};
		RoomRuleSyncTrace.BeginBroadcast(message, "save_rules");
		try
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		finally
		{
			RoomRuleSyncTrace.EndBroadcast();
		}
		MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_RulesChanged"), null, 3f);
	}

	public void DiscardChanges()
	{
		mRuleDataManager.DiscardDraftValues();
		mRulePresets?.ClearSelection();
		SelectSavedOrDraftTab();
	}

	private void OnSynchronizedRuleValuesChanged()
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() && mInitialized)
		{
			SelectTab(mViewingTab);
		}
	}

	private void OnRoomSettingsChanged()
	{
		if (!mInitialized)
		{
			return;
		}
		if (mRulesEditable != MonoSingletonT<NetManager>.Instance.IsHost())
		{
			SelectTab(mViewingTab);
			return;
		}
		int playerLimit = MonoSingletonT<RoomManager>.Instance.PlayerLimit;
		if (playerLimit == mDisplayedPlayerLimit)
		{
			return;
		}
		mDisplayedPlayerLimit = playerLimit;
		for (int i = 0; i < mRuleItems.Count; i++)
		{
			RuleItem ruleItem = mRuleItems[i];
			if (ruleItem != null && ruleItem.gameObject.activeSelf && ruleItem.Category != ERoomRuleCategory.Props && ruleItem.RuleId == ERoomRuleId.ClassTeacherCount)
			{
				ruleItem.SetCurrentValue(GetDisplayedRuleValue(ruleItem, mViewingTab));
			}
		}
	}

	private void OnDestroy()
	{
		UnInitPanel();
	}
}
