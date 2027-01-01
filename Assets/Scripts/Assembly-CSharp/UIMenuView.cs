using System;
using Cysharp.Threading.Tasks;
using Rewired;
using Steamworks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class UIMenuView : UIWindow
{
	[SerializeField]
	private Button mReturnGameBtn;

	[SerializeField]
	private Button mReturnCorridorBtn;

	[SerializeField]
	private Button mInviteBtn;

	[SerializeField]
	private Button mSettingBtn;

	[SerializeField]
	private Button mBackRoomBtn;

	[SerializeField]
	private Button mQuitGameBtn;

	[SerializeField]
	private Button mEnterLevel;

	[SerializeField]
	private Button mToMaleTeacherButton;

	[SerializeField]
	[FormerlySerializedAs("mToTeacherButton")]
	private Button mToFemaleTeacherButton;

	[SerializeField]
	private Button mToStudentButton;

	[SerializeField]
	private Button mStartClassButton;

	[SerializeField]
	private Text mJoinCodeTxt;

	[SerializeField]
	private Button mJoinCodeCopyBtn;

	[SerializeField]
	[Tooltip("打开游戏的 Steam 商店页面，供玩家添加至愿望单")]
	private Button mWYDBtn;

	[SerializeField]
	private Button mRoomSettingBtn;

	private UIWindow mHiddenHud;

	private Canvas mHiddenHudCanvas;

	private bool mHudInteractable;

	private bool mHudBlocksRaycasts;

	private int mMenuOpenVersion;

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Menu;
		base.m_CanvasOrder = ECanvasOrderType.Special;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		AddEvent();
		ShowJoinCode();
		mToMaleTeacherButton.SafeSetActive(active: false);
		mToFemaleTeacherButton.SafeSetActive(active: false);
		mToStudentButton.SafeSetActive(active: false);
		mStartClassButton.SafeSetActive(active: false);
	}

	protected override void OnPassive()
	{
		mMenuOpenVersion++;
		base.OnPassive();
		RemoveEvent();
	}

	public override void CloseWindow()
	{
		mMenuOpenVersion++;
		base.CloseWindow();
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}

	private void OnEnable()
	{
		UIWindow openUI = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.BattleMain);
		if (!(openUI == null) && !(openUI.canvasGroup == null))
		{
			mHiddenHud = openUI;
			if (openUI.TryGetComponent<Canvas>(out var component) && component.enabled)
			{
				mHiddenHudCanvas = component;
				component.enabled = false;
			}
			mHudInteractable = openUI.canvasGroup.interactable;
			mHudBlocksRaycasts = openUI.canvasGroup.blocksRaycasts;
			openUI.canvasGroup.interactable = false;
			openUI.canvasGroup.blocksRaycasts = false;
		}
	}

	private void OnDisable()
	{
		if (mHiddenHudCanvas != null)
		{
			mHiddenHudCanvas.enabled = true;
		}
		mHiddenHudCanvas = null;
		if (mHiddenHud != null && mHiddenHud.canvasGroup != null)
		{
			mHiddenHud.canvasGroup.interactable = mHudInteractable;
			mHiddenHud.canvasGroup.blocksRaycasts = mHudBlocksRaycasts;
		}
		mHiddenHud = null;
	}

	private void AddEvent()
	{
		mReturnGameBtn.AddCallback(OnReturnGameBtnClick);
		mReturnCorridorBtn.AddCallback(OnReturnCorridorClick);
		mInviteBtn.AddCallback(OnInviteClick);
		mSettingBtn.AddCallback(OnSettingBtnClick);
		mBackRoomBtn.AddCallback(OnBackLevelBtnClick);
		mQuitGameBtn.AddCallback(OnEnterLoginBtnClick);
		mEnterLevel.AddCallback(OnEnterLevelBtnClick);
		mJoinCodeCopyBtn.AddCallback(OnJoinCodeCopyBtnClick);
		mToStudentButton.AddCallback(OnToStudentButton);
		mStartClassButton.AddCallback(OnStartClassButton);
		mWYDBtn.AddCallback(OnWYDBtnClick);
		mRoomSettingBtn.AddCallback(OnRoomSettingBtnClick);
		MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged += ShowJoinCode;
	}

	private void RemoveEvent()
	{
		mReturnGameBtn.RemoveCallback(OnReturnGameBtnClick);
		mReturnCorridorBtn.RemoveCallback(OnReturnCorridorClick);
		mInviteBtn.RemoveCallback(OnInviteClick);
		mSettingBtn.RemoveCallback(OnSettingBtnClick);
		mBackRoomBtn.RemoveCallback(OnBackLevelBtnClick);
		mQuitGameBtn.RemoveCallback(OnEnterLoginBtnClick);
		mEnterLevel.RemoveCallback(OnEnterLevelBtnClick);
		mJoinCodeCopyBtn.RemoveCallback(OnJoinCodeCopyBtnClick);
		mToStudentButton.RemoveCallback(OnToStudentButton);
		mStartClassButton.RemoveCallback(OnStartClassButton);
		mWYDBtn.RemoveCallback(OnWYDBtnClick);
		mRoomSettingBtn.RemoveCallback(OnRoomSettingBtnClick);
		MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged -= ShowJoinCode;
	}

	private void OnEnterLevelBtnClick()
	{
		CloseWindow();
		MonoSingletonT<RoomManager>.Instance.EnterLevelScene(3001);
	}

	private void OnBackLevelBtnClick()
	{
		CloseWindow();
		MonoSingletonT<RoomManager>.Instance.LeaveLevelScene();
	}

	private void OnEnterLoginBtnClick()
	{
		CloseWindow();
		MonoSingletonT<RoomManager>.Instance.LeaveRoom();
	}

	private void OnReturnCorridorClick()
	{
		MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<CorridorReturnComponent>()?.RequestReturn();
	}

	private void OnReturnGameBtnClick()
	{
		CloseWindow();
	}

	private void OnInviteClick()
	{
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			int version = mMenuOpenVersion;
			MonoSingletonT<SteamFriendsManager>.Instance.InviteEdgegapFriendAsync(() => this != null && version == mMenuOpenVersion && base.gameObject.activeInHierarchy).Forget();
		}
		else
		{
			MonoSingletonT<SteamFriendsManager>.Instance.InviteFriend();
		}
	}

	private void OnSettingBtnClick()
	{
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Setting);
	}

	private void OnJoinCodeCopyBtnClick()
	{
		CopyJoinCodeAsync().Forget();
	}

	private async UniTask CopyJoinCodeAsync()
	{
		string text;
		if (GameRoot.Inst.NetworkType == ENetworkType.Edgegap)
		{
			int version = mMenuOpenVersion;
			NetManager manager = MonoSingletonT<NetManager>.Instance;
			Exception failure = null;
			try
			{
				text = await manager.GetEdgegapShareCodeAsync();
			}
			catch (OperationCanceledException)
			{
				return;
			}
			catch (Exception ex2)
			{
				failure = ex2;
				text = null;
			}
			if (this == null || version != mMenuOpenVersion || !base.gameObject.activeInHierarchy)
			{
				return;
			}
			if (string.IsNullOrEmpty(text))
			{
				MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(EdgegapPopupText.Format("InviteFriend_Fail_Tip", failure), null, 3f);
				return;
			}
			if (text != manager.EdgegapJoinCode)
			{
				return;
			}
		}
		else
		{
			text = GameUtility.GetCustomJoinCode();
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
		}
		GUIUtility.systemCopyBuffer = text;
		MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(SingletonT<LocalizationMgr>.Instance.GetText("UI_Menu_JoinCodeCopied"), null, 3f);
	}

	private void ShowJoinCode()
	{
		string customJoinCode = GameUtility.GetCustomJoinCode();
		bool flag = GameRoot.Inst.NetworkType == ENetworkType.Edgegap && MonoSingletonT<NetManager>.Instance.CanShareEdgegapRoom;
		bool flag2 = !string.IsNullOrEmpty(customJoinCode) | flag;
		if (!flag2 && mJoinCodeCopyBtn.gameObject.activeSelf && InputManager.currentControllerType == ControllerType.Joystick)
		{
			UIManager instance = SingletonT<UIManager>.Instance;
			if (((!(instance.GetTopInputWindow() == this)) ? instance.GetSavedSelection(base.m_WindowType) : EventSystem.current?.currentSelectedGameObject) == mJoinCodeCopyBtn.gameObject)
			{
				instance.SwitchSelectObject(base.m_WindowType, mReturnGameBtn.gameObject);
			}
		}
		mJoinCodeCopyBtn.SafeSetActive(flag2);
		mJoinCodeTxt.SafeSetActive(flag2);
		if (flag2)
		{
			mJoinCodeTxt.SetText(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Menu_JoinCode"), string.IsNullOrEmpty(customJoinCode) ? "--" : customJoinCode));
		}
	}

	public void OnToStudentButton()
	{
	}

	public void OnStartClassButton()
	{
	}

	private void OnWYDBtnClick()
	{
		if (SteamManager.Initialized && SteamUtils.IsOverlayEnabled())
		{
			SteamFriends.ActivateGameOverlayToStore(ConstantDefine.STEAM_APPID, EOverlayToStoreFlag.k_EOverlayToStoreFlag_None);
		}
		else
		{
			Application.OpenURL($"https://store.steampowered.com/app/{ConstantDefine.STEAM_APPID.m_AppId}/");
		}
	}

	private void OnRoomSettingBtnClick()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Menu);
		SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.RoomSetting).Forget();
	}
}
