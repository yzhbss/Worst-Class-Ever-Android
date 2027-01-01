using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

internal sealed class RoomRulePresetPanel : MonoBehaviour
{
	private const string DefaultNameKey = "UI_RoomRulePreset_DefaultName";

	private const string FailedKey = "UI_RoomRulePreset_Failed";

	[SerializeField]
	private ScrollRect mRuleScroll;

	[SerializeField]
	private RectTransform mRuleBackground;

	[SerializeField]
	private InputFieldEx mName;

	[SerializeField]
	private Text mNoSelection;

	[SerializeField]
	private Button mOpenList;

	[SerializeField]
	private Button mSave;

	[SerializeField]
	private CanvasGroup mList;

	[SerializeField]
	private RectTransform mListWindow;

	[SerializeField]
	private RectTransform mListAnchor;

	[SerializeField]
	private float mListBottomPadding = 20f;

	[SerializeField]
	private Button mDismiss;

	[SerializeField]
	private Button mClose;

	[SerializeField]
	private Button mSaveAs;

	[SerializeField]
	private Text mCount;

	[SerializeField]
	private Text mEmpty;

	[SerializeField]
	private ScrollRect mScroll;

	[SerializeField]
	private RoomRulePresetRow mRowTemplate;

	private readonly List<RoomRulePresetRow> mRows = new List<RoomRulePresetRow>();

	private List<RoomRulePreset> mPresets = new List<RoomRulePreset>();

	private RoomRuleDataManager mRules;

	private RoomRulePresetStore mStore;

	private Action mRefreshRules;

	private Action mRefreshNavigation;

	private Vector2 mOriginalScrollBottom;

	private Vector2 mOriginalBackgroundBottom;

	private float mMaxListHeight;

	private float mScrollBottomWithSaveAs;

	private bool mStorageReady;

	private CancellationTokenSource mDeleteLoad;

	private UICommonPopupView mDeletePopup;

	private int mDeleteRowIndex;

	private RoomRulePreset Selected => mPresets.Find((RoomRulePreset preset) => preset.Id == mRules.SelectedLocalPresetId);

	internal bool IsListOpen => mList.gameObject.activeInHierarchy;

	internal Selectable ListButton
	{
		get
		{
			if (!base.isActiveAndEnabled)
			{
				return null;
			}
			return mOpenList;
		}
	}

	internal Selectable SaveButton
	{
		get
		{
			if (!base.isActiveAndEnabled || !mSave.interactable)
			{
				return null;
			}
			return mSave;
		}
	}

	public void Initialize(RoomRuleDataManager rules, Action refreshRules, Action refreshNavigation)
	{
		mRules = rules;
		mRefreshRules = refreshRules;
		mRefreshNavigation = refreshNavigation;
		mStore = new RoomRulePresetStore(Path.Combine(Application.persistentDataPath, "room-rule-presets.json"));
		mOriginalScrollBottom = ((RectTransform)mRuleScroll.transform).offsetMin;
		mOriginalBackgroundBottom = mRuleBackground.offsetMin;
		mMaxListHeight = mListWindow.rect.height;
		mScrollBottomWithSaveAs = ((RectTransform)mScroll.transform).offsetMin.y;
		mOpenList.onClick.AddListener(OpenList);
		mDismiss.onClick.AddListener(() =>
		{
			TryCloseList();
		});
		mClose.onClick.AddListener(() =>
		{
			TryCloseList();
		});
		mSave.onClick.AddListener(Save);
		mSaveAs.onClick.AddListener(Create);
	}

	internal bool SetVisible(bool visible)
	{
		if (base.gameObject.activeSelf == visible)
		{
			return false;
		}
		RectTransform rectTransform = (RectTransform)mRuleScroll.transform;
		if (visible)
		{
			RectTransform rectTransform2 = (RectTransform)base.transform;
			float num = rectTransform2.localPosition.y + rectTransform2.rect.yMax;
			float num2 = rectTransform2.localPosition.y + rectTransform2.rect.yMin;
			float num3 = rectTransform.localPosition.y + rectTransform.rect.yMin;
			float num4 = mRuleBackground.localPosition.y + mRuleBackground.rect.yMin;
			rectTransform.offsetMin += Vector2.up * Mathf.Max(0f, num - num3);
			mRuleBackground.offsetMin += Vector2.up * Mathf.Min(0f, num2 - num4);
		}
		else
		{
			rectTransform.offsetMin = mOriginalScrollBottom;
			mRuleBackground.offsetMin = mOriginalBackgroundBottom;
		}
		base.gameObject.SetActive(visible);
		return true;
	}

	private void OnEnable()
	{
		if (mStore != null)
		{
			ReadPresets();
			RefreshHeader(updateName: true);
		}
	}

	private void OnDisable()
	{
		CloseList(restoreFocus: false);
	}

	internal void ClearSelection()
	{
		mRules.SelectedLocalPresetId = null;
		if (base.isActiveAndEnabled)
		{
			RefreshHeader(updateName: true);
		}
	}

	private void RefreshHeader(bool updateName)
	{
		RoomRulePreset selected = Selected;
		mNoSelection.gameObject.SetActive(selected == null);
		mName.gameObject.SetActive(selected != null);
		if ((selected != null) & updateName)
		{
			SingletonT<LocalizationMgr>.Instance.ApplyLocalizedTextStyle(mName.textComponent, selected.Name);
			mName.SetTextWithoutNotify(selected.Name);
		}
		mSave.interactable = mStorageReady && (selected != null || mPresets.Count < 20);
		mRefreshNavigation();
	}

	private void ReadPresets()
	{
		try
		{
			mPresets = mStore.Read();
			mStorageReady = true;
			if (Selected == null)
			{
				mRules.SelectedLocalPresetId = null;
			}
		}
		catch (Exception ex) when (IsStorageError(ex))
		{
			mStorageReady = false;
			Debug.LogWarning(ex.Message, this);
		}
	}

	private static bool IsStorageError(Exception exception)
	{
		if (!(exception is IOException) && !(exception is UnauthorizedAccessException) && !(exception is InvalidDataException))
		{
			return exception is ArgumentException;
		}
		return true;
	}

	private bool ChangePresets(Func<List<RoomRulePreset>, bool> change)
	{
		try
		{
			mPresets = mStore.Update(change);
			mStorageReady = true;
			if (Selected == null)
			{
				mRules.SelectedLocalPresetId = null;
			}
			return true;
		}
		catch (Exception ex) when (IsStorageError(ex))
		{
			Debug.LogWarning(ex.Message, this);
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
			return false;
		}
	}

	private void Save()
	{
		RoomRulePreset selected = Selected;
		if (selected == null)
		{
			Create();
		}
		else
		{
			if (!MonoSingletonT<NetManager>.Instance.IsHost())
			{
				return;
			}
			string enteredName = mName.text.Trim();
			bool saved = false;
			if (ChangePresets((List<RoomRulePreset> presets) =>
			{
				RoomRulePreset roomRulePreset = presets.Find((RoomRulePreset entry) => entry.Id == selected.Id);
				if (roomRulePreset == null)
				{
					return false;
				}
				if (enteredName.Length > 0)
				{
					roomRulePreset.Name = enteredName;
				}
				roomRulePreset.Values = mRules.GetPresetSnapshot();
				saved = true;
				return true;
			}))
			{
				RefreshHeader(updateName: true);
				if (saved)
				{
					ShowFeedback("UI_RoomRulePreset_Saved");
				}
				else
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
				}
			}
		}
	}

	private void Create()
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		RoomRulePreset created = null;
		if (ChangePresets((List<RoomRulePreset> presets) =>
		{
			if (presets.Count >= 20)
			{
				return false;
			}
			string text = SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomRulePreset_DefaultName");
			if (!text.Contains("{0}"))
			{
				text = "Preset {0}";
			}
			int num = 1;
			string name;
			do
			{
				name = string.Format(text, num++);
			}
			while (presets.Exists((RoomRulePreset preset) => preset.Name == name));
			created = new RoomRulePreset
			{
				Id = Guid.NewGuid().ToString("N"),
				Name = name,
				Values = mRules.GetPresetSnapshot()
			};
			presets.Add(created);
			return true;
		}))
		{
			if (created != null)
			{
				mRules.SelectedLocalPresetId = created.Id;
				TryCloseList();
				ShowFeedback("UI_RoomRulePreset_Saved");
			}
			else if (IsListOpen)
			{
				PopulateList(resetScroll: false);
			}
			RefreshHeader(created != null);
		}
	}

	private static void ShowFeedback(string key)
	{
		MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText(key), null, 2f);
	}

	private void OpenList()
	{
		if (!IsListOpen)
		{
			ReadPresets();
			RefreshHeader(updateName: false);
			if (!mStorageReady)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
				return;
			}
			mRuleScroll.StopMovement();
			mList.gameObject.SetActive(value: true);
			PopulateList(resetScroll: true);
			FocusList();
		}
	}

	internal bool TryCloseList()
	{
		if (!IsListOpen)
		{
			return false;
		}
		CloseList(restoreFocus: true);
		return true;
	}

	private void CloseList(bool restoreFocus)
	{
		mDeleteLoad?.Cancel();
		mDeleteLoad = null;
		if (mDeletePopup != null)
		{
			UICommonPopupView uICommonPopupView = mDeletePopup;
			mDeletePopup = null;
			uICommonPopupView.Closed -= OnDeletePopupClosed;
			uICommonPopupView.CloseWindow();
		}
		mList.interactable = true;
		mList.gameObject.SetActive(value: false);
		if (restoreFocus)
		{
			SelectControl(mOpenList);
		}
	}

	private void PopulateList(bool resetScroll)
	{
		float verticalNormalizedPosition = (resetScroll ? 1f : mScroll.verticalNormalizedPosition);
		foreach (RoomRulePresetRow mRow in mRows)
		{
			mRow.gameObject.SetActive(value: false);
			UnityEngine.Object.Destroy(mRow.gameObject);
		}
		mRows.Clear();
		foreach (RoomRulePreset preset in mPresets)
		{
			int rowIndex = mRows.Count;
			RoomRulePresetRow roomRulePresetRow = UnityEngine.Object.Instantiate(mRowTemplate, mScroll.content);
			roomRulePresetRow.Bind(preset.Name, () =>
			{
				Load(preset);
			}, () =>
			{
				ConfirmDelete(preset, rowIndex);
			});
			roomRulePresetRow.gameObject.SetActive(value: true);
			mRows.Add(roomRulePresetRow);
		}
		mEmpty.gameObject.SetActive(mRows.Count == 0);
		mCount.text = $"{mRows.Count} / {20}";
		mSaveAs.gameObject.SetActive(Selected != null);
		mSaveAs.interactable = mPresets.Count < 20;
		LayoutRebuilder.ForceRebuildLayoutImmediate(mScroll.content);
		RectTransform rectTransform = (RectTransform)mScroll.transform;
		float num = (mSaveAs.gameObject.activeSelf ? mScrollBottomWithSaveAs : mListBottomPadding);
		rectTransform.offsetMin = new Vector2(rectTransform.offsetMin.x, num);
		float height = ((RectTransform)mRowTemplate.transform).rect.height;
		float b = num - rectTransform.offsetMax.y + Mathf.Max(height, mScroll.content.rect.height);
		mListWindow.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Min(mMaxListHeight, b));
		RectTransform rectTransform2 = (RectTransform)mList.transform.parent;
		Vector3 position = rectTransform2.InverseTransformPoint(mListAnchor.position);
		position.y = Mathf.Min(position.y, rectTransform2.rect.yMax - mListWindow.rect.height);
		mListWindow.position = rectTransform2.TransformPoint(position);
		mScroll.StopMovement();
		mScroll.verticalNormalizedPosition = verticalNormalizedPosition;
		WireListNavigation();
	}

	private void Load(RoomRulePreset preset)
	{
		if (mRules.TryLoadPresetDraft(preset.Values))
		{
			mRules.SelectedLocalPresetId = preset.Id;
			RefreshHeader(updateName: true);
			mRefreshRules();
			TryCloseList();
			ShowFeedback("UI_RoomRulePreset_Loaded");
		}
	}

	private async void ConfirmDelete(RoomRulePreset preset, int rowIndex)
	{
		UIManager instance = SingletonT<UIManager>.Instance;
		if (mDeleteLoad != null || mDeletePopup != null || instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup))
		{
			return;
		}
		using CancellationTokenSource load = new CancellationTokenSource();
		mDeleteLoad = load;
		mDeleteRowIndex = rowIndex;
		mList.interactable = false;
		try
		{
			UICommonPopupView uICommonPopupView = (await instance.ShowUI(EUIWindowType.CommonPopup, null, load.Token)) as UICommonPopupView;
			if (load.IsCancellationRequested)
			{
				return;
			}
			if (uICommonPopupView == null)
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
				return;
			}
			mDeletePopup = uICommonPopupView;
			uICommonPopupView.Closed += OnDeletePopupClosed;
			LocalizationMgr instance2 = SingletonT<LocalizationMgr>.Instance;
			string text = instance2.GetText("UI_RoomRulePreset_DeleteConfirm");
			uICommonPopupView.SetInfo(string.Format(text, preset.Name), instance2.GetText("UI_RoomRulePreset_Delete"), instance2.GetText("UI_Mod_Cancel"), () =>
			{
				Delete(preset.Id);
			}, null);
			uICommonPopupView.contentTxt.supportRichText = false;
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			Debug.LogException(exception, this);
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
		}
		finally
		{
			if (mDeleteLoad == load)
			{
				mDeleteLoad = null;
				if (mDeletePopup == null)
				{
					OnDeletePopupClosed();
				}
			}
		}
	}

	private void Delete(string id)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		bool updateName = id == mRules.SelectedLocalPresetId;
		bool deleted = false;
		if (ChangePresets((List<RoomRulePreset> presets) =>
		{
			deleted = presets.RemoveAll((RoomRulePreset preset) => preset.Id == id) > 0;
			return deleted;
		}))
		{
			RefreshHeader(updateName);
			PopulateList(resetScroll: false);
			if (deleted)
			{
				ShowFeedback("UI_RoomRulePreset_Deleted");
			}
			else
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("UI_RoomRulePreset_Failed");
			}
		}
	}

	private void OnDeletePopupClosed()
	{
		mDeletePopup = null;
		mList.interactable = true;
		if (IsListOpen)
		{
			if (mRows.Count == 0)
			{
				SelectControl(mClose);
			}
			else
			{
				SelectControl(mRows[Mathf.Min(mDeleteRowIndex, mRows.Count - 1)].DeleteButton);
			}
		}
	}

	internal void WireNavigation(GeneratedNavigation links, Selectable lastLeftRule, Selectable lastRightRule, Selectable recoverRules, Selectable saveRules)
	{
		if (base.isActiveAndEnabled)
		{
			Selectable selectable = (mName.gameObject.activeSelf ? mName : null);
			links.Set(selectable, lastLeftRule, recoverRules, null, mOpenList);
			links.Set(mOpenList, lastLeftRule, recoverRules, selectable, SaveButton);
			links.Set(SaveButton, lastRightRule, saveRules, mOpenList);
		}
	}

	private void WireListNavigation()
	{
		Selectable selectable = ((mSaveAs.gameObject.activeSelf && mSaveAs.interactable) ? mSaveAs : null);
		for (int i = 0; i < mRows.Count; i++)
		{
			RoomRulePresetRow roomRulePresetRow = mRows[i];
			RoomRulePresetRow roomRulePresetRow2 = ((i > 0) ? mRows[i - 1] : null);
			RoomRulePresetRow roomRulePresetRow3 = ((i + 1 < mRows.Count) ? mRows[i + 1] : null);
			Link(roomRulePresetRow.LoadButton, roomRulePresetRow2?.LoadButton ?? mClose, roomRulePresetRow3?.LoadButton ?? selectable, null, roomRulePresetRow.DeleteButton);
			Link(roomRulePresetRow.DeleteButton, roomRulePresetRow2?.DeleteButton ?? mClose, roomRulePresetRow3?.DeleteButton ?? selectable, roomRulePresetRow.LoadButton);
		}
		Link(mClose, null, (mRows.Count > 0) ? mRows[0].DeleteButton : selectable);
		if (selectable != null)
		{
			Link(selectable, (mRows.Count > 0) ? mRows[mRows.Count - 1].LoadButton : mClose, null);
		}
	}

	private static void Link(Selectable control, Selectable up, Selectable down, Selectable left = null, Selectable right = null)
	{
		control.navigation = new Navigation
		{
			mode = Navigation.Mode.Explicit,
			selectOnUp = up,
			selectOnDown = down,
			selectOnLeft = left,
			selectOnRight = right
		};
	}

	private void FocusList()
	{
		SelectControl((mRows.Count > 0) ? mRows[0].LoadButton : mClose);
	}

	private static void SelectControl(Selectable selection)
	{
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.RoomSetting, selection.gameObject);
		}
	}
}
