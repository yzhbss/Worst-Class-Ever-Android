using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RoomSettingPanel : UIPanel
{
	public struct RoomPlayerInfo
	{
		public string PlayerName;

		public ulong SteamID;

		public ulong PlayerUID;

		public bool IsMuted;

		public bool CanManage;

		public bool CanMute;

		public bool IsHost { get; set; }
	}

	[SerializeField]
	[Tooltip("当前房间名称，结束输入后提交。")]
	private InputField mRoomNameInput;

	[SerializeField]
	[Tooltip("打开当前规则页签。")]
	private Button mRuleSettingBtn;

	[SerializeField]
	[Tooltip("当前规则摘要。")]
	private Text mRuleCurSettingTxt;

	[SerializeField]
	[Tooltip("上课铃权限：所有玩家或仅房主，选择后即时生效。")]
	private Dropdown mClassBellDropdown;

	[SerializeField]
	[Tooltip("房间玩家循环列表。")]
	private CircleUIList mPlayerRoomList;

	[SerializeField]
	[Tooltip("房间人数上限输入。")]
	private InputField mPlayerMaxCountInput;

	[SerializeField]
	[Tooltip("人数上限滑条，数值变化时提交。")]
	private Slider mPlayerMaxCountSlider;

	[SerializeField]
	[Tooltip("公开/私人房间下拉框。")]
	private Dropdown mRoomModeDropdown;

	[SerializeField]
	[Tooltip("玩家操作按钮的悬停提示。")]
	private GameObject mBtnDesRoot;

	[SerializeField]
	[Tooltip("玩家操作提示文本。")]
	private Text mBtnDesTxt;

	[SerializeField]
	private Vector3 mOffsetPos = new Vector2(0f, -30f);

	private readonly List<RoomPlayerInfo> mRoomPlayerList = new List<RoomPlayerInfo>();

	private readonly HashSet<RoomPlayerItem> mBoundPlayerItems = new HashSet<RoomPlayerItem>();

	private readonly List<VoiceActivity> mVoiceActivities = new List<VoiceActivity>();

	private readonly Dictionary<ulong, float> mVoiceLevels = new Dictionary<ulong, float>();

	private bool mInitialized;

	private bool mDirty;

	private bool mRefreshingCapacity;

	private int mSettingsSubmissionVersion;

	private NetworkConnectionToClient mPendingKickConnection;

	private readonly GeneratedNavigation mNavigation = new GeneratedNavigation();

	private Selectable mHeader;

	public Button RuleSettingButton => mRuleSettingBtn;

	internal Selectable FirstNavigationControl
	{
		get
		{
			if (!CanNavigate(mRoomNameInput))
			{
				return mRuleSettingBtn;
			}
			return mRoomNameInput;
		}
	}

	public GameObject HintTemplate => mBtnDesRoot;

	public event Action RuleSettingRequested;

	internal void SetNavigationHeader(Selectable header)
	{
		mHeader = header;
	}

	public void InitPanel()
	{
		if (!mInitialized)
		{
			mInitialized = true;
			mRoomNameInput.onEndEdit.AddListener(OnChangeRoomName);
			mPlayerMaxCountInput.onEndEdit.AddListener(OnChangePlayerMaxCount);
			mPlayerMaxCountSlider.wholeNumbers = true;
			mPlayerMaxCountSlider.minValue = 2f;
			mPlayerMaxCountSlider.maxValue = 8f;
			mPlayerMaxCountSlider.onValueChanged.AddListener(OnChangePlayerMaxCountSlider);
			mRoomModeDropdown.ClearOptions();
			mRoomModeDropdown.AddOptions(new List<string>
			{
				SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_PrivateRoom"),
				SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_PublicRoom")
			});
			mRoomModeDropdown.onValueChanged.AddListener(OnChangeRoomMode);
			mClassBellDropdown.ClearOptions();
			mClassBellDropdown.AddOptions(new List<string>
			{
				SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_Class_BellPermission_Everyone"),
				SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_Class_BellPermission_HostOnly")
			});
			mClassBellDropdown.onValueChanged.AddListener(OnChangeClassBellPermission);
			mPlayerRoomList.OnBindItem = OnBindRoomPlayerItem;
			mPlayerRoomList.OnItemUpdate = OnRoomPlayerItemUpdate;
			mPlayerRoomList.Initialize();
			MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged += MarkDirty;
			SingletonT<RoomRuleDataManager>.Instance.RuleValuesChanged += MarkDirty;
			MonoSingletonT<UnitManager>.Instance.PlayerListChanged += MarkDirty;
			MsgCenter.Register(1002, MarkDirty);
			if (mRuleSettingBtn != null)
			{
				mRuleSettingBtn.AddCallback(OnRuleSettingBtnClick);
			}
			HideBtnDes();
			RefreshCurrentRuleSettingText();
			MarkDirty();
		}
	}

	public void FreshPanel()
	{
		base.gameObject.SetActive(value: true);
		if (mInitialized)
		{
			RefreshRoomData();
		}
	}

	protected override void OnLateUpdate(float deltaTime)
	{
		base.OnLateUpdate(deltaTime);
		if (mInitialized)
		{
			if (mDirty)
			{
				RefreshRoomData();
			}
			RefreshPlayerVoiceLevels();
		}
	}

	private void RefreshPlayerVoiceLevels()
	{
		mVoiceLevels.Clear();
		mVoiceActivities.Clear();
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.CollectVoiceActivity(mVoiceActivities);
		}
		foreach (VoiceActivity mVoiceActivity in mVoiceActivities)
		{
			Unit unit = (mVoiceActivity.IsLocal ? MonoSingletonT<UnitManager>.Instance.localPlayer : MonoSingletonT<RoomManager>.Instance.FindVoicePlayer(mVoiceActivity.VoiceId));
			if (unit != null && unit.isActived)
			{
				mVoiceLevels[unit.UID] = mVoiceActivity.Level;
			}
		}
		foreach (RoomPlayerItem mBoundPlayerItem in mBoundPlayerItems)
		{
			if (!(mBoundPlayerItem == null) && mBoundPlayerItem.isActiveAndEnabled)
			{
				mVoiceLevels.TryGetValue(mBoundPlayerItem.PlayerUID, out var value);
				mBoundPlayerItem.RefreshVoiceLevel(value, Time.unscaledDeltaTime, MonoSingletonT<RoomManager>.Instance.IsPlayerVoiceMuted(mBoundPlayerItem.PlayerUID));
			}
		}
	}

	private void MarkDirty()
	{
		mDirty = true;
	}

	private void RefreshRoomData()
	{
		mDirty = false;
		Selectable roomFocus = GetRoomFocus();
		RoomPlayerItem roomPlayerItem = ((roomFocus != null) ? roomFocus.GetComponentInParent<RoomPlayerItem>() : null);
		ulong num = ((roomPlayerItem != null) ? roomPlayerItem.PlayerUID : 0);
		bool flag = roomPlayerItem != null && roomFocus == roomPlayerItem.KickButton;
		bool flag2 = roomPlayerItem != null && roomFocus == roomPlayerItem.AddFriendButton;
		Selectable firstNavigationControl = FirstNavigationControl;
		RoomManager instance = MonoSingletonT<RoomManager>.Instance;
		bool flag3 = MonoSingletonT<NetManager>.Instance.IsHost();
		mRoomNameInput.interactable = flag3;
		mPlayerMaxCountInput.interactable = flag3;
		mPlayerMaxCountSlider.interactable = flag3;
		mRoomModeDropdown.SetDropdownInteractable(flag3);
		mClassBellDropdown.SetDropdownInteractable(flag3);
		if (!flag3 && roomFocus is InputFieldEx owner)
		{
			GamepadTextEntry.CancelFor(owner);
		}
		if (!mRoomNameInput.isFocused || !flag3)
		{
			mRoomNameInput.SetTextWithoutNotify(instance.PendingRoomName ?? string.Empty);
		}
		mRoomPlayerList.Clear();
		foreach (Unit player in MonoSingletonT<UnitManager>.Instance.playerList)
		{
			if (player != null && player.isActived)
			{
				RoleData data = player.GetData<RoleData>();
				mRoomPlayerList.Add(new RoomPlayerInfo
				{
					PlayerName = SingletonT<LocalizationMgr>.Instance.GetPlayerDisplayName(player.UID, player.GetPlayerUnitName()),
					SteamID = (data?.NetData.SteamID ?? 0),
					PlayerUID = player.UID,
					IsHost = instance.IsRoomHostPlayer(player.UID),
					IsMuted = instance.IsPlayerVoiceMuted(player.UID),
					CanMute = instance.CanMuteRoomPlayer(player.UID),
					CanManage = instance.CanManageRoomPlayer(player.UID)
				});
			}
		}
		mRoomPlayerList.Sort(ComparePlayers);
		mRefreshingCapacity = true;
		try
		{
			mPlayerMaxCountSlider.SetValueWithoutNotify(instance.PendingPlayerLimit);
		}
		finally
		{
			mRefreshingCapacity = false;
		}
		if (!mPlayerMaxCountInput.isFocused || !flag3)
		{
			mPlayerMaxCountInput.SetTextWithoutNotify(instance.PendingPlayerLimit.ToString());
		}
		mRoomModeDropdown.SetValueWithoutNotify((!instance.PendingIsPrivate) ? 1 : 0);
		mRoomModeDropdown.RefreshShownValue();
		mRoomModeDropdown.RefreshLocalizedDropdownFont();
		RefreshClassBellDropdown();
		RefreshCurrentRuleSettingText();
		HideBtnDes();
		mPlayerRoomList.SetElementAmount(mRoomPlayerList.Count);
		RebuildNavigation();
		if (firstNavigationControl != FirstNavigationControl)
		{
			GetComponentInParent<UIRoomSettingView>()?.RefreshHeaderNavigation();
		}
		if (roomPlayerItem != null)
		{
			Selectable selectable = mRuleSettingBtn;
			foreach (RoomPlayerItem mBoundPlayerItem in mBoundPlayerItems)
			{
				if (!(mBoundPlayerItem == null) && mBoundPlayerItem.PlayerUID == num)
				{
					Button button = (flag2 ? mBoundPlayerItem.AddFriendButton : (flag ? mBoundPlayerItem.KickButton : mBoundPlayerItem.MuteButton));
					if (CanNavigate(button))
					{
						selectable = button;
						break;
					}
				}
			}
			if (selectable != roomFocus)
			{
				SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.RoomSetting, selectable.gameObject);
			}
			else if (EventSystem.current?.currentSelectedGameObject == selectable.gameObject)
			{
				selectable.GetComponent<RoomSettingButtonHint>()?.Show();
			}
		}
		else if (roomFocus != null && !CanNavigate(roomFocus))
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.RoomSetting, FirstNavigationControl.gameObject);
		}
	}

	private Selectable GetRoomFocus()
	{
		if (InputManager.currentControllerType != ControllerType.Joystick)
		{
			return null;
		}
		UIManager instance = SingletonT<UIManager>.Instance;
		UIWindow topInputWindow = instance.GetTopInputWindow();
		GameObject gameObject = ((!(topInputWindow != null) || topInputWindow.m_WindowType != EUIWindowType.RoomSetting) ? instance.GetSavedSelection(EUIWindowType.RoomSetting) : (GamepadTextEntry.ActiveField?.gameObject ?? EventSystem.current?.currentSelectedGameObject));
		if (gameObject == null || !gameObject.transform.IsChildOf(base.transform))
		{
			return null;
		}
		if (gameObject.transform.IsChildOf(mRoomModeDropdown.transform))
		{
			return mRoomModeDropdown;
		}
		if (gameObject.transform.IsChildOf(mClassBellDropdown.transform))
		{
			return mClassBellDropdown;
		}
		return gameObject.GetComponent<Selectable>();
	}

	private static bool CanNavigate(Selectable control)
	{
		if (control != null && control.isActiveAndEnabled && control.interactable)
		{
			return control.navigation.mode != Navigation.Mode.None;
		}
		return false;
	}

	private void RebuildNavigation()
	{
		SortedDictionary<float, List<Selectable>> sortedDictionary = new SortedDictionary<float, List<Selectable>>();
		foreach (RoomPlayerItem mBoundPlayerItem in mBoundPlayerItems)
		{
			if (!(mBoundPlayerItem == null) && (CanNavigate(mBoundPlayerItem.AddFriendButton) || CanNavigate(mBoundPlayerItem.MuteButton) || CanNavigate(mBoundPlayerItem.KickButton)))
			{
				float key = 0f - ((RectTransform)mBoundPlayerItem.transform).anchoredPosition.y;
				if (!sortedDictionary.TryGetValue(key, out var value))
				{
					sortedDictionary.Add(key, value = new List<Selectable>());
				}
				if (CanNavigate(mBoundPlayerItem.AddFriendButton))
				{
					value.Add(mBoundPlayerItem.AddFriendButton);
				}
				if (CanNavigate(mBoundPlayerItem.MuteButton))
				{
					value.Add(mBoundPlayerItem.MuteButton);
				}
				if (CanNavigate(mBoundPlayerItem.KickButton))
				{
					value.Add(mBoundPlayerItem.KickButton);
				}
			}
		}
		List<List<Selectable>> rows = new List<List<Selectable>>(sortedDictionary.Values);
		foreach (List<Selectable> item in rows)
		{
			item.Sort((Selectable a, Selectable b) => PositionX(a).CompareTo(PositionX(b)));
		}
		Selectable selectable = (CanNavigate(mPlayerMaxCountSlider) ? mPlayerMaxCountSlider : null);
		Selectable selectable2 = (CanNavigate(mRoomModeDropdown) ? mRoomModeDropdown : null);
		Selectable selectable3 = (CanNavigate(mPlayerMaxCountInput) ? mPlayerMaxCountInput : null);
		Selectable selectable4 = selectable ?? selectable2 ?? selectable3;
		Selectable bell = (CanNavigate(mClassBellDropdown) ? mClassBellDropdown : null);
		Selectable up = (CanNavigate(mRoomNameInput) ? mRoomNameInput : mHeader);
		mNavigation.Set(mRoomNameInput, mHeader, mRuleSettingBtn);
		mNavigation.Set(mRuleSettingBtn, up, (rows.Count > 0) ? Nearest(rows[0], mRuleSettingBtn) : selectable4, null, bell);
		if (bell != null)
		{
			mNavigation.Set(bell, up, (rows.Count > 0) ? Nearest(rows[0], bell) : (selectable2 ?? selectable4), mRuleSettingBtn);
		}
		for (int num = 0; num < rows.Count; num++)
		{
			List<Selectable> list = rows[num];
			for (int num2 = 0; num2 < list.Count; num2++)
			{
				Selectable selectable5 = list[num2];
				mNavigation.Set(selectable5, (num > 0) ? Nearest(rows[num - 1], selectable5) : NearestSetting(selectable5), (num + 1 < rows.Count) ? Nearest(rows[num + 1], selectable5) : selectable4, (num2 > 0) ? list[num2 - 1] : NearestSetting(selectable5), (num2 + 1 < list.Count) ? list[num2 + 1] : selectable4);
			}
		}
		if (selectable != null)
		{
			mNavigation.Set(selectable, Above(selectable), selectable2 ?? selectable3);
		}
		if (selectable3 != null)
		{
			mNavigation.Set(selectable3, Above(selectable3), selectable2, selectable, selectable2);
		}
		if (selectable2 != null)
		{
			mNavigation.Set(selectable2, selectable ?? Above(selectable2), null, selectable3 ?? selectable);
		}
		Selectable Above(Selectable from)
		{
			if (rows.Count <= 0)
			{
				return NearestSetting(from);
			}
			return Nearest(rows[rows.Count - 1], from);
		}
		Selectable Nearest(List<Selectable> row, Selectable from)
		{
			Selectable selectable6 = row[0];
			float num3 = PositionX(from);
			foreach (Selectable item2 in row)
			{
				if (Mathf.Abs(PositionX(item2) - num3) < Mathf.Abs(PositionX(selectable6) - num3))
				{
					selectable6 = item2;
				}
			}
			return selectable6;
		}
		Selectable NearestSetting(Selectable from)
		{
			if (!(bell != null) || !(Mathf.Abs(PositionX(bell) - PositionX(from)) < Mathf.Abs(PositionX(mRuleSettingBtn) - PositionX(from))))
			{
				return mRuleSettingBtn;
			}
			return bell;
		}
		float PositionX(Selectable control)
		{
			return base.transform.InverseTransformPoint(control.transform.position).x;
		}
	}

	private void RefreshCurrentRuleSettingText()
	{
		if (!(mRuleCurSettingTxt == null))
		{
			string key = ((SingletonT<RoomRuleDataManager>.Instance.CurrentTab == ERoomRuleTab.Custom) ? "UI_RoomSettting_P_Rule_Custom" : "UI_RoomSettting_P_Rule_Default");
			mRuleCurSettingTxt.SetText(SingletonT<LocalizationMgr>.Instance.GetText(key));
		}
	}

	private void OnRuleSettingBtnClick()
	{
		RuleSettingRequested?.Invoke();
	}

	private static int ComparePlayers(RoomPlayerInfo left, RoomPlayerInfo right)
	{
		ulong localPlayerUID = MonoSingletonT<UnitManager>.Instance.localPlayerUID;
		if (left.PlayerUID == localPlayerUID)
		{
			if (right.PlayerUID != localPlayerUID)
			{
				return -1;
			}
			return 0;
		}
		if (right.PlayerUID != localPlayerUID)
		{
			return left.PlayerUID.CompareTo(right.PlayerUID);
		}
		return 1;
	}

	public void UnInitPanel()
	{
		if (mInitialized)
		{
			mInitialized = false;
			mSettingsSubmissionVersion++;
			mRoomNameInput.onEndEdit.RemoveListener(OnChangeRoomName);
			mPlayerMaxCountInput.onEndEdit.RemoveListener(OnChangePlayerMaxCount);
			mPlayerMaxCountSlider.onValueChanged.RemoveListener(OnChangePlayerMaxCountSlider);
			mRoomModeDropdown.onValueChanged.RemoveListener(OnChangeRoomMode);
			mClassBellDropdown.onValueChanged.RemoveListener(OnChangeClassBellPermission);
			SingletonT<RoomRuleDataManager>.Instance.RuleValuesChanged -= MarkDirty;
			MsgCenter.UnRegister(1002, this);
			if (mRuleSettingBtn != null)
			{
				mRuleSettingBtn.RemoveCallback(OnRuleSettingBtnClick);
			}
			if (MonoSingletonT<RoomManager>.IsSingletonActive())
			{
				MonoSingletonT<RoomManager>.Instance.RoomSettingsChanged -= MarkDirty;
			}
			if (MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				MonoSingletonT<UnitManager>.Instance.PlayerListChanged -= MarkDirty;
			}
			mPendingKickConnection = null;
			mRoomPlayerList.Clear();
			mPlayerRoomList.SetElementAmount(0);
			mPlayerRoomList.ClearData();
			mBoundPlayerItems.Clear();
			mVoiceActivities.Clear();
			mVoiceLevels.Clear();
			HideBtnDes();
			base.gameObject.SetActive(value: false);
		}
	}

	private object OnBindRoomPlayerItem(GameObject itemObject)
	{
		itemObject.GetComponent<CircleUIListItem>().UseSetActiveForDisplay = true;
		RoomPlayerItem component = itemObject.GetComponent<RoomPlayerItem>();
		mBoundPlayerItems.Add(component);
		return component;
	}

	private void OnRoomPlayerItemUpdate(CircleUIListItem item)
	{
		if (!(item == null) && item.Index >= 0 && item.Index < mRoomPlayerList.Count && item.gameObjectBindScript is RoomPlayerItem roomPlayerItem)
		{
			mBoundPlayerItems.Add(roomPlayerItem);
			roomPlayerItem.SetData(mRoomPlayerList[item.Index], OnMuseBtnClick, OnKickPlayerBtnClick, ShowBtnDes, HideBtnDes);
		}
	}

	private void OnKickPlayerBtnClick(RoomPlayerInfo info)
	{
		if (SingletonT<RoomRuleDataManager>.Instance.CanSetInHost() && MonoSingletonT<RoomManager>.Instance.CanManageRoomPlayer(info.PlayerUID))
		{
			mPendingKickConnection = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(info.PlayerUID);
			GameUtility.ShowCommonConfirmPop(SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_KickPeople_Content"), SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_KickPeople_Sure1"), SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_KickPeople_Sure2"), OnSureKickCallBack, OnCancelKick);
		}
	}

	private void OnSureKickCallBack()
	{
		NetworkConnectionToClient networkConnectionToClient = mPendingKickConnection;
		mPendingKickConnection = null;
		if (mInitialized && networkConnectionToClient != null && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(networkConnectionToClient);
			if (MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(playerUIDByConnection) == networkConnectionToClient)
			{
				MonoSingletonT<RoomManager>.Instance.KickRoomPlayer(playerUIDByConnection);
			}
		}
	}

	private void OnCancelKick()
	{
		mPendingKickConnection = null;
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.CommonPopup);
	}

	private void OnMuseBtnClick(RoomPlayerInfo info)
	{
		if (info.CanMute)
		{
			MonoSingletonT<RoomManager>.Instance.TogglePlayerVoiceMute(info.PlayerUID);
		}
	}

	private void OnChangePlayerMaxCountSlider(float count)
	{
		if (mInitialized && !mRefreshingCapacity)
		{
			if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInHost())
			{
				RestorePendingRoomSettingsControls();
				return;
			}
			if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
			{
				RestorePendingRoomSettingsControls();
				return;
			}
			int value = Mathf.RoundToInt(count);
			mPlayerMaxCountInput.SetTextWithoutNotify(value.ToString());
			SubmitSettingsAsync(null, value).Forget();
		}
	}

	private void OnChangePlayerMaxCount(string content)
	{
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInHost())
		{
			RestorePendingRoomSettingsControls();
			return;
		}
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
		{
			RestorePendingRoomSettingsControls();
			return;
		}
		if (!int.TryParse(content, out var result))
		{
			MarkDirty();
			return;
		}
		result = Mathf.Clamp(result, (int)mPlayerMaxCountSlider.minValue, (int)mPlayerMaxCountSlider.maxValue);
		mPlayerMaxCountSlider.SetValueWithoutNotify(result);
		SubmitSettingsAsync(null, result).Forget();
	}

	private void OnChangeRoomName(string content)
	{
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInHost())
		{
			RestorePendingRoomSettingsControls();
		}
		else if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
		{
			RestorePendingRoomSettingsControls();
		}
		else if (string.IsNullOrWhiteSpace(content))
		{
			RestorePendingRoomSettingsControls();
		}
		else
		{
			SubmitSettingsAsync(content.Trim()).Forget();
		}
	}

	private void OnChangeRoomMode(int index)
	{
		mRoomModeDropdown.RefreshLocalizedDropdownFont();
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInHost())
		{
			RestorePendingRoomSettingsControls();
			return;
		}
		if (!SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
		{
			RestorePendingRoomSettingsControls();
			return;
		}
		bool? isPrivate = index == 0;
		SubmitSettingsAsync(null, null, isPrivate).Forget();
	}

	private void OnChangeClassBellPermission(int index)
	{
		if (mInitialized)
		{
			if ((index == 0 || index == 1) && SingletonT<RoomRuleDataManager>.Instance.CanSetInHost() && SingletonT<RoomRuleDataManager>.Instance.CanSetInClassState())
			{
				MonoSingletonT<RoomManager>.Instance.TrySetClassBellHostOnly(index == 1);
			}
			RefreshClassBellDropdown();
		}
	}

	private void RefreshClassBellDropdown()
	{
		mClassBellDropdown.SetValueWithoutNotify(MonoSingletonT<RoomManager>.Instance.ClassBellHostOnly ? 1 : 0);
		mClassBellDropdown.RefreshShownValue();
		mClassBellDropdown.RefreshLocalizedDropdownFont();
	}

	private void RestorePendingRoomSettingsControls()
	{
		RoomManager instance = MonoSingletonT<RoomManager>.Instance;
		mRefreshingCapacity = true;
		try
		{
			mRoomNameInput.SetTextWithoutNotify(instance.PendingRoomName ?? string.Empty);
			mPlayerMaxCountSlider.SetValueWithoutNotify(instance.PendingPlayerLimit);
			mPlayerMaxCountInput.SetTextWithoutNotify(instance.PendingPlayerLimit.ToString());
			mRoomModeDropdown.SetValueWithoutNotify((!instance.PendingIsPrivate) ? 1 : 0);
			mRoomModeDropdown.RefreshShownValue();
			mRoomModeDropdown.RefreshLocalizedDropdownFont();
		}
		finally
		{
			mRefreshingCapacity = false;
		}
	}

	private async UniTask SubmitSettingsAsync(string roomName = null, int? limit = null, bool? isPrivate = null)
	{
		if (!mInitialized || !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		RoomManager manager = MonoSingletonT<RoomManager>.Instance;
		int session = manager.SettingsSession;
		int submissionVersion = ++mSettingsSubmissionVersion;
		(bool, Exception) tuple = await manager.SubmitRoomSettingsAsync(roomName, limit, isPrivate);
		if (!(this == null) && mInitialized && submissionVersion == mSettingsSubmissionVersion && session == manager.SettingsSession && MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MarkDirty();
			if (!tuple.Item1)
			{
				DebugUtil.LogE("更新房间设置失败");
				MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(EdgegapPopupText.Format(EdgegapPopupText.SettingsKey(tuple.Item2), tuple.Item2), null, 3f);
			}
		}
	}

	private void ShowBtnDes(string descriptionKey, RectTransform button)
	{
		if (!(mBtnDesRoot == null) && !(button == null))
		{
			mBtnDesRoot.SafeSetActive(isActive: true);
			mBtnDesRoot.transform.position = button.TransformPoint(new Vector3(button.rect.xMax, 0f) + mOffsetPos);
			CanvasGroup canvasGroup = mBtnDesRoot.GetComponent<CanvasGroup>();
			if (canvasGroup == null)
			{
				canvasGroup = mBtnDesRoot.AddComponent<CanvasGroup>();
			}
			canvasGroup.blocksRaycasts = false;
			mBtnDesTxt.SetText(SingletonT<LocalizationMgr>.Instance.GetText(descriptionKey));
			mBtnDesTxt.resizeTextMaxSize = mBtnDesTxt.fontSize;
			mBtnDesTxt.resizeTextForBestFit = true;
			mBtnDesTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
			mBtnDesTxt.verticalOverflow = VerticalWrapMode.Truncate;
		}
	}

	private void HideBtnDes()
	{
		mBtnDesRoot.SafeSetActive(isActive: false);
	}

	private void OnDestroy()
	{
		UnInitPanel();
	}
}
