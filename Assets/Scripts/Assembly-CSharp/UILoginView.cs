using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using Rewired;
using Steamworks;
using TMPro;
using Unity.Sync.Relay.Lobby;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.Modding;

public class UILoginView : UIWindow
{
	internal sealed class GlobalHostRetryParam : IUIParam, IDisposable
	{
		internal bool RestoreSelection { get; private set; } = true;

		public void Dispose()
		{
			RestoreSelection = false;
		}
	}

	private static bool publicRoomNoticeShown;

	private bool openingPublicRoomNotice;

	[SerializeField]
	private Button mCreateGameBtn;

	[SerializeField]
	private Button mJoinServerBtn;

	[SerializeField]
	[Tooltip("支持六位公开房间码、十二位私密房间码，以及 Steam 和局域网连接码")]
	private InputField mJoinCodeInput;

	[SerializeField]
	private Button mSettingBtn;

	[SerializeField]
	private Button mDeveloperBtn;

	[SerializeField]
	private Button mStartGameBtn;

	[SerializeField]
	private Button mCloseBtn;

	[SerializeField]
	private Button mLobbyBtn;

	[SerializeField]
	[Tooltip("勾选后隐藏公开房间列表，仍允许通过房间码加入")]
	private ToggleEx mPrivateGameToggle;

	[SerializeField]
	private Text mTextVersion;

	[SerializeField]
	private Image mLogo_cn;

	[SerializeField]
	private Image mLogo_en;

	public Transform mainContainer;

	public Transform mainContainer2;

	public Transform mainContainer3;

	[SerializeField]
	private GameObject mRoomListPanel;

	[SerializeField]
	private Button mModsButton;

	private CancellationTokenSource modsLoad;

	private UIManager modsUiManager;

	private bool modsOpening;

	private bool modsPreviousInteractable;

	private int modsRequestVersion;

	private static bool startupModNoticeShown;

	private CancellationTokenSource startupModNoticeLoad;

	private UICommonPopupView startupModPopup;

	private bool startupModPreviousInteractable;

	private bool openModsAfterStartupNotice;

	[SerializeField]
	private Button developerCloseButton;

	private RoomListNavigation roomNavigation;

	private readonly GeneratedNavigation roomLinks = new GeneratedNavigation();

	[SerializeField]
	[Tooltip("重新查询各来源公开房间，连续点击合并为一次待刷新")]
	private Button mFreshRoomListButton;

	[SerializeField]
	[Tooltip("显示筛选后的房间列表")]
	private CircleUIList mRoomUILit;

	[SerializeField]
	[Tooltip("加入当前选中的房间")]
	private Button mJoinRoomBtn;

	[SerializeField]
	private Button mQuickJoinRoomBtn;

	[SerializeField]
	[Tooltip("勾选后隐藏人数已满的房间")]
	private Toggle mFullPeopleTog;

	[SerializeField]
	[Tooltip("勾选后只显示 Steam 好友创建的房间")]
	private Toggle mOnlyFriendsTog;

	[SerializeField]
	private Text mOnlinePeopleTxt;

	[SerializeField]
	private Button mCloseRoomBtn;

	[SerializeField]
	private TextEx mTipTxt;

	[SerializeField]
	[Tooltip("显示全部已查询房间的人数总和，不受筛选影响")]
	private Text mOnlineTxt;

	[SerializeField]
	[Tooltip("按房间名称或完整加入码搜索")]
	private InputField mSearchRoomInput;

	[SerializeField]
	[Tooltip("按房间所属大区的近似延迟筛选；Steam 房间无大区数据")]
	private TMP_Dropdown mPingDropDown;

	private readonly List<LobbyRoom> mRoomInfos = new List<LobbyRoom>();

	private readonly List<LobbyRoom> mAllRoomInfos = new List<LobbyRoom>();

	private readonly HashSet<string> mRoomKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private IReadOnlyList<LobbyRoom> mPendingRoomList;

	private bool mRoomListStateDirty;

	private bool mAcceptRoomListUpdates;

	private int mRoomListRequestId;

	private int mSelectedRoomIndex = -1;

	private bool mIsRefreshingRoomList;

	private int mRoomQueryVersion;

	private bool mRoomQueryQueued;

	private double mNextRoomListRefreshTime;

	private double mNextRoomListAutoRefreshTime;

	private bool mIsJoiningRoom;

	private int mRoomListJoinRequestId;

	private CancellationTokenSource mRoomListJoinCancellation;

	private CancellationTokenSource mRoomListRefreshCancellation;

	private const string QueryingRoomsKey = "UI_Login_QueryingRooms";

	private const string NoMatchingRoomsKey = "UI_Login_NoMatchingRooms";

	private const float ROOM_LIST_REFRESH_INTERVAL_SECONDS = 10f;

	private const double ROOM_LIST_MIN_REFRESH_INTERVAL_SECONDS = 1.0;

	private static readonly int[] PING_FILTER_THRESHOLDS = new int[4] { 0, 50, 100, 200 };

	private const int CN_SERVER_INDEX = 0;

	private const int GLOBAL_SERVER_INDEX = 1;

	private const int LOCAL_SERVER_INDEX = 2;

	private const int CN_SERVER_PING_GREEN_THRESHOLD_MS = 100;

	private const int CN_SERVER_PING_YELLOW_THRESHOLD_MS = 200;

	private const string SERVER_TEXT_GREEN = "6BFB59";

	private const string SERVER_TEXT_YELLOW = "FFFF00";

	private const string SERVER_TEXT_RED = "E32119";

	private const int ServerLatencyRetryMs = 5000;

	private CancellationTokenSource mServerLatencyLifetime;

	private CancellationTokenSource mServerLatencyWait;

	private NetManager mServerLatencyManager;

	private bool mServerDropDownActive;

	[SerializeField]
	[Tooltip("保留 CN、Global、局域网三个选项；Global 按 GameRoot 开关使用 Edgegap Relay 或 Steam Relay")]
	private Dropdown mServerListDorpDown;

	[SerializeField]
	private GameObject mNoServerListTipGo;

	private bool IsRoomLookupPending
	{
		get
		{
			if (!mRoomQueryQueued && !mIsRefreshingRoomList && mPendingRoomList == null)
			{
				if (MonoSingletonT<NetManager>.IsSingletonActive())
				{
					return MonoSingletonT<NetManager>.Instance.IsRefreshingRoomList;
				}
				return false;
			}
			return true;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetPublicRoomNotice()
	{
		publicRoomNoticeShown = false;
	}

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Login;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
		if (mJoinCodeInput != null)
		{
			mJoinCodeInput.contentType = InputField.ContentType.Standard;
			mJoinCodeInput.lineType = InputField.LineType.SingleLine;
			mJoinCodeInput.characterLimit = 0;
		}
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		ActivateModMenu();
		SteamTelemetry.MarkOnce(SteamTelemetryEvent.GameEntered);
		AddEvent();
		AddRoomListEvent();
		RefreshLogo();
		mainContainer.SafeSetActive(active: true);
		mainContainer2.SafeSetActive(active: false);
		mainContainer3.SafeSetActive(active: false);
		mRoomListPanel.SafeSetActive(isActive: false);
		SetServerPageInput(enabled: true);
		InitServerDropDown(param);
		mTextVersion?.SetText(GameRoot.Inst.VersionID);
		mPrivateGameToggle.isOn = true;
		OnPrivateGameClick(isOn: true);
	}

	protected override void OnPassive()
	{
		InvalidateRoomListJoin();
		CloseModMenu();
		base.OnPassive();
		RemoveEvent();
		RemoveRoomListEvent();
		InvalidateRoomListRefresh();
	}

	protected override void OnRecycle()
	{
		InvalidateRoomListJoin();
		InvalidateRoomListRefresh();
		InvalidateServerDropDownRefresh();
		CloseModMenu();
		base.OnRecycle();
	}

	public override void CloseWindow()
	{
		CancelStartupModNotice();
		InvalidateRoomListJoin();
		InvalidateRoomListRefresh();
		InvalidateServerDropDownRefresh();
		base.CloseWindow();
	}

	private void RefreshLogo()
	{
		ELanguage currentLanguage = SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage();
		bool flag = currentLanguage == ELanguage.zh || currentLanguage == ELanguage.zht;
		mLogo_cn.SafeSetActive(flag);
		mLogo_en.SafeSetActive(!flag);
	}

	private void AddEvent()
	{
		MsgCenter.Register(151, FocusRoomFilterOnGamepad);
		mCreateGameBtn.AddCallback(OnCreateGameBtnClick);
		mJoinServerBtn.AddCallback(OnJoinServerClick);
		mSettingBtn.AddCallback(OnSettingBtnClick);
		mDeveloperBtn.AddCallback(OnDeveloperBtnClick);
		mStartGameBtn.AddCallback(OnStartGameBtnClick);
		mLobbyBtn.AddCallback(OnLobbtBtnClick);
		mCloseBtn.AddCallback(OnCloseBtnClick);
		mPrivateGameToggle.AddCallback(OnPrivateGameClick);
	}

	private void RemoveEvent()
	{
		MsgCenter.UnRegister(151, this);
		mCreateGameBtn.RemoveCallback(OnCreateGameBtnClick);
		mJoinServerBtn.RemoveCallback(OnJoinServerClick);
		mSettingBtn.RemoveCallback(OnSettingBtnClick);
		mDeveloperBtn.RemoveCallback(OnDeveloperBtnClick);
		mStartGameBtn.RemoveCallback(OnStartGameBtnClick);
		mLobbyBtn.RemoveCallback(OnLobbtBtnClick);
		mCloseBtn.RemoveCallback(OnCloseBtnClick);
		mPrivateGameToggle.RemoveCallback(OnPrivateGameClick);
		InvalidateServerDropDownRefresh();
	}

	private async void OnCreateGameBtnClick()
	{
		InvalidateRoomListJoin();
		OnPrivateGameClick(mPrivateGameToggle.isOn);
		string roomName = string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_RoomName"), UOSRoomUtility.GetHostSteamDisplayName());
		MonoSingletonT<NetManager>.Instance.SetRoomName(roomName);
		GameRoot.Inst.NetworkType = GetSelectedServerNetworkType();
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap && !MonoSingletonT<NetManager>.Instance.IsEdgegapConfigured)
		{
			SteamTelemetry.RecordNetworkResult(SteamNetworkRegion.Global, SteamNetworkStat.HostOtherFailed);
			ShowJoinRoomFailure(EdgegapRoomInvite.NotConfiguredMessage);
			return;
		}
		if (GameRoot.Inst.NetworkType == ENetworkType.UOS)
		{
			MonoSingletonT<NetManager>.Instance.SetHostRegion("Shanghai");
		}
		GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Login);
		if (await MonoSingletonT<NetManager>.Instance.StartHost())
		{
			MonoSingletonT<SceneManager>.Instance.ChangeScene(2001);
		}
	}

	private void OnJoinServerClick()
	{
		string joinCode = GetJoinCode();
		if (string.IsNullOrWhiteSpace(joinCode))
		{
			DebugUtil.LogE("连接码为空，且没有选中可加入的房间");
			return;
		}
		InvalidateRoomListJoin();
		string trimmedCode = joinCode.Trim();
		ENetworkType parsedType = GameUtility.GetNetworkTypeByCode(trimmedCode, out var joinCode2);
		if (parsedType == ENetworkType.None && IsLocalAddress(trimmedCode))
		{
			parsedType = ENetworkType.Local;
			joinCode2 = trimmedCode;
		}
		if (parsedType != ENetworkType.Local)
		{
			// Android 移植：只支持局域网直连/LC_ 连接码，不走 Steam/UOS 在线校验
			ShowJoinRoomFailure(SingletonT<LocalizationMgr>.Instance.GetText("RoomError_InvalidCode"));
			return;
		}
		GameRoot.Inst.NetworkType = ENetworkType.Local;
		GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
		GameRoot.Inst.GameMode = EGameMode.NewGame;
		MonoSingletonT<NetManager>.Instance.StartClient(joinCode2, resolveUOSCredentials: true).Forget();
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Setting);
	}

	private static bool IsLocalAddress(string code)
	{
		if (string.IsNullOrWhiteSpace(code))
		{
			return false;
		}
		if (string.Equals(code, "localhost", StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		System.Net.IPAddress ip;
		return System.Net.IPAddress.TryParse(code, out ip) && ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork;
	}

	private string GetJoinCode()
	{
		if (!(mJoinCodeInput == null))
		{
			return mJoinCodeInput.text;
		}
		return string.Empty;
	}

	public void OnSettingBtnClick()
	{
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Setting);
	}

	public void OnDeveloperBtnClick()
	{
	}

	public void OnStartGameBtnClick()
	{
		mainContainer.SafeSetActive(active: false);
		mainContainer2.SafeSetActive(active: true);
		mainContainer3.SafeSetActive(active: false);
		RefreshVisibleServerOptions();
		FocusLoginControl(mCreateGameBtn);
	}

	public void OnDevGroupBtnClick()
	{
		mainContainer.SafeSetActive(active: false);
		mainContainer2.SafeSetActive(active: false);
		mainContainer3.SafeSetActive(active: true);
		FocusLoginControl(developerCloseButton);
	}

	public void OnCloseBtnClick()
	{
		if (HandleModMenuBack())
		{
			return;
		}
		if (mainContainer2.gameObject.activeSelf)
		{
			if ((bool)mRoomListPanel.gameObject && mRoomListPanel.gameObject.activeSelf)
			{
				mainContainer2.SafeSetActive(active: true);
				CloseRoomList();
			}
			else
			{
				mainContainer2.SafeSetActive(active: false);
				mainContainer.SafeSetActive(active: true);
				FocusLoginControl(mStartGameBtn);
			}
		}
		if (mainContainer3.gameObject.activeSelf)
		{
			mainContainer3.SafeSetActive(active: false);
			mainContainer.SafeSetActive(active: true);
			FocusLoginControl(mDeveloperBtn);
		}
	}

	public void OnLobbtBtnClick()
	{
		if (!openingPublicRoomNotice && !SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.CommonPopup))
		{
			if (!publicRoomNoticeShown)
			{
				ShowPublicRoomNoticeAsync().Forget();
			}
			else
			{
				OpenRoomList();
			}
		}
	}

	private async UniTaskVoid ShowPublicRoomNoticeAsync()
	{
		openingPublicRoomNotice = true;
		try
		{
			UICommonPopupView uICommonPopupView = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup)) as UICommonPopupView;
			if (uICommonPopupView == null)
			{
				return;
			}
			if (this == null || !base.gameObject.activeInHierarchy)
			{
				uICommonPopupView.CloseWindow();
				return;
			}
			uICommonPopupView.SetInfo(SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_Tips_Cheat"), SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_continue"), SingletonT<LocalizationMgr>.Instance.GetText("UI_CommonConfirmPop_p_back"), () =>
			{
				if (this != null && base.gameObject.activeInHierarchy)
				{
					OpenRoomList();
				}
			}, null, cancelOnBack: true, useLargeContent: true);
			publicRoomNoticeShown = true;
		}
		finally
		{
			openingPublicRoomNotice = false;
		}
	}

	private void OpenRoomList()
	{
		if (!(mRoomListPanel != null) || !mRoomListPanel.activeInHierarchy)
		{
			SetServerPageInput(enabled: false);
			mRoomListPanel.SafeSetActive(isActive: true);
			InitRoomList();
			LinkRoomBrowser();
			FocusLoginControl(mFullPeopleTog);
		}
	}

	private void SetServerPageInput(bool enabled)
	{
		CanvasGroup component = mainContainer2.GetComponent<CanvasGroup>();
		component.interactable = enabled;
		component.blocksRaycasts = enabled;
	}

	public override void UIBack()
	{
		OnCloseBtnClick();
	}

	public void OnQuitBtnClick()
	{
		SteamTelemetry.FlushBeforeExit();
		Application.Quit();
	}

	private void OnPrivateGameClick(bool isOn)
	{
		if (MonoSingletonT<NetManager>.IsSingletonActive())
		{
			MonoSingletonT<NetManager>.Instance.SetPrivateRoom(isOn);
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetStartupModNotice()
	{
		startupModNoticeShown = false;
	}

	private void InitializeModMenu()
	{
		if (!(mModsButton == null))
		{
			mModsButton.onClick.RemoveListener(OpenModMenu);
			mModsButton.onClick.AddListener(OpenModMenu);
		}
	}

	private void ActivateModMenu()
	{
		InitializeModMenu();
		ModRuntime.MarkStartupComplete();
		CancelStartupModNotice();
		if (!startupModNoticeShown && ModRuntime.GetStartupNotices().Count > 0)
		{
			startupModNoticeLoad = new CancellationTokenSource();
			ShowStartupModNoticeAsync(startupModNoticeLoad.Token).Forget();
		}
	}

	private async UniTask ShowStartupModNoticeAsync(CancellationToken token)
	{
		bool inputLocked = false;
		try
		{
			await UniTask.WaitUntil(() => GameRoot.Inst != null && GameRoot.Inst.InitComplete && !GameRoot.Inst.IsLoadingUIVisible && canvasGroup.interactable && !modsOpening && !SingletonT<UIManager>.Instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup) && !SingletonT<UIManager>.Instance.IsUIOpenOrLoading(EUIWindowType.ModPanel), PlayerLoopTiming.Update, token);
			token.ThrowIfCancellationRequested();
			if (startupModNoticeShown || this == null || !base.gameObject.activeInHierarchy)
			{
				return;
			}
			IReadOnlyList<string> startupNotices = ModRuntime.GetStartupNotices();
			if (startupNotices.Count == 0)
			{
				return;
			}
			string content = ModText.Get("StartupIssues") + "\n\n" + string.Join("\n", startupNotices.Take(5));
			if (startupNotices.Count > 5)
			{
				content = content + "\n" + ModText.Get("StartupFailuresMore", startupNotices.Count - 5);
			}
			content = content + "\n\n" + ModText.Get("StartupIssuesAction");
			startupModPreviousInteractable = canvasGroup.interactable;
			canvasGroup.interactable = false;
			inputLocked = true;
			UICommonPopupView uICommonPopupView = (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup, null, token)) as UICommonPopupView;
			token.ThrowIfCancellationRequested();
			if (!(uICommonPopupView == null))
			{
				startupModPopup = uICommonPopupView;
				openModsAfterStartupNotice = false;
				uICommonPopupView.Closed += OnStartupModPopupClosed;
				uICommonPopupView.SetInfo(content, ModText.Get("StartupManageMods"), ModText.Get("Close"), () =>
				{
					openModsAfterStartupNotice = true;
				}, null);
				uICommonPopupView.EnableScrollableContent();
				startupModNoticeShown = true;
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			CancelStartupModNotice();
			Debug.LogWarning("[Mods] 启动加载失败提示未能显示：" + ex2.Message);
		}
		finally
		{
			if (inputLocked && startupModPopup == null && this != null && base.gameObject.activeInHierarchy && !modsOpening)
			{
				canvasGroup.interactable = startupModPreviousInteractable;
			}
		}
	}

	private void OnStartupModPopupClosed()
	{
		if (startupModPopup != null)
		{
			startupModPopup.Closed -= OnStartupModPopupClosed;
		}
		startupModPopup = null;
		bool flag = openModsAfterStartupNotice;
		openModsAfterStartupNotice = false;
		if (!(this == null) && base.gameObject.activeInHierarchy)
		{
			canvasGroup.interactable = startupModPreviousInteractable;
			if (flag)
			{
				OpenModMenu();
			}
			else if (mModsButton != null)
			{
				SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, mModsButton.gameObject);
			}
		}
	}

	private void CancelStartupModNotice()
	{
		startupModNoticeLoad?.Cancel();
		startupModNoticeLoad?.Dispose();
		startupModNoticeLoad = null;
		openModsAfterStartupNotice = false;
		if (!(startupModPopup == null))
		{
			UICommonPopupView uICommonPopupView = startupModPopup;
			startupModPopup = null;
			uICommonPopupView.Closed -= OnStartupModPopupClosed;
			if (canvasGroup != null)
			{
				canvasGroup.interactable = startupModPreviousInteractable;
			}
			if (Application.isPlaying)
			{
				uICommonPopupView.CloseWindow();
			}
		}
	}

	private async void OpenModMenu()
	{
		UIManager instance = SingletonT<UIManager>.Instance;
		if (modsOpening || instance.IsUIOpenOrLoading(EUIWindowType.ModPanel))
		{
			return;
		}
		modsUiManager = instance;
		int version = ++modsRequestVersion;
		modsOpening = true;
		modsLoad = new CancellationTokenSource();
		CancellationToken token = modsLoad.Token;
		modsPreviousInteractable = canvasGroup.interactable;
		canvasGroup.interactable = false;
		try
		{
			UIWindow uIWindow = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.ModPanel, new ModPanelParam
			{
				Closed = () =>
				{
					if (version == modsRequestVersion)
					{
						RestoreModMenuInput();
					}
				}
			}, token);
			if (token.IsCancellationRequested || this == null || !base.gameObject.activeInHierarchy)
			{
				uIWindow?.CloseWindow();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			Debug.LogError("[Mods] 打开模组面板失败：" + ex2);
		}
		finally
		{
			if (this != null && version == modsRequestVersion)
			{
				modsOpening = false;
				if (!SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.ModPanel))
				{
					RestoreModMenuInput();
				}
			}
		}
	}

	private void RestoreModMenuInput()
	{
		modsLoad?.Dispose();
		modsLoad = null;
		if (!(this == null))
		{
			if (canvasGroup != null)
			{
				canvasGroup.interactable = modsPreviousInteractable;
			}
			if (base.gameObject.activeInHierarchy && mModsButton != null && modsUiManager != null)
			{
				modsUiManager.SwitchSelectObject(base.m_WindowType, mModsButton.gameObject);
			}
		}
	}

	private void CloseModMenu(bool closeWindow = true)
	{
		CancelStartupModNotice();
		modsRequestVersion++;
		modsLoad?.Cancel();
		modsLoad?.Dispose();
		modsLoad = null;
		modsOpening = false;
		if (closeWindow && Application.isPlaying && modsUiManager != null)
		{
			modsUiManager.CloseUI(EUIWindowType.ModPanel);
		}
		if (mModsButton != null)
		{
			mModsButton.onClick.RemoveListener(OpenModMenu);
		}
		if (canvasGroup != null)
		{
			canvasGroup.interactable = true;
		}
	}

	private bool HandleModMenuBack()
	{
		if (modsUiManager == null || (!modsOpening && !modsUiManager.IsUIOpenOrLoading(EUIWindowType.ModPanel)))
		{
			return false;
		}
		CloseModMenu();
		if (base.gameObject.activeInHierarchy)
		{
			InitializeModMenu();
		}
		return true;
	}

	private void OnDestroy()
	{
		CloseModMenu(closeWindow: false);
	}

	public override GameObject FindDefaultSelectable()
	{
		if (mRoomListPanel.activeInHierarchy)
		{
			return mFullPeopleTog.gameObject;
		}
		if (mainContainer2.gameObject.activeInHierarchy)
		{
			return mCreateGameBtn.gameObject;
		}
		if (mainContainer3.gameObject.activeInHierarchy)
		{
			return developerCloseButton.gameObject;
		}
		return mStartGameBtn.gameObject;
	}

	private void FocusRoomFilterOnGamepad()
	{
		if (InputManager.currentControllerType != ControllerType.Joystick || !mRoomListPanel.activeInHierarchy || SingletonT<UIManager>.Instance.GetTopInputWindow() != this || GamepadTextEntry.RestoreSelection())
		{
			return;
		}
		if ((mPingDropDown != null && mPingDropDown.IsExpanded) || (mSearchRoomInput != null && mSearchRoomInput.isFocused))
		{
			GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
			if (gameObject != null)
			{
				SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, gameObject);
			}
		}
		else
		{
			FocusLoginControl(mFullPeopleTog);
		}
	}

	private void FocusLoginControl(Selectable control)
	{
		SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, control.gameObject);
	}

	private bool HasRoomBrowserFocus(Selectable control)
	{
		if (control == null)
		{
			return false;
		}
		UIManager instance = SingletonT<UIManager>.Instance;
		return ((!(instance.GetTopInputWindow() == this)) ? instance.GetSavedSelection(base.m_WindowType) : EventSystem.current?.currentSelectedGameObject) == control.gameObject;
	}

	private void LinkRoomBrowser()
	{
		if (!(roomNavigation == null) && mRoomListPanel.activeInHierarchy)
		{
			bool flag = HasRoomBrowserFocus(roomNavigation);
			roomNavigation.interactable = mRoomInfos.Count > 0;
			List<Selectable> list = new List<Selectable> { mCloseRoomBtn, mFullPeopleTog, mOnlyFriendsTog, mSearchRoomInput, mPingDropDown, mQuickJoinRoomBtn };
			list.RemoveAll((Selectable x) => x == null || !x.isActiveAndEnabled || !x.interactable);
			List<Selectable> list2 = new List<Selectable> { mFreshRoomListButton, mJoinRoomBtn };
			list2.RemoveAll((Selectable x) => x == null || !x.isActiveAndEnabled || !x.interactable);
			Selectable selectable = mFullPeopleTog;
			Selectable selectable2 = ((list2.Count > 0) ? list2[0] : selectable);
			Selectable selectable3 = (roomNavigation.interactable ? roomNavigation : null);
			for (int num = 0; num < list.Count; num++)
			{
				roomLinks.Set(list[num], null, selectable3 ?? selectable2, (num > 0) ? list[num - 1] : null, (num + 1 < list.Count) ? list[num + 1] : null);
			}
			roomLinks.Set(roomNavigation, selectable, selectable2, selectable, selectable2);
			for (int num2 = 0; num2 < list2.Count; num2++)
			{
				roomLinks.Set(list2[num2], selectable3 ?? selectable, null, (num2 > 0) ? list2[num2 - 1] : null, (num2 + 1 < list2.Count) ? list2[num2 + 1] : null);
			}
			if (flag && selectable3 == null)
			{
				FocusLoginControl(selectable);
			}
		}
	}

	internal void FocusCurrentRoom()
	{
		if (mRoomInfos.Count > 0)
		{
			SelectRoomFromGamepad(Mathf.Max(0, mSelectedRoomIndex));
		}
	}

	internal bool MoveRoomSelection(int step)
	{
		int num = mSelectedRoomIndex + step;
		if (num < 0 || num >= mRoomInfos.Count)
		{
			return false;
		}
		SelectRoomFromGamepad(num);
		return true;
	}

	private void SelectRoomFromGamepad(int index)
	{
		mRoomUILit.RevealVerticalElement(index);
		mRoomUILit.SelectElement(index);
	}

	internal void SubmitFocusedRoom()
	{
		if (mJoinRoomBtn.IsInteractable())
		{
			OnJoinRoomClick();
		}
	}

	private void OnRoomListShortcut(eCmdType command, eClickType click, float holdTime)
	{
		if ((command == eCmdType.UITabLeft || command == eCmdType.UITabRight) && click == eClickType.Click && InputManager.currentControllerType == ControllerType.Joystick && !(roomNavigation == null) && roomNavigation.isActiveAndEnabled && !(EventSystem.current?.currentSelectedGameObject != roomNavigation.gameObject) && !(SingletonT<UIManager>.Instance.GetTopInputWindow() != this))
		{
			Selectable selectable = ((command == eCmdType.UITabLeft) ? roomNavigation.FindSelectableOnUp() : roomNavigation.FindSelectableOnDown());
			if (selectable != null && selectable.isActiveAndEnabled && selectable.IsInteractable())
			{
				FocusLoginControl(selectable);
			}
		}
	}

	private void SetBrowserButtonEnabled(Button button, bool enabled)
	{
		if (!(button == null) && button.interactable != enabled)
		{
			bool flag = HasRoomBrowserFocus(button);
			button.interactable = enabled;
			LinkRoomBrowser();
			if ((!enabled & flag) && mRoomListPanel.activeInHierarchy)
			{
				FocusLoginControl(mFullPeopleTog);
			}
		}
	}

	private void InitRoomList()
	{
		InvalidateRoomListJoin();
		if (mFreshRoomListButton != null)
		{
			mFreshRoomListButton.interactable = true;
		}
		mRoomListRequestId++;
		StartRoomListRefreshLoop();
		ApplyRoomFilters();
	}

	private void AddRoomListEvent()
	{
		MsgCenter.Register<eCmdType, eClickType, float>(100, OnRoomListShortcut);
		if (MonoSingletonT<NetManager>.Instance != null)
		{
			MonoSingletonT<NetManager>.Instance.RoomListUpdated -= OnRoomListUpdated;
			MonoSingletonT<NetManager>.Instance.RoomListUpdated += OnRoomListUpdated;
		}
		if (mRoomUILit != null)
		{
			roomNavigation = mRoomUILit.gameObject.GetOrAddComponent<RoomListNavigation>();
			mRoomUILit.Initialize();
			mRoomUILit.OnBindItem = OnBindRoomItem;
			mRoomUILit.OnItemUpdate = OnUpdateRoomItem;
			mRoomUILit.OnItemSelected = OnClickRoomItem;
		}
		mJoinRoomBtn.AddCallback(OnJoinRoomClick);
		mQuickJoinRoomBtn?.AddCallback(OnQuickJoinRoomClick);
		mFreshRoomListButton.AddCallback(OnFreshRoomListClick);
		mCloseRoomBtn.AddCallback(OnCloseRoomBtnClick);
		mFullPeopleTog.AddCallback(OnFullPeopleTogClick);
		mOnlyFriendsTog.AddCallback(OnOnlyFriendsTogClick);
		if (mOnlyFriendsTog != null) mOnlyFriendsTog.gameObject.SetActive(false);
		mSearchRoomInput.AddCallback(OnSearchRoomInputClick);
		if (mPingDropDown != null)
		{
			InitPingDropDown();
		}
		UpdateJoinRoomButton();
	}

	private void InitPingDropDown()
	{
		List<TMP_Dropdown.OptionData> list = new List<TMP_Dropdown.OptionData>();
		for (int i = 0; i < PING_FILTER_THRESHOLDS.Length; i++)
		{
			int num = PING_FILTER_THRESHOLDS[i];
			list.Add(new TMP_Dropdown.OptionData((num <= 0) ? "不限" : $"≤{num}ms"));
		}
		mPingDropDown.ClearOptions();
		mPingDropDown.AddOptions(list);
		mPingDropDown.SetValueWithoutNotify(0);
		mPingDropDown.onValueChanged.AddListener(OnPingDropDownChanged);
		mPingDropDown.gameObject.SafeSetActive(isActive: true);
	}

	private void OnPingDropDownChanged(int index)
	{
		ApplyRoomFilters();
	}

	private int GetSelectedPingLimit()
	{
		if (mPingDropDown == null || !mPingDropDown.gameObject.activeInHierarchy)
		{
			return 0;
		}
		int num = Mathf.Clamp(mPingDropDown.value, 0, PING_FILTER_THRESHOLDS.Length - 1);
		return PING_FILTER_THRESHOLDS[num];
	}

	private static bool IsPingAllowed(LobbyRoom room, int limitMs)
	{
		if (limitMs <= 0)
		{
			return true;
		}
		NetManager netManager = (MonoSingletonT<NetManager>.IsSingletonActive() ? MonoSingletonT<NetManager>.Instance : null);
		int num = ((netManager != null) ? netManager.GetPublicRoomLatencyMs(room) : LobbyRoomLatencyUtility.GetSteamPingMs(room));
		if (num >= 0)
		{
			return num <= limitMs;
		}
		return true;
	}

	private void RemoveRoomListEvent()
	{
		MsgCenter.UnRegister(100, this);
		if (MonoSingletonT<NetManager>.Instance != null)
		{
			MonoSingletonT<NetManager>.Instance.RoomListUpdated -= OnRoomListUpdated;
		}
		mJoinRoomBtn.RemoveCallback(OnJoinRoomClick);
		mQuickJoinRoomBtn?.RemoveCallback(OnQuickJoinRoomClick);
		mFreshRoomListButton.RemoveCallback(OnFreshRoomListClick);
		mCloseRoomBtn.RemoveCallback(OnCloseRoomBtnClick);
		mFullPeopleTog.RemoveCallback(OnFullPeopleTogClick);
		mOnlyFriendsTog.RemoveCallback(OnOnlyFriendsTogClick);
		mSearchRoomInput.RemoveCallback(OnSearchRoomInputClick);
		if (mPingDropDown != null)
		{
			mPingDropDown.onValueChanged.RemoveListener(OnPingDropDownChanged);
		}
	}

	private void OnRoomListUpdated(IReadOnlyList<LobbyRoom> rooms)
	{
		if (mAcceptRoomListUpdates && mRoomListRefreshCancellation != null && !(mRoomListPanel == null) && mRoomListPanel.activeInHierarchy)
		{
			mPendingRoomList = rooms;
			mRoomListRequestId++;
			mRoomListStateDirty = true;
		}
	}

	protected override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (mRoomListRefreshCancellation == null || mRoomListPanel == null || !mRoomListPanel.activeInHierarchy)
		{
			return;
		}
		double realtimeSinceStartupAsDouble = Time.realtimeSinceStartupAsDouble;
		if (realtimeSinceStartupAsDouble >= mNextRoomListAutoRefreshTime)
		{
			mNextRoomListAutoRefreshTime = realtimeSinceStartupAsDouble + 3.0;
			if (!IsRoomLookupPending)
			{
				mRoomQueryQueued = true;
				mRoomListStateDirty = true;
			}
		}
		TryStartRoomListRefresh(realtimeSinceStartupAsDouble);
	}

	protected override void OnLateUpdate(float deltaTime)
	{
		base.OnLateUpdate(deltaTime);
		if (mRoomListStateDirty && mRoomListRefreshCancellation != null && !(mRoomListPanel == null) && mRoomListPanel.activeInHierarchy)
		{
			mRoomListStateDirty = false;
			if (mPendingRoomList != null)
			{
				IReadOnlyList<LobbyRoom> rooms = mPendingRoomList;
				mPendingRoomList = null;
				ApplyRoomList(rooms, mRoomListRequestId);
			}
			else
			{
				UpdateQuickJoinRoomButton();
				UpdateRoomListEmptyTip();
			}
		}
	}

	private void InvalidateRoomListRefresh()
	{
		mRoomListRequestId++;
		StopRoomListRefreshLoop();
		mRoomListPanel.SafeSetActive(isActive: false);
	}

	private void StartRoomListRefreshLoop()
	{
		StopRoomListRefreshLoop();
		mRoomListRefreshCancellation = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
		RequestRoomListRefresh();
		TryStartRoomListRefresh(Time.realtimeSinceStartupAsDouble);
	}

	private void StopRoomListRefreshLoop()
	{
		mRoomQueryVersion++;
		mRoomQueryQueued = false;
		mPendingRoomList = null;
		mRoomListStateDirty = false;
		mAcceptRoomListUpdates = false;
		if (mRoomListRefreshCancellation != null)
		{
			mRoomListRefreshCancellation.Cancel();
			mRoomListRefreshCancellation.Dispose();
			mRoomListRefreshCancellation = null;
		}
	}

	private void ResetRoomListRefreshTimer()
	{
		mNextRoomListAutoRefreshTime = Time.realtimeSinceStartupAsDouble + 10.0;
	}

	private void OnFreshRoomListClick()
	{
		RequestRoomListRefresh();
	}

	private void RequestRoomListRefresh()
	{
		if (mRoomListRefreshCancellation != null && !(mRoomListPanel == null) && mRoomListPanel.activeInHierarchy)
		{
			if (!mRoomQueryQueued)
			{
				mRoomQueryQueued = true;
				mRoomListStateDirty = true;
			}
			ResetRoomListRefreshTimer();
		}
	}

	private void OnJoinRoomClick()
	{
		if (mSelectedRoomIndex >= 0 && mSelectedRoomIndex < mRoomInfos.Count && !mIsJoiningRoom)
		{
			JoinRoomFromListAsync(mRoomInfos[mSelectedRoomIndex]).Forget();
		}
	}

	private void OnQuickJoinRoomClick()
	{
		JoinRoomFromListAsync(null, quickJoin: true).Forget();
	}

	private async UniTaskVoid JoinRoomFromListAsync(LobbyRoom selectedRoom, bool quickJoin = false)
	{
		if ((!quickJoin && selectedRoom == null) || mIsJoiningRoom || !MonoSingletonT<NetManager>.IsSingletonActive() || !base.gameObject.activeInHierarchy || mRoomListPanel == null || !mRoomListPanel.activeInHierarchy || NetworkClient.active || NetworkServer.active)
		{
			return;
		}
		NetManager netManager = MonoSingletonT<NetManager>.Instance;
		if (quickJoin)
		{
			selectedRoom = netManager.PickQuickJoinRoom(mRoomInfos);
			if (selectedRoom == null)
			{
				if (!IsRoomLookupPending)
				{
					ShowQuickJoinLookupPopup(SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_QuickJoinNoAvailableRoom"));
				}
				return;
			}
		}
		int joinVersion = netManager.ClientJoinVersion;
		bool simplifiedChinese = NetManager.UsesSimplifiedChinese;
		string roomUuid = selectedRoom.RoomUuid;
		ENetworkType networkType = UOSRoomUtility.GetNetworkType(selectedRoom);
		CancellationTokenSource cancellation = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
		int requestId = ++mRoomListJoinRequestId;
		mRoomListJoinCancellation = cancellation;
		mIsJoiningRoom = true;
		try
		{
			UpdateJoinRoomButton();
			CancellationToken token = cancellation.Token;
			if (networkType == ENetworkType.Local)
			{
				// Android 移植：局域网房间直接按 IP 连接，不做任何大厅/Steam 校验
				if (!UOSRoomUtility.IsVisibleInRoomList(selectedRoom) || selectedRoom.Status != LobbyRoomStatus.Ready || BlocksManualRoomJoin(selectedRoom))
				{
					NetManager.RecordNetworkJoinPrecheck(networkType, SteamNetworkStat.JoinRejected, GetRoomListFailureDetail(selectedRoom), simplifiedChinese);
					ShowJoinRoomFailure(SingletonT<LocalizationMgr>.Instance.GetText(GetUnavailableRoomTipKey(selectedRoom)));
					RequestRoomListRefresh();
					return;
				}
				GameRoot.Inst.NetworkType = ENetworkType.Local;
				GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
				GameRoot.Inst.GameMode = EGameMode.NewGame;
				mRoomListJoinCancellation = null;
				mIsJoiningRoom = false;
				netManager.StartClient(roomUuid, resolveUOSCredentials: false, simplifiedChinese).Forget();
				SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Setting);
				CloseRoomList();
				return;
			}
			if (networkType == ENetworkType.Edgegap)
			{
				if (!netManager.IsEdgegapConfigured)
				{
					NetManager.RecordNetworkJoinPrecheck(networkType, SteamNetworkStat.JoinOtherFailed, JoinFailureDetail.ClientStateFailed, simplifiedChinese);
					ShowJoinRoomFailure(EdgegapRoomInvite.NotConfiguredMessage);
					return;
				}
				if (!UOSRoomUtility.IsVisibleInRoomList(selectedRoom) || selectedRoom.Status != LobbyRoomStatus.Ready || BlocksManualRoomJoin(selectedRoom))
				{
					NetManager.RecordNetworkJoinPrecheck(networkType, SteamNetworkStat.JoinRejected, GetRoomListFailureDetail(selectedRoom), simplifiedChinese);
					ShowJoinRoomFailure(SingletonT<LocalizationMgr>.Instance.GetText(GetUnavailableRoomTipKey(selectedRoom)));
					RequestRoomListRefresh();
					return;
				}
				GameRoot.Inst.NetworkType = ENetworkType.Edgegap;
				GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
				GameRoot.Inst.GameMode = EGameMode.NewGame;
				mRoomListJoinCancellation = null;
				mIsJoiningRoom = false;
				netManager.JoinEdgegapRoomAsync(roomUuid, default, simplifiedChinese).Forget();
				SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Setting);
				CloseRoomList();
				return;
			}
			if (!quickJoin)
			{
				LobbyRoom lobbyRoom;
				JoinFailureDetail joinFailureDetail;
				if (networkType != ENetworkType.Steam)
				{
					(lobbyRoom, joinFailureDetail) = await QueryCurrentUOSRoomAsync(roomUuid, token);
				}
				else
				{
					(lobbyRoom, joinFailureDetail) = await FindCurrentSteamRoomAsync(roomUuid, token);
				}
				if (!CanContinueRoomListJoin(requestId, cancellation, netManager, joinVersion))
				{
					return;
				}
				if (!UOSRoomUtility.IsVisibleInRoomList(lobbyRoom) || lobbyRoom.Status != LobbyRoomStatus.Ready || UOSRoomUtility.IsFull(lobbyRoom))
				{
					NetManager.RecordNetworkJoinPrecheck(networkType, (lobbyRoom == null) ? SteamNetworkStat.JoinOtherFailed : SteamNetworkStat.JoinRejected, (lobbyRoom == null) ? joinFailureDetail : GetRoomListFailureDetail(lobbyRoom), simplifiedChinese);
					ShowJoinRoomFailure(SingletonT<LocalizationMgr>.Instance.GetText(GetUnavailableRoomTipKey(lobbyRoom)));
					RequestRoomListRefresh();
					return;
				}
				roomUuid = lobbyRoom.RoomUuid;
				networkType = UOSRoomUtility.GetNetworkType(lobbyRoom);
			}
			GameRoot.Inst.NetworkType = networkType;
			GameRoot.Inst.LoadingUI.SafeSetActive(active: true);
			if (CanContinueRoomListJoin(requestId, cancellation, netManager, joinVersion))
			{
				GameRoot.Inst.GameMode = EGameMode.NewGame;
				mRoomListJoinCancellation = null;
				mIsJoiningRoom = false;
				if (quickJoin && networkType == ENetworkType.UOS)
				{
					netManager.StartQuickJoinUOSClientAsync(roomUuid, simplifiedChinese).Forget();
				}
				else
				{
					netManager.StartClient(roomUuid, resolveUOSCredentials: false, simplifiedChinese).Forget();
				}
				SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Setting);
				CloseRoomList();
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			if (CanContinueRoomListJoin(requestId, cancellation, netManager, joinVersion))
			{
				NetManager.RecordNetworkJoinPrecheck(networkType, NetManager.GetNetworkJoinFailure(ex2), NetManager.GetJoinExceptionDetail(ex2), simplifiedChinese);
				DebugUtil.LogE("[UILoginView]加入前检查房间失败：" + ex2.Message);
				string text = SingletonT<LocalizationMgr>.Instance.GetText("RoomTips_StatusCheckFailed");
				if (quickJoin)
				{
					ShowQuickJoinLookupPopup(text);
					return;
				}
				ShowJoinRoomFailure(text);
				RequestRoomListRefresh();
			}
		}
		finally
		{
			bool num = OwnsRoomListJoin(requestId, cancellation);
			if (num)
			{
				mRoomListJoinCancellation = null;
				mIsJoiningRoom = false;
			}
			cancellation.Dispose();
			if (num && this != null && base.gameObject.activeInHierarchy && mRoomListPanel != null && mRoomListPanel.activeInHierarchy)
			{
				UpdateJoinRoomButton();
			}
		}
	}

	private void InvalidateRoomListJoin()
	{
		mRoomListJoinRequestId++;
		CancellationTokenSource cancellationTokenSource = mRoomListJoinCancellation;
		mRoomListJoinCancellation = null;
		mIsJoiningRoom = false;
		cancellationTokenSource?.Cancel();
	}

	private bool OwnsRoomListJoin(int requestId, CancellationTokenSource cancellation)
	{
		if (requestId == mRoomListJoinRequestId)
		{
			return mRoomListJoinCancellation == cancellation;
		}
		return false;
	}

	private bool CanContinueRoomListJoin(int requestId, CancellationTokenSource cancellation, NetManager netManager, int joinVersion)
	{
		if (this != null && OwnsRoomListJoin(requestId, cancellation) && !cancellation.IsCancellationRequested && base.gameObject.activeInHierarchy && mRoomListPanel != null && mRoomListPanel.activeInHierarchy && MonoSingletonT<NetManager>.IsSingletonActive() && (object)MonoSingletonT<NetManager>.Instance == netManager && netManager.ClientJoinVersion == joinVersion && !NetworkClient.active)
		{
			return !NetworkServer.active;
		}
		return false;
	}

	private static async UniTask<(LobbyRoom room, JoinFailureDetail failure)> QueryCurrentUOSRoomAsync(string roomUuid, CancellationToken cancellationToken)
	{
		QueryRoomResponse queryRoomResponse = await LobbyServiceHelper.QueryRoomAsync(roomUuid, cancellationToken);
		if (queryRoomResponse == null || queryRoomResponse.Code != 0)
		{
			return (null, (queryRoomResponse != null) ? NetManager.GetUOSQueryDetail(queryRoomResponse.Code, queryRoomResponse.ServerErrorCode) : JoinFailureDetail.Unknown);
		}
		return (new LobbyRoom
		{
			RoomUuid = queryRoomResponse.RoomUuid,
			JoinCode = queryRoomResponse.JoinCode,
			Status = queryRoomResponse.Status,
			Visibility = queryRoomResponse.Visibility,
			PlayerCount = queryRoomResponse.PlayerCount,
			MaxPlayers = ((queryRoomResponse.MaxPlayers > 0) ? ((uint)queryRoomResponse.MaxPlayers) : 0u),
			CustomProperties = queryRoomResponse.CustomProperties
		}, JoinFailureDetail.Unknown);
	}

	private static async UniTask<(LobbyRoom room, JoinFailureDetail failure)> FindCurrentSteamRoomAsync(string lobbyId, CancellationToken cancellationToken)
	{
		if (!SteamManager.Initialized)
		{
			return (null, JoinFailureDetail.AuthFailed);
		}
		if (!MonoSingletonT<SteamLobbyManager>.IsSingletonActive())
		{
			return (null, JoinFailureDetail.ClientStateFailed);
		}
		return await MonoSingletonT<SteamLobbyManager>.Instance.FetchPublicLobbyRoomForJoinAsync(lobbyId, cancellationToken);
	}

	internal static string GetUnavailableRoomTipKey(LobbyRoom room)
	{
		if (room == null)
		{
			return "RoomTips_Unavailable";
		}
		if (room.Status == LobbyRoomStatus.Closed)
		{
			return "RoomError_NotFoundOrClosed";
		}
		if (room.Visibility != LobbyRoomVisibility.Public)
		{
			return "RoomTips_Unavailable";
		}
		if (room.Status == LobbyRoomStatus.Running)
		{
			return "RoomError_GameStarted";
		}
		uint playerLimit = UOSRoomUtility.GetPlayerLimit(room);
		if (room.Status == LobbyRoomStatus.Ready && playerLimit != 0 && UOSRoomUtility.GetOccupiedSeats(room) >= playerLimit)
		{
			return "RoomError_Full";
		}
		return "RoomTips_Unavailable";
	}

	private static JoinFailureDetail GetRoomListFailureDetail(LobbyRoom room)
	{
		string unavailableRoomTipKey = GetUnavailableRoomTipKey(room);
		if (!(unavailableRoomTipKey == "RoomError_NotFoundOrClosed"))
		{
			if (unavailableRoomTipKey == "RoomError_Full")
			{
				return JoinFailureDetail.RoomFull;
			}
			return JoinFailureDetail.RoomUnavailable;
		}
		return JoinFailureDetail.RoomClosed;
	}

	private static void ShowJoinRoomFailure(string message)
	{
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogW("[UILoginView]" + message);
		}
		if (MonoSingletonT<GameNotifyManager>.Instance != null)
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(message, null, 3f);
		}
	}

	private static void ShowQuickJoinLookupPopup(string message)
	{
		GameUtility.ShowCommonConfirmPop(message, SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), string.Empty, null, null);
	}

	private void OnCloseRoomBtnClick()
	{
		CloseRoomList();
	}

	private void CloseRoomList()
	{
		InvalidateRoomListJoin();
		InvalidateRoomListRefresh();
		SetServerPageInput(enabled: true);
		RefreshVisibleServerOptions();
		FocusLoginControl(mLobbyBtn);
	}

	private void TryStartRoomListRefresh(double now)
	{
		if (mRoomQueryQueued && !mIsRefreshingRoomList && !(now < mNextRoomListRefreshTime) && mRoomListRefreshCancellation != null)
		{
			NetManager netManager = (MonoSingletonT<NetManager>.IsSingletonActive() ? MonoSingletonT<NetManager>.Instance : null);
			if (!(netManager == null) && !netManager.IsRefreshingRoomList)
			{
				mRoomQueryQueued = false;
				mIsRefreshingRoomList = true;
				mAcceptRoomListUpdates = true;
				mRoomListStateDirty = true;
				mNextRoomListRefreshTime = now + 1.0;
				RefreshRoomListAsync(netManager, mRoomQueryVersion, mRoomListRefreshCancellation.Token).Forget();
			}
		}
	}

	private async UniTask RefreshRoomListAsync(NetManager manager, int version, CancellationToken cancellationToken)
	{
		try
		{
			await manager.RefreshRoomListAsync(cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception ex2)
		{
			DebugUtil.LogE("[UILoginView]刷新房间列表异常：" + ex2.Message);
		}
		finally
		{
			mIsRefreshingRoomList = false;
			if (version == mRoomQueryVersion && !cancellationToken.IsCancellationRequested)
			{
				mRoomListStateDirty = true;
			}
		}
	}

	private void ApplyRoomList(IReadOnlyList<LobbyRoom> rooms, int requestId)
	{
		if (requestId != mRoomListRequestId || !base.gameObject.activeInHierarchy || mRoomListRefreshCancellation == null || mRoomListPanel == null || !mRoomListPanel.activeInHierarchy)
		{
			return;
		}
		mAllRoomInfos.Clear();
		mRoomKeys.Clear();
		long num = 0L;
		for (int i = 0; i < rooms.Count; i++)
		{
			LobbyRoom lobbyRoom = rooms[i];
			if (UOSRoomUtility.GetNetworkType(lobbyRoom) == ENetworkType.Local && UOSRoomUtility.IsVisibleInRoomList(lobbyRoom) && mRoomKeys.Add(GetRoomKey(lobbyRoom)))
			{
				num += lobbyRoom.PlayerCount;
				mAllRoomInfos.Add(lobbyRoom);
			}
		}
		if (mOnlineTxt != null)
		{
			mOnlineTxt.SetText(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_RoomOnline"), num));
		}
		ApplyRoomFilters();
	}

	private void ApplyRoomFilters()
	{
		bool flag = HasRoomBrowserFocus(roomNavigation);
		string b = ((mSelectedRoomIndex >= 0 && mSelectedRoomIndex < mRoomInfos.Count) ? GetRoomKey(mRoomInfos[mSelectedRoomIndex]) : string.Empty);
		bool flag2 = mFullPeopleTog != null && mFullPeopleTog.isOn;
		bool flag3 = false;   // Android 移植：只显示局域网房间，忽略 Steam 好友筛选
		bool flag4 = false;
		string text = ((mSearchRoomInput != null) ? mSearchRoomInput.text.Trim() : string.Empty);
		int selectedPingLimit = GetSelectedPingLimit();
		mRoomInfos.Clear();
		mSelectedRoomIndex = -1;
		for (int i = 0; i < mAllRoomInfos.Count; i++)
		{
			LobbyRoom lobbyRoom = mAllRoomInfos[i];
			if (lobbyRoom.PlayerCount != 0 && (lobbyRoom.Status == LobbyRoomStatus.Ready || lobbyRoom.Status == LobbyRoomStatus.Running) && (!flag2 || !BlocksManualRoomJoin(lobbyRoom)) && (text.Length <= 0 || UOSRoomUtility.GetDisplayName(lobbyRoom).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || lobbyRoom.RoomUuid.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0 || (lobbyRoom.JoinCode ?? string.Empty).IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0) && (!flag3 || (flag4 && IsRoomHostedByFriend(lobbyRoom))) && IsPingAllowed(lobbyRoom, selectedPingLimit))
			{
				if (string.Equals(GetRoomKey(lobbyRoom), b, StringComparison.OrdinalIgnoreCase))
				{
					mSelectedRoomIndex = mRoomInfos.Count;
				}
				mRoomInfos.Add(lobbyRoom);
			}
		}
		if (mRoomUILit != null)
		{
			mRoomUILit.SelectElement(-1, invokeItemSelect: false);
			mRoomUILit.SetElementAmount(mRoomInfos.Count);
			if (flag && mSelectedRoomIndex >= 0)
			{
				mRoomUILit.RevealVerticalElement(mSelectedRoomIndex);
			}
			mRoomUILit.SelectElement(mSelectedRoomIndex, invokeItemSelect: false);
		}
		UpdateJoinRoomButton();
		LinkRoomBrowser();
		if (flag && mSelectedRoomIndex < 0)
		{
			FocusLoginControl(mFullPeopleTog);
		}
		UpdateRoomListEmptyTip();
	}

	private void UpdateRoomListEmptyTip()
	{
		ShowTip(mRoomInfos.Count == 0, (mRoomInfos.Count != 0) ? string.Empty : (IsRoomLookupPending ? "UI_Login_QueryingRooms" : "UI_Login_NoMatchingRooms"));
	}

	private static string GetRoomKey(LobbyRoom room)
	{
		return UOSRoomUtility.GetNetworkType(room) switch
		{
			ENetworkType.Local => "local:", 
			ENetworkType.Edgegap => "edgegap:", 
			ENetworkType.Steam => "steam:", 
			_ => "uos:", 
		} + room.RoomUuid;
	}

	private static bool IsRoomHostedByFriend(LobbyRoom room)
	{
		if (room == null || !ulong.TryParse(room.OwnerId, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result == 0L)
		{
			return false;
		}
		return SteamFriends.HasFriend(new CSteamID(result), EFriendFlags.k_EFriendFlagImmediate);
	}

	private void UpdateJoinRoomButton()
	{
		UpdateQuickJoinRoomButton();
		if (!(mJoinRoomBtn == null))
		{
			bool flag = false;
			if (mSelectedRoomIndex >= 0 && mSelectedRoomIndex < mRoomInfos.Count)
			{
				LobbyRoom lobbyRoom = mRoomInfos[mSelectedRoomIndex];
				flag = !mIsJoiningRoom && lobbyRoom.Status == LobbyRoomStatus.Ready && !BlocksManualRoomJoin(lobbyRoom);
			}
			SetBrowserButtonEnabled(mJoinRoomBtn, flag);
		}
	}

	private static bool BlocksManualRoomJoin(LobbyRoom room)
	{
		if (UOSRoomUtility.IsFull(room))
		{
			if (MonoSingletonT<NetManager>.IsSingletonActive())
			{
				return !MonoSingletonT<NetManager>.Instance.CanRecoverEdgegapSeat(room);
			}
			return true;
		}
		return false;
	}

	private void UpdateQuickJoinRoomButton()
	{
		if (mQuickJoinRoomBtn == null)
		{
			return;
		}
		bool flag = !IsRoomLookupPending;
		if (!mIsJoiningRoom && !flag && MonoSingletonT<NetManager>.IsSingletonActive())
		{
			foreach (LobbyRoom mRoomInfo in mRoomInfos)
			{
				if (mRoomInfo.Status == LobbyRoomStatus.Ready && !UOSRoomUtility.IsFull(mRoomInfo) && (!UOSRoomUtility.IsEdgegapRoom(mRoomInfo) || MonoSingletonT<NetManager>.Instance.IsEdgegapConfigured))
				{
					flag = true;
					break;
				}
			}
		}
		SetBrowserButtonEnabled(mQuickJoinRoomBtn, !mIsJoiningRoom & flag);
	}

	private bool TryGetSelectedRoomJoinCode(out string joinCode)
	{
		joinCode = string.Empty;
		if (mSelectedRoomIndex < 0 || mSelectedRoomIndex >= mRoomInfos.Count)
		{
			return false;
		}
		LobbyRoom lobbyRoom = mRoomInfos[mSelectedRoomIndex];
		if (lobbyRoom.Status != LobbyRoomStatus.Ready)
		{
			DebugUtil.LogE($"[UILoginView]房间当前不可加入：{lobbyRoom.RoomUuid}, status:{lobbyRoom.Status}");
			return false;
		}
		if (BlocksManualRoomJoin(lobbyRoom))
		{
			DebugUtil.LogE("[UILoginView]房间已满员，无法加入：" + lobbyRoom.RoomUuid);
			return false;
		}
		switch (UOSRoomUtility.GetNetworkType(lobbyRoom))
		{
		case ENetworkType.Local:
			GameRoot.Inst.NetworkType = ENetworkType.Local;
			joinCode = "LC_" + lobbyRoom.RoomUuid;
			break;
		case ENetworkType.Edgegap:
			GameRoot.Inst.NetworkType = ENetworkType.Edgegap;
			joinCode = lobbyRoom.RoomUuid;
			break;
		case ENetworkType.Steam:
			GameRoot.Inst.NetworkType = ENetworkType.Steam;
			joinCode = lobbyRoom.RoomUuid;
			break;
		default:
			GameRoot.Inst.NetworkType = ENetworkType.UOS;
			joinCode = lobbyRoom.RoomUuid;
			break;
		}
		return true;
	}

	private void OnUpdateRoomItem(CircleUIListItem item)
	{
		int count = mRoomInfos.Count;
		if (!(item == null) && item.Index >= 0 && item.Index < count)
		{
			RoomItem roomItem = item.gameObjectBindScript as RoomItem;
			if (!(roomItem == null))
			{
				roomItem.SetData(mRoomInfos[item.Index]);
			}
		}
	}

	private object OnBindRoomItem(GameObject itemObject)
	{
		return itemObject.GetComponent<RoomItem>();
	}

	private void OnClickRoomItem(CircleUIListItem item)
	{
		mSelectedRoomIndex = ((item != null && item.Index >= 0 && item.Index < mRoomInfos.Count) ? item.Index : (-1));
		UpdateJoinRoomButton();
	}

	private void ShowTip(bool isShow, string tipKey)
	{
		if (!(mTipTxt == null))
		{
			mTipTxt.SetKey(tipKey);
			mTipTxt.SafeSetActive(isShow);
		}
	}

	private void OnOnlyFriendsTogClick(bool isOn)
	{
		ApplyRoomFilters();
	}

	private void OnFullPeopleTogClick(bool isOn)
	{
		ApplyRoomFilters();
	}

	private void OnSearchRoomInputClick(string content)
	{
		ApplyRoomFilters();
	}

	private void InitServerDropDown(IUIParam param)
	{
		if (mServerListDorpDown == null)
		{
			DebugUtil.LogE("[UILoginView]服务器下拉框未绑定，无法选择网络");
			return;
		}
		InvalidateServerDropDownRefresh();
		mServerDropDownActive = true;
		RebuildServerOptions();
		mServerListDorpDown.onValueChanged.RemoveListener(OnServerDropDownClick);
		mServerListDorpDown.onValueChanged.AddListener(OnServerDropDownClick);
		mServerListDorpDown.captionText.supportRichText = true;
		if (mServerListDorpDown.itemText != null)
		{
			mServerListDorpDown.itemText.supportRichText = true;
		}
		if (param is GlobalHostRetryParam { RestoreSelection: not false })
		{
			mServerListDorpDown.SetValueWithoutNotify(1);
			ApplyServerSelection(1);
		}
		else
		{
			ApplyDefaultServerSelection();
		}
		UpdateServerOptionColors();
		if (mServerListDorpDown != null)
		{
			mServerListDorpDown.interactable = false;   // 锁定局域网，不允许切换到 CN/Global
		}
		if (mNoServerListTipGo != null)
		{
			mNoServerListTipGo.SafeSetActive(isActive: false);
		}
		mServerListDorpDown.gameObject.SafeSetActive(isActive: true);
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
	}

	private void InvalidateServerDropDownRefresh()
	{
		if (mServerDropDownActive)
		{
			mServerDropDownActive = false;
			CancellationTokenSource cancellationTokenSource = mServerLatencyLifetime;
			mServerLatencyLifetime = null;
			mServerLatencyWait = null;
			cancellationTokenSource?.Cancel();
			if (mServerListDorpDown != null)
			{
				mServerListDorpDown.onValueChanged.RemoveListener(OnServerDropDownClick);
			}
			if (mServerLatencyManager != null)
			{
				mServerLatencyManager.RegionLatencyUpdated -= OnServerRegionLatencyUpdated;
			}
			mServerLatencyManager = null;
			MsgCenter.UnRegister(1001, this);
		}
	}

	private NetManager BindServerLatencyManager()
	{
		NetManager netManager = (MonoSingletonT<NetManager>.IsSingletonActive() ? MonoSingletonT<NetManager>.Instance : null);
		if ((object)netManager != mServerLatencyManager)
		{
			if (mServerLatencyManager != null)
			{
				mServerLatencyManager.RegionLatencyUpdated -= OnServerRegionLatencyUpdated;
			}
			mServerLatencyManager = netManager;
			if (netManager != null)
			{
				netManager.RegionLatencyUpdated += OnServerRegionLatencyUpdated;
				netManager.RefreshRegionPingAsync().Forget();
			}
		}
		return netManager;
	}

	private void RefreshVisibleServerOptions()
	{
		if (mServerDropDownActive && IsServerSelectionVisible())
		{
			BindServerLatencyManager();
			UpdateServerOptionColors();
			StartServerLatencyRefresh();
		}
	}

	private bool IsServerSelectionVisible()
	{
		if (mainContainer2 != null && mainContainer2.gameObject.activeInHierarchy)
		{
			if (!(mRoomListPanel == null))
			{
				return !mRoomListPanel.activeInHierarchy;
			}
			return true;
		}
		return false;
	}

	private void StartServerLatencyRefresh()
	{
		if (GetGlobalServerNetworkType() == ENetworkType.Edgegap)
		{
			if (mServerLatencyLifetime != null)
			{
				mServerLatencyWait?.Cancel();
				return;
			}
			mServerLatencyLifetime = CancellationTokenSource.CreateLinkedTokenSource(this.GetCancellationTokenOnDestroy());
			RefreshServerLatencyLoopAsync(mServerLatencyLifetime).Forget();
		}
	}

	private async UniTask RefreshServerLatencyLoopAsync(CancellationTokenSource lifetime)
	{
		CancellationToken token = lifetime.Token;
		try
		{
			do
			{
				NetManager manager = BindServerLatencyManager();
				if (manager != null)
				{
					await manager.RefreshEdgegapLatencyAsync(token);
				}
				if (token.IsCancellationRequested || !IsServerSelectionVisible())
				{
					break;
				}
				int millisecondsDelay = 5000;
				if (manager != null && manager.GetEdgegapGlobalLatencyMs(out var validForMs) >= 0)
				{
					millisecondsDelay = validForMs;
				}
				else
				{
					UpdateServerOptionColors();
				}
				using CancellationTokenSource wait = CancellationTokenSource.CreateLinkedTokenSource(token);
				mServerLatencyWait = wait;
				try
				{
					await UniTask.Delay(millisecondsDelay, ignoreTimeScale: true, PlayerLoopTiming.Update, wait.Token);
				}
				catch (OperationCanceledException) when (wait.IsCancellationRequested)
				{
				}
				finally
				{
					if (mServerLatencyWait == wait)
					{
						mServerLatencyWait = null;
					}
				}
			}
			while (!token.IsCancellationRequested && IsServerSelectionVisible() && GetGlobalServerNetworkType() == ENetworkType.Edgegap);
		}
		finally
		{
			if (mServerLatencyLifetime == lifetime)
			{
				mServerLatencyLifetime = null;
			}
			lifetime.Dispose();
		}
	}

	private void OnServerDropDownClick(int index)
	{
		ApplyServerSelection(index);
	}

	private void OnSettingChanged(ESettingType type, string content)
	{
		if (type == ESettingType.Language)
		{
			RefreshLogo();
			if (MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.ResortRoomListForLanguage();
			}
			RequestRoomListRefresh();
			if (mServerListDorpDown == null)
			{
				DebugUtil.LogE("[UILoginView]服务器下拉框未绑定，无法选择网络");
				return;
			}
			bool keepLocalSelection = mServerListDorpDown.value == 2;
			RebuildServerOptions();
			ApplyDefaultServerSelection(keepLocalSelection);
			UpdateServerOptionColors();
		}
	}

	private void RebuildServerOptions()
	{
		mServerListDorpDown.ClearOptions();
		mServerListDorpDown.AddOptions(new List<string>
		{
			SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_CN"),
			SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_Global"),
			SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_LOCAL")
		});
	}

	private void ApplyDefaultServerSelection(bool keepLocalSelection = false)
	{
		// Android 移植：只允许局域网联机，默认/强制选择 LOCAL
		int num = 2;
		mServerListDorpDown.SetValueWithoutNotify(num);
		ApplyServerSelection(num);
	}

	private bool IsEditorLocalNetwork()
	{
		if (Application.isEditor)
		{
			return GameRoot.Inst.NetworkType == ENetworkType.Local;
		}
		return false;
	}

	private void ApplyServerSelection(int index)
	{
		// Android 移植：无论点哪个选项都锁定局域网模式
		if (mServerListDorpDown != null && mServerListDorpDown.value != 2)
		{
			mServerListDorpDown.SetValueWithoutNotify(2);
		}
		if (GameRoot.Inst != null)
		{
			GameRoot.Inst.NetworkType = ENetworkType.Local;
		}
	}

	private static ENetworkType GetServerNetworkType(int index)
	{
		return ENetworkType.Local;
	}

	private static ENetworkType GetGlobalServerNetworkType()
	{
		if (!(GameRoot.Inst == null) && !GameRoot.Inst.UseEdgegapForGlobal)
		{
			return ENetworkType.Steam;
		}
		return ENetworkType.Edgegap;
	}

	private void OnServerRegionLatencyUpdated()
	{
		UpdateServerOptionColors();
	}

	private void UpdateServerOptionColors()
	{
		if (!(mServerListDorpDown == null) && mServerListDorpDown.options.Count > 2)
		{
			string serverLatencyColor = GetServerLatencyColor(MonoSingletonT<NetManager>.IsSingletonActive() ? MonoSingletonT<NetManager>.Instance.GetRegionLatencyMs("Shanghai") : (-1));
			string serverLatencyColor2 = GetServerLatencyColor((MonoSingletonT<NetManager>.IsSingletonActive() && GetGlobalServerNetworkType() == ENetworkType.Edgegap) ? MonoSingletonT<NetManager>.Instance.GetEdgegapGlobalLatencyMs() : (-1));
			string text = SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_CN");
			string text2 = SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_Global");
			string text3 = SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_P_LOCAL");
			mServerListDorpDown.options[0].text = "<color=#" + serverLatencyColor + ">" + text + "</color>";
			mServerListDorpDown.options[1].text = "<color=#" + serverLatencyColor2 + ">" + text2 + "</color>";
			mServerListDorpDown.options[2].text = "<color=#6BFB59>" + text3 + "</color>";
			mServerListDorpDown.RefreshShownValue();
			mServerListDorpDown.RefreshLocalizedDropdownFont();
			RefreshOpenServerOptions();
		}
	}

	private void RefreshOpenServerOptions()
	{
		Transform transform = mServerListDorpDown.template?.parent?.Find("Dropdown List");
		if (transform == null)
		{
			return;
		}
		Toggle[] componentsInChildren = transform.GetComponentsInChildren<Toggle>();
		if (componentsInChildren.Length != mServerListDorpDown.options.Count)
		{
			return;
		}
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Text componentInChildren = componentsInChildren[i].GetComponentInChildren<Text>();
			if (componentInChildren != null)
			{
				componentInChildren.SetLocalizedContent(mServerListDorpDown.options[i].text);
			}
		}
	}

	private static string GetServerLatencyColor(int pingMs)
	{
		if (pingMs >= 0)
		{
			if (pingMs > 100)
			{
				if (pingMs > 200)
				{
					return "E32119";
				}
				return "FFFF00";
			}
			return "6BFB59";
		}
		return "FFFF00";
	}

	private ENetworkType GetSelectedServerNetworkType()
	{
		return ENetworkType.Local;
	}
}
