using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.Modding;

public sealed class UIModPanelView : UIWindow
{
	private sealed class Entry
	{
		public ModSelection Selection;

		public ModInfo Info;
	}

	[SerializeField]
	private Button mCloseButton;

	[SerializeField]
	private Button mBrowseButton;

	[SerializeField]
	private Button mLocalDirectoryButton;

	[SerializeField]
	private Button mWorkshopDirectoryButton;

	[SerializeField]
	private Button mSaveButton;

	[SerializeField]
	private TextEx mSaveText;

	[SerializeField]
	private Color mSaveTextColor = Color.white;

	[SerializeField]
	private Color mUnchangedTextColor = new Color(0.439f, 0.231f, 0.133f, 1f);

	[SerializeField]
	private TextEx mNoticeText;

	[SerializeField]
	private TextEx mEmptyText;

	[SerializeField]
	private ScrollRect mScroll;

	[SerializeField]
	private ModPanelItem mItemPrefab;

	[SerializeField]
	private ModPanelTooltip mTooltip;

	[SerializeField]
	private ModPanelHoverTarget mNoticeHint;

	[Header("Panel Animation")]
	[SerializeField]
	private RectTransform mAnimatedPanel;

	[SerializeField]
	private CanvasGroup mPanelCanvasGroup;

	[SerializeField]
	[Min(0.01f)]
	private float mOpenDuration = 0.28f;

	[SerializeField]
	[Min(0.01f)]
	private float mCloseDuration = 0.16f;

	[SerializeField]
	[Range(0.1f, 1f)]
	private float mEnterScale = 0.86f;

	[SerializeField]
	[Range(0.1f, 1f)]
	private float mExitScale = 0.94f;

	private Sequence panelTween;

	private Vector3 panelOriginalScale;

	private float panelOriginalAlpha;

	private bool panelOriginalBlocksRaycasts;

	private bool animationOriginCached;

	private bool transitioning;

	private bool closing;

	private readonly List<Entry> draft = new List<Entry>();

	private readonly List<ModPanelItem> rows = new List<ModPanelItem>();

	private readonly ModConflictAnalyzer conflicts = new ModConflictAnalyzer();

	private Dictionary<string, ModStaticInspection> preview = new Dictionary<string, ModStaticInspection>(StringComparer.Ordinal);

	private List<ModSelection> baseline = new List<ModSelection>();

	private ModDependencyReport dependencies;

	private ModConflictReport conflictReport;

	private CancellationTokenSource lifetime;

	private UICommonPopupView ownedPopup;

	private Action closed;

	private bool active;

	private bool catalogReady;

	private bool popupPending;

	private bool saving;

	private float nextStatusRefresh;

	private string workshopStatus;

	private GameObject lastSelection;

	private int inspectionRevision;

	private bool runtimeInspectionReady;

	private int workshopRevision;

	public bool HasUnsavedChanges => !SameSelection(CurrentSelection(), baseline);

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.ModPanel;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
		if (mAnimatedPanel != null && mPanelCanvasGroup != null)
		{
			panelOriginalScale = mAnimatedPanel.localScale;
			panelOriginalAlpha = mPanelCanvasGroup.alpha;
			panelOriginalBlocksRaycasts = mPanelCanvasGroup.blocksRaycasts;
			animationOriginCached = true;
		}
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		StopPanelTween();
		RestorePanelPose();
		closing = false;
		transitioning = false;
		active = true;
		popupPending = false;
		saving = false;
		closed = (param as ModPanelParam)?.Closed;
		lifetime = new CancellationTokenSource();
		canvasGroup.interactable = false;
		AddEvents();
		mNoticeText.SetKey(ModText.Key("Value"), string.Empty);
		mTooltip.Hide();
		RefreshCatalog(preserveDraft: false, discover: false);
	}

	protected override void OnPassive()
	{
		active = false;
		inspectionRevision++;
		runtimeInspectionReady = false;
		StopPanelTween();
		RestorePanelPose();
		transitioning = (closing = false);
		lifetime?.Cancel();
		lifetime?.Dispose();
		lifetime = null;
		RemoveEvents();
		mTooltip.Hide();
		if (ownedPopup != null)
		{
			ownedPopup.Closed -= OnPopupClosed;
			ownedPopup.CloseWindow();
			ownedPopup = null;
		}
		foreach (ModPanelItem row in rows)
		{
			row.Unbind();
			row.gameObject.SetActive(value: false);
		}
		draft.Clear();
		baseline.Clear();
		preview.Clear();
		mNoticeHint.Clear();
		base.OnPassive();
		Action action = closed;
		closed = null;
		action?.Invoke();
	}

	protected override void PlayOpenAnim()
	{
		StopPanelTween();
		if (!isShowAnim || !animationOriginCached)
		{
			RestorePanelPose();
			canvasGroup.interactable = true;
			OnOpenAnimPlayComplete();
			return;
		}
		transitioning = true;
		canvasGroup.interactable = false;
		mAnimatedPanel.localScale = panelOriginalScale * mEnterScale;
		mPanelCanvasGroup.alpha = 0f;
		mPanelCanvasGroup.blocksRaycasts = false;
		panelTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true).SetLink(base.gameObject, LinkBehaviour.KillOnDisable);
		panelTween.Join(mAnimatedPanel.DOScale(panelOriginalScale, mOpenDuration).SetEase(Ease.OutBack, 1.3f));
		panelTween.Join(mPanelCanvasGroup.DOFade(panelOriginalAlpha, mOpenDuration * 0.6f).SetEase(Ease.OutQuad));
		panelTween.OnComplete(() =>
		{
			panelTween = null;
			transitioning = false;
			if (active && !closing)
			{
				mPanelCanvasGroup.blocksRaycasts = panelOriginalBlocksRaycasts;
				canvasGroup.interactable = true;
				OnOpenAnimPlayComplete();
			}
		});
	}

	protected override void PlayCloseAnim()
	{
		if (closing)
		{
			return;
		}
		closing = true;
		transitioning = true;
		mTooltip.Hide();
		canvasGroup.interactable = false;
		StopPanelTween();
		if (!isShowAnim || !animationOriginCached)
		{
			OnCloseAnimPlayComplete();
			return;
		}
		mPanelCanvasGroup.blocksRaycasts = false;
		panelTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true).SetLink(base.gameObject, LinkBehaviour.KillOnDisable);
		panelTween.Join(mAnimatedPanel.DOScale(panelOriginalScale * mExitScale, mCloseDuration).SetEase(Ease.InQuad));
		panelTween.Join(mPanelCanvasGroup.DOFade(0f, mCloseDuration).SetEase(Ease.InQuad));
		panelTween.OnComplete(() =>
		{
			panelTween = null;
			OnCloseAnimPlayComplete();
		});
	}

	private void StopPanelTween()
	{
		panelTween?.Kill();
		panelTween = null;
	}

	private void RestorePanelPose()
	{
		if (animationOriginCached)
		{
			mAnimatedPanel.localScale = panelOriginalScale;
			mPanelCanvasGroup.alpha = panelOriginalAlpha;
			mPanelCanvasGroup.blocksRaycasts = panelOriginalBlocksRaycasts;
		}
	}

	private void OnDisable()
	{
		StopPanelTween();
		RestorePanelPose();
		transitioning = (closing = false);
	}

	private void AddEvents()
	{
		RemoveEvents();
		mCloseButton.onClick.AddListener(CloseWindow);
		mBrowseButton.onClick.AddListener(BrowseWorkshop);
		mLocalDirectoryButton.onClick.AddListener(OpenLocalDirectory);
		mWorkshopDirectoryButton.onClick.AddListener(OpenWorkshopDirectory);
		mSaveButton.onClick.AddListener(OnSave);
		MsgCenter.Register<ESettingType, string>(1001, OnLanguageChanged);
	}

	private void RemoveEvents()
	{
		mCloseButton.onClick.RemoveListener(CloseWindow);
		mBrowseButton.onClick.RemoveListener(BrowseWorkshop);
		mLocalDirectoryButton.onClick.RemoveListener(OpenLocalDirectory);
		mWorkshopDirectoryButton.onClick.RemoveListener(OpenWorkshopDirectory);
		mSaveButton.onClick.RemoveListener(OnSave);
		MsgCenter.UnRegister(1001, this);
	}

	private void RefreshCatalog(bool preserveDraft, bool discover = true)
	{
		if (saving)
		{
			return;
		}
		int revision = ++inspectionRevision;
		try
		{
			if (discover)
			{
				ModRuntime.RefreshCatalog();
			}
			baseline = ModRuntime.GetSavedSelection();
			if (!preserveDraft)
			{
				draft.Clear();
				foreach (ModSelection item in baseline)
				{
					draft.Add(new Entry
					{
						Selection = item.Copy()
					});
				}
			}
			else
			{
				draft.RemoveAll((Entry entry) => entry.Selection == null);
			}
			Dictionary<string, Entry> dictionary = draft.ToDictionary((Entry entry) => entry.Selection.Key, StringComparer.Ordinal);
			foreach (Entry item2 in draft)
			{
				item2.Info = null;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (ModInfo item3 in ModRuntime.Catalog)
			{
				if (hashSet.Add(item3.PackageKey))
				{
					if (!dictionary.TryGetValue(item3.PackageKey, out var value))
					{
						value = new Entry
						{
							Selection = ModIdentity.Selection(item3)
						};
						draft.Add(value);
						dictionary.Add(item3.PackageKey, value);
					}
					if (value.Selection.id != item3.Id)
					{
						value.Selection.id = item3.Id;
						value.Selection.enabled = false;
					}
					value.Info = item3;
					if (item3.Missing)
					{
						value.Selection.enabled = false;
					}
				}
			}
			preview = conflicts.ScanCatalog(ModRuntime.Catalog, inspectDlls: false);
			runtimeInspectionReady = false;
			catalogReady = true;
			workshopStatus = ModWorkshopClient.Status;
			workshopRevision = ModWorkshopClient.CatalogRevision;
			if (ModRuntime.IsSafeMode)
			{
				SetNotice("Hint_SafeMode", null);
			}
			else
			{
				SetNotice("Value", null, ModRuntime.StartupErrorHint);
			}
			RebuildRows();
			InspectDeferred(revision, !discover, lifetime.Token);
		}
		catch (Exception ex)
		{
			catalogReady = false;
			Debug.LogWarning("[Mods] 读取模组列表失败：" + ex);
			SetNotice("ReadFailed", null);
			UpdateSaveState();
		}
	}

	private async UniTaskVoid InspectDeferred(int revision, bool refreshDirectories, CancellationToken token)
	{
		_ = 1;
		try
		{
			await UniTask.NextFrame(PlayerLoopTiming.Update, token);
			if (!active || revision != inspectionRevision)
			{
				return;
			}
			if (refreshDirectories)
			{
				RefreshCatalog(preserveDraft: true);
				return;
			}
			Dictionary<string, ModStaticInspection> inspected = new Dictionary<string, ModStaticInspection>(StringComparer.Ordinal);
			ModInfo[] array = ModRuntime.Catalog.ToArray();
			foreach (ModInfo info in array)
			{
				await UniTask.NextFrame(PlayerLoopTiming.Update, token);
				if (!active || revision != inspectionRevision)
				{
					return;
				}
				foreach (KeyValuePair<string, ModStaticInspection> item in conflicts.ScanCatalog(new ModInfo[1] { info }))
				{
					inspected[item.Key] = item.Value;
				}
			}
			if (active && revision == inspectionRevision)
			{
				preview = inspected;
				runtimeInspectionReady = true;
				RefreshStatuses();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[Mods] 模组预览读取失败：" + ex2);
			if (active && revision == inspectionRevision)
			{
				SetNotice("ReadFailed", null);
			}
		}
	}

	private List<ModSelection> CurrentSelection()
	{
		return (from entry in draft
			where entry.Selection != null
			select entry.Selection.Copy()).ToList();
	}

	public static bool SameSelection(IList<ModSelection> left, IList<ModSelection> right)
	{
		if (left == null || right == null || left.Count != right.Count)
		{
			return false;
		}
		for (int i = 0; i < left.Count; i++)
		{
			if (left[i].id != right[i].id || left[i].Key != right[i].Key || left[i].enabled != right[i].enabled)
			{
				return false;
			}
		}
		return true;
	}

	private void Analyze()
	{
		List<ModSelection> selections = CurrentSelection();
		dependencies = ModRuntime.AnalyzeDependencies(selections);
		conflictReport = conflicts.BuildReport(preview, selections, runtimeInspectionReady ? ModRuntime.GetRuntimeMods() : null);
		nextStatusRefresh = Time.unscaledTime + 2f;
	}

	private ModInfo Info(Entry entry)
	{
		return entry.Info ?? new ModInfo
		{
			Manifest = new ModManifest
			{
				id = entry.Selection.id,
				name = (entry.Selection.name ?? entry.Selection.id),
				supportedGameVersion = entry.Selection.supportedGameVersion,
				nameKey = entry.Selection.nameKey,
				descriptionKey = entry.Selection.descriptionKey,
				description = entry.Selection.description
			},
			Missing = true,
			Source = entry.Selection.source,
			StoredPackageKey = entry.Selection.Key,
			WorkshopId = entry.Selection.workshopId
		};
	}

	private void RebuildRows()
	{
		mTooltip.Hide();
		Analyze();
		float y = mScroll.content.anchoredPosition.y;
		for (int i = 0; i < draft.Count; i++)
		{
			if (i == rows.Count)
			{
				rows.Add(UnityEngine.Object.Instantiate(mItemPrefab, mScroll.content, worldPositionStays: false));
			}
			ModPanelItem modPanelItem = rows[i];
			Entry entry = draft[i];
			ModInfo info = Info(entry);
			modPanelItem.gameObject.SetActive(value: true);
			modPanelItem.transform.SetSiblingIndex(i);
			modPanelItem.Bind(i, info, entry.Selection, draft.Count, ModStatusResolver.Resolve(info, entry.Selection?.enabled ?? false, dependencies, conflictReport, ModRuntime.IsSafeMode), mTooltip, (bool value) =>
			{
				entry.Selection.enabled = value;
				RefreshStatuses();
			}, (int direction) =>
			{
				Move(entry, direction);
			}, () =>
			{
				RemoveMissing(entry);
			});
		}
		for (int num = draft.Count; num < rows.Count; num++)
		{
			rows[num].Unbind();
			rows[num].gameObject.SetActive(value: false);
		}
		mEmptyText.gameObject.SetActive(draft.Count == 0);
		LayoutRebuilder.ForceRebuildLayoutImmediate(mScroll.content);
		mScroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(y, 0f, Mathf.Max(0f, mScroll.content.rect.height - mScroll.viewport.rect.height)));
		mScroll.StopMovement();
		UpdateSaveState();
	}

	private void RefreshStatuses()
	{
		Analyze();
		for (int i = 0; i < draft.Count; i++)
		{
			ModInfo modInfo = Info(draft[i]);
			rows[i].SetStatus(ModStatusResolver.Resolve(modInfo, draft[i].Selection?.enabled ?? false, dependencies, conflictReport, ModRuntime.IsSafeMode), mTooltip, modInfo.Missing);
		}
		UpdateSaveState();
	}

	private void Move(Entry entry, int direction)
	{
		int num = draft.IndexOf(entry);
		int num2 = num + direction;
		if (num2 >= 0 && num2 < draft.Count)
		{
			draft.RemoveAt(num);
			draft.Insert(num2, entry);
			RebuildRows();
			ModPanelItem modPanelItem = rows[num2];
			Selectable selectable = ((direction < 0) ? modPanelItem.UpButton : modPanelItem.DownButton);
			if (!selectable.interactable)
			{
				selectable = modPanelItem.EnabledToggle;
			}
			if (!selectable.interactable)
			{
				selectable = mCloseButton;
			}
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, selectable.gameObject);
		}
	}

	private void UpdateSaveState()
	{
		bool hasUnsavedChanges = HasUnsavedChanges;
		mSaveText.SetKey(ModText.Key(hasUnsavedChanges ? "Save" : "Unchanged"));
		mSaveText.color = (hasUnsavedChanges ? mSaveTextColor : mUnchangedTextColor);
		mSaveButton.interactable = (catalogReady & hasUnsavedChanges) && !saving;
	}

	private void OnSave()
	{
		if (!active || transitioning || closing || popupPending || saving || !catalogReady || !HasUnsavedChanges)
		{
			return;
		}
		Analyze();
		if (dependencies.DuplicateIds.Count > 0)
		{
			string details = string.Join("\n", from entry in draft.Where((Entry entry) =>
				{
					ModSelection selection = entry.Selection;
					return selection != null && selection.enabled && dependencies.DuplicateIds.Contains(entry.Selection.id);
				})
				select Info(entry).Name + " — " + ModText.Get((Info(entry).WorkshopId != 0L) ? "WorkshopTag" : "LocalTag"));
			SetNotice("FixDuplicate", details);
			ShowPopup("FixDuplicate", "Close", null, details).Forget();
		}
		else if (dependencies.HasErrors)
		{
			string details2 = string.Join("\n\n", from entry in draft.Where((Entry entry) =>
				{
					ModSelection selection = entry.Selection;
					return selection != null && selection.enabled && dependencies.HasBlocking(entry.Selection.id);
				})
				select Info(entry).Name + "：\n" + ModStatusResolver.Resolve(Info(entry), selected: true, dependencies).Tooltip);
			SetNotice("FixDependencies", details2);
			ShowPopup("FixDependencies", "Close", null, details2).Forget();
		}
		else
		{
			List<ModSelection> requested = CurrentSelection();
			ShowConfirmation("SaveConfirm", "Save", () =>
			{
				SaveChanges(requested);
			});
		}
	}

	private void SaveChanges(IList<ModSelection> requested)
	{
		if (saving || SameSelection(requested, baseline))
		{
			return;
		}
		saving = true;
		canvasGroup.interactable = false;
		mSaveButton.interactable = false;
		string text = null;
		string[] dataNotices = Array.Empty<string>();
		try
		{
			ModRuntime.SaveSelection(requested, out dataNotices);
			baseline = ModRuntime.GetSavedSelection();
			SetNotice("Saved", null);
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[Mods] 启用状态已保存：启用 " + requested.Count((ModSelection choice) => choice.enabled) + " 个模组；配置路径：" + ModRuntime.SelectionPath);
			}
		}
		catch (Exception ex)
		{
			text = ex.Message;
			Debug.LogWarning("[Mods] 保存启用状态失败：" + ex);
			SetNotice("SaveFailed", text);
		}
		finally
		{
			saving = false;
			UpdateSaveState();
			canvasGroup.interactable = active && !transitioning && !closing && ownedPopup == null && !popupPending;
		}
		if (text != null)
		{
			ShowPopup("Error_ConfigSave", "Close", null, null, text).Forget();
		}
		else if (dataNotices.Length != 0)
		{
			ShowPopup("Saved", "Close", null, string.Join("\n", dataNotices)).Forget();
		}
	}

	private void RemoveMissing(Entry entry)
	{
		if (entry.Selection == null || !Info(entry).Missing)
		{
			return;
		}
		ShowConfirmation("RemoveConfirm", "RemoveRecord", () =>
		{
			try
			{
				ModRuntime.RemoveMissingRecord(entry.Selection.Key);
				draft.Remove(entry);
				RefreshCatalog(preserveDraft: true);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Mods] 移除缺失模组失败：" + ex);
				SetNotice("RemoveFailed", null);
			}
		}, Info(entry).Name);
	}

	private void ShowConfirmation(string messageKey, string confirmKey, Action action, params object[] arguments)
	{
		ShowPopup(messageKey, confirmKey, action, null, arguments).Forget();
	}

	private async UniTask ShowPopup(string messageKey, string confirmKey, Action action, string details, params object[] arguments)
	{
		bool notice = action == null;
		if (!active || transitioning || closing || popupPending || saving || (!notice && SingletonT<UIManager>.Instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup)))
		{
			return;
		}
		popupPending = true;
		canvasGroup.interactable = false;
		mTooltip.Hide();
		CancellationToken token = lifetime.Token;
		try
		{
			if (notice)
			{
				await UniTask.WaitUntil(() => !SingletonT<UIManager>.Instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup), PlayerLoopTiming.Update, token);
			}
			UICommonPopupView uICommonPopupView = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup, null, token)) as UICommonPopupView;
			if (uICommonPopupView == null || !active || token.IsCancellationRequested)
			{
				return;
			}
			ownedPopup = uICommonPopupView;
			uICommonPopupView.Closed += OnPopupClosed;
			string text = ModText.Get(messageKey, arguments);
			if (!string.IsNullOrEmpty(details))
			{
				text = text + "\n\n" + details;
			}
			uICommonPopupView.SetInfo(text, ModText.Get(confirmKey), notice ? null : ModText.Get("Cancel"), notice ? null : ((Action)(() =>
			{
				if (active && !token.IsCancellationRequested)
				{
					action();
				}
			})), null);
			if (notice)
			{
				uICommonPopupView.EnableScrollableContent();
			}
			else
			{
				(uICommonPopupView.contentTxt as TextEx)?.SetKey(ModText.Key(messageKey), arguments);
			}
			(uICommonPopupView.confirmTxt as TextEx)?.SetKey(ModText.Key(confirmKey));
			if (!notice)
			{
				(uICommonPopupView.cancelTxt as TextEx)?.SetKey(ModText.Key("Cancel"));
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[Mods] 打开模组提示窗口失败：" + ex2);
			SetNotice("PopupFailed", null);
			OnPopupClosed();
		}
		finally
		{
			popupPending = false;
			if (active && ownedPopup == null && !transitioning && !closing && !saving)
			{
				canvasGroup.interactable = true;
			}
		}
	}

	private void OnPopupClosed()
	{
		if (ownedPopup != null)
		{
			ownedPopup.Closed -= OnPopupClosed;
		}
		ownedPopup = null;
		if (active && !saving && !popupPending)
		{
			canvasGroup.interactable = !transitioning && !closing;
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, mCloseButton.gameObject);
		}
	}

	private void SetNotice(string key, string details = null, params object[] arguments)
	{
		mNoticeText.SetKey(ModText.Key(key), arguments);
		mNoticeText.gameObject.SetActive(!string.IsNullOrEmpty(mNoticeText.text));
		mNoticeHint.Bind(mTooltip, details ?? mNoticeText.text);
	}

	private void OnLanguageChanged(ESettingType type, string value)
	{
		if (type == ESettingType.Language && active)
		{
			mTooltip.Hide();
			RefreshCatalog(preserveDraft: true);
		}
	}

	private void BrowseWorkshop()
	{
		Application.OpenURL("https://steamcommunity.com/app/" + 5175310u + "/workshop/");
	}

	private void OpenLocalDirectory()
	{
		OpenDirectory(ModRuntime.ModsDirectory);
	}

	private void OpenWorkshopDirectory()
	{
		if (ModWorkshopClient.TryGetContentDirectory(out var directory))
		{
			OpenDirectory(directory);
		}
		else
		{
			BrowseWorkshop();
		}
	}

	private void OpenDirectory(string path)
	{
		try
		{
			Directory.CreateDirectory(path);
			Application.OpenURL(new Uri(Path.GetFullPath(path)).AbsoluteUri);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Mods] 打开模组目录失败：" + ex);
			SetNotice("DirectoryFailed", null);
		}
	}

	private void OnApplicationFocus(bool focused)
	{
		if (focused && active && !transitioning && !closing && !popupPending && !saving && ownedPopup == null)
		{
			RefreshCatalog(preserveDraft: true);
		}
	}

	protected override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (!active || transitioning || closing || popupPending || saving || ownedPopup != null)
		{
			return;
		}
		if (Time.unscaledTime >= nextStatusRefresh && catalogReady)
		{
			if (workshopRevision != ModWorkshopClient.CatalogRevision || ModWorkshopClient.NeedsRefresh || workshopStatus != ModWorkshopClient.Status)
			{
				RefreshCatalog(preserveDraft: true);
			}
			else
			{
				RefreshStatuses();
			}
		}
		mTooltip.ScrollWithGamepad(this);
		GameObject gameObject = ((EventSystem.current == null) ? null : EventSystem.current.currentSelectedGameObject);
		if (gameObject == lastSelection)
		{
			return;
		}
		lastSelection = gameObject;
		if (gameObject == null || !gameObject.transform.IsChildOf(mScroll.content))
		{
			return;
		}
		ModPanelItem componentInParent = gameObject.GetComponentInParent<ModPanelItem>();
		if (!(componentInParent == null))
		{
			RectTransform rectTransform = (RectTransform)componentInParent.transform;
			float num = 0f - rectTransform.anchoredPosition.y;
			float num2 = mScroll.content.anchoredPosition.y;
			float height = mScroll.viewport.rect.height;
			if (num < num2)
			{
				num2 = num;
			}
			else if (num + rectTransform.rect.height > num2 + height)
			{
				num2 = num + rectTransform.rect.height - height;
			}
			mScroll.content.anchoredPosition = new Vector2(0f, Mathf.Clamp(num2, 0f, Mathf.Max(0f, mScroll.content.rect.height - height)));
			mScroll.StopMovement();
		}
	}
}
