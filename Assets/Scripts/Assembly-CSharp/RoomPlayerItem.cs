using System;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.Linq;
using Cysharp.Threading.Tasks.Triggers;
using Steamworks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class RoomPlayerItem : MonoBehaviour
{
	[SerializeField]
	[Tooltip("Steam 玩家头像，未获取到时保留默认图。")]
	private Image mPlayerHeadImg;

	[SerializeField]
	[Tooltip("玩家显示名称。")]
	private Text mPlayerNameTxt;

	[SerializeField]
	[Tooltip("头像左侧的语音音量填充，从底部随实际音量升降。")]
	private RectTransform mVoiceLevelFill;

	[SerializeField]
	private Color mVoiceActiveColor = new Color(0.231f, 1f, 0.239f, 1f);

	[SerializeField]
	private Color mVoiceMutedColor = new Color(1f, 0.28f, 0.26f, 1f);

	private float mDisplayedVoiceLevel;

	private Image mVoiceLevelImage;

	private Image mVoiceTrackImage;

	[SerializeField]
	[Tooltip("通过 Steam 添加该玩家为好友。")]
	private Button mAddFriendBtn;

	[SerializeField]
	[Tooltip("切换本地是否收听该玩家的按钮。")]
	private Button mMuseBtn;

	[SerializeField]
	[Tooltip("房主踢出玩家的按钮。")]
	private Button mKickPlayerBtn;

	[SerializeField]
	private Image mMuseBtnImg;

	[SerializeField]
	private Sprite mChatSprite;

	[SerializeField]
	private Sprite mNoChatSprite;

	private RoomSettingPanel.RoomPlayerInfo mRoomPlayerInfo;

	private Action<RoomSettingPanel.RoomPlayerInfo> mMuseBtnCallback;

	private Action<RoomSettingPanel.RoomPlayerInfo> mKickPlayerBtnCallback;

	private const string AddFriendHintKey = "UI_RoomSettting_P_AddFriendBtnDes";

	private RoomSettingButtonHint mFriendHint;

	private RoomSettingButtonHint mMuteHint;

	private RoomSettingButtonHint mKickHint;

	private Sprite mDefaultAvatar;

	private Image.Type mDefaultAvatarType;

	private bool mDefaultPreserveAspect;

	private ulong mAvatarSteamID;

	private PointerEventData mFriendPress;

	private int mAvatarImageHandle;

	private Callback<AvatarImageLoaded_t> mAvatarLoaded;

	private Callback<PersonaStateChange_t> mUserInfoLoaded;

	private Texture2D mAvatarTexture;

	private Sprite mAvatarSprite;

	public ulong PlayerUID => mRoomPlayerInfo.PlayerUID;

	internal Button AddFriendButton => mAddFriendBtn;

	internal Button MuteButton => mMuseBtn;

	internal Button KickButton => mKickPlayerBtn;

	internal void RefreshVoiceLevel(float level, float deltaTime, bool muted)
	{
		if (!(mVoiceLevelFill == null))
		{
			if (mVoiceLevelImage == null)
			{
				mVoiceLevelImage = mVoiceLevelFill.GetComponent<Image>();
			}
			if (mVoiceTrackImage == null)
			{
				mVoiceTrackImage = mVoiceLevelFill.parent.GetComponent<Image>();
			}
			Color color = (muted ? mVoiceMutedColor : mVoiceActiveColor);
			mVoiceLevelImage.color = color;
			color.a = 0.18f;
			mVoiceTrackImage.color = color;
			float num = Mathf.Clamp01(level);
			mDisplayedVoiceLevel = Mathf.MoveTowards(mDisplayedVoiceLevel, num, Mathf.Max(0f, deltaTime) * ((num > mDisplayedVoiceLevel) ? 8f : 4f));
			mVoiceLevelFill.anchorMax = new Vector2(1f, mDisplayedVoiceLevel);
		}
	}

	private void ResetVoiceLevel()
	{
		mDisplayedVoiceLevel = 0f;
		if (mVoiceLevelFill != null)
		{
			mVoiceLevelFill.anchorMax = new Vector2(1f, 0f);
		}
	}

	private void Awake()
	{
		((IUniTaskAsyncEnumerable<PointerEventData>)mAddFriendBtn.GetAsyncPointerDownTrigger()).Subscribe((Action<PointerEventData>)OnFriendPointerDown, base.destroyCancellationToken);
		mFriendHint = GetButtonHint(mAddFriendBtn);
		mMuteHint = GetButtonHint(mMuseBtn);
		mKickHint = GetButtonHint(mKickPlayerBtn);
		if (mPlayerHeadImg != null)
		{
			mDefaultAvatar = mPlayerHeadImg.sprite;
			mDefaultAvatarType = mPlayerHeadImg.type;
			mDefaultPreserveAspect = mPlayerHeadImg.preserveAspect;
		}
	}

	private static RoomSettingButtonHint GetButtonHint(Button button)
	{
		RoomSettingButtonHint component = button.GetComponent<RoomSettingButtonHint>();
		if (!(component != null))
		{
			return button.gameObject.AddComponent<RoomSettingButtonHint>();
		}
		return component;
	}

	private void OnEnable()
	{
		mAddFriendBtn.AddCallback(OnAddFriendBtnClick);
		mMuseBtn.AddCallback(OnMuseBtnClick);
		mKickPlayerBtn.AddCallback(OnKickPlayerBtnClick);
	}

	private void OnDisable()
	{
		CancelFriendPress();
		mAddFriendBtn.RemoveCallback(OnAddFriendBtnClick);
		ResetVoiceLevel();
		mMuseBtn.RemoveCallback(OnMuseBtnClick);
		mKickPlayerBtn.RemoveCallback(OnKickPlayerBtnClick);
		mFriendHint.SetCallbacks(null, null);
		mMuteHint.SetCallbacks(null, null);
		mKickHint.SetCallbacks(null, null);
		mMuseBtnCallback = null;
		mKickPlayerBtnCallback = null;
		ClearSteamAvatar();
	}

	public void SetData(RoomSettingPanel.RoomPlayerInfo roomPlayerInfo, Action<RoomSettingPanel.RoomPlayerInfo> museBtnCallback, Action<RoomSettingPanel.RoomPlayerInfo> kickPlayerBtnCallback, Action<string, RectTransform> showHint, Action hideHint)
	{
		mMuseBtnCallback = museBtnCallback;
		mKickPlayerBtnCallback = kickPlayerBtnCallback;
		if (mRoomPlayerInfo.PlayerUID != roomPlayerInfo.PlayerUID)
		{
			ResetVoiceLevel();
		}
		if (mRoomPlayerInfo.PlayerUID != roomPlayerInfo.PlayerUID || mRoomPlayerInfo.SteamID != roomPlayerInfo.SteamID)
		{
			CancelFriendPress();
		}
		mRoomPlayerInfo = roomPlayerInfo;
		mPlayerNameTxt.SetText(roomPlayerInfo.IsHost ? string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_People_Name_Host"), roomPlayerInfo.PlayerName) : roomPlayerInfo.PlayerName);
		mPlayerNameTxt.resizeTextForBestFit = true;
		mPlayerNameTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
		mPlayerNameTxt.verticalOverflow = VerticalWrapMode.Truncate;
		string friendKey = GetFriendHintKey(new CSteamID(roomPlayerInfo.SteamID));
		mAddFriendBtn.interactable = friendKey == "UI_RoomSettting_P_AddFriendBtnDes";
		mMuseBtn.interactable = roomPlayerInfo.CanMute;
		mKickPlayerBtn.interactable = roomPlayerInfo.CanManage;
		mMuseBtnImg.sprite = (roomPlayerInfo.IsMuted ? mNoChatSprite : mChatSprite);
		string muteKey = (roomPlayerInfo.IsMuted ? "UI_RoomSettting_P_HaveMuseBtnDes" : "UI_RoomSettting_P_MuseBtnDes");
		mFriendHint.SetCallbacks((RectTransform button) =>
		{
			showHint?.Invoke(friendKey, button);
		}, hideHint);
		mMuteHint.SetCallbacks((RectTransform button) =>
		{
			showHint?.Invoke(muteKey, button);
		}, hideHint);
		mKickHint.SetCallbacks((RectTransform button) =>
		{
			showHint?.Invoke("UI_RoomSettting_P_KickBtnDes", button);
		}, hideHint);
		SetSteamAvatar(roomPlayerInfo.SteamID);
	}

	private void OnKickPlayerBtnClick()
	{
		if (mRoomPlayerInfo.CanManage)
		{
			mKickPlayerBtnCallback?.Invoke(mRoomPlayerInfo);
		}
	}

	private void OnMuseBtnClick()
	{
		if (mRoomPlayerInfo.CanMute)
		{
			mMuseBtnCallback?.Invoke(mRoomPlayerInfo);
		}
	}

	private void OnFriendPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			mFriendPress = eventData;
		}
	}

	private void CancelFriendPress()
	{
		if (mFriendPress != null && mFriendPress.pointerPress == mAddFriendBtn.gameObject)
		{
			mFriendPress.eligibleForClick = false;
		}
		mFriendPress = null;
	}

	private string GetFriendHintKey(CSteamID target)
	{
		if (mRoomPlayerInfo.PlayerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			return "UI_RoomSettting_P_AddFriendSelf";
		}
		if (!target.IsValid() || target.GetEAccountType() != EAccountType.k_EAccountTypeIndividual)
		{
			return "UI_RoomSettting_P_AddFriendUnavailable";
		}
		if (!SteamManager.Initialized || !(target == SteamUser.GetSteamID()))
		{
			return "UI_RoomSettting_P_AddFriendBtnDes";
		}
		return "UI_RoomSettting_P_AddFriendSelf";
	}

	private void OnAddFriendBtnClick()
	{
		CSteamID cSteamID = new CSteamID(mRoomPlayerInfo.SteamID);
		if (!(GetFriendHintKey(cSteamID) != "UI_RoomSettting_P_AddFriendBtnDes"))
		{
			if (SteamManager.Initialized && SteamUtils.IsOverlayEnabled())
			{
				SteamFriends.ActivateGameOverlayToUser("friendadd", cSteamID);
				return;
			}
			string text = SingletonT<LocalizationMgr>.Instance.GetText("UI_RoomSettting_P_SteamOverlayUnavailable");
			MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(text, null, 3f);
		}
	}

	private void SetSteamAvatar(ulong steamID)
	{
		if (steamID != mAvatarSteamID)
		{
			ClearSteamAvatar();
			if (steamID != 0L && !(mPlayerHeadImg == null) && SteamManager.Initialized)
			{
				mAvatarSteamID = steamID;
				mAvatarLoaded = Callback<AvatarImageLoaded_t>.Create(OnAvatarLoaded);
				mUserInfoLoaded = Callback<PersonaStateChange_t>.Create(OnUserInfoLoaded);
				SteamFriends.RequestUserInformation(new CSteamID(steamID), bRequireNameOnly: false);
				TryShowSteamAvatar();
			}
		}
	}

	private void OnAvatarLoaded(AvatarImageLoaded_t result)
	{
		if (result.m_steamID.m_SteamID == mAvatarSteamID)
		{
			TryShowSteamAvatar();
		}
	}

	private void OnUserInfoLoaded(PersonaStateChange_t result)
	{
		if (result.m_ulSteamID == mAvatarSteamID)
		{
			TryShowSteamAvatar();
		}
	}

	private void TryShowSteamAvatar()
	{
		if (mAvatarSteamID == 0L || !SteamManager.Initialized || mPlayerHeadImg == null)
		{
			return;
		}
		int largeFriendAvatar = SteamFriends.GetLargeFriendAvatar(new CSteamID(mAvatarSteamID));
		if (largeFriendAvatar <= 0 || largeFriendAvatar == mAvatarImageHandle || !SteamUtils.GetImageSize(largeFriendAvatar, out var pnWidth, out var pnHeight) || pnWidth == 0 || pnHeight == 0)
		{
			return;
		}
		byte[] array = new byte[checked((int)(pnWidth * pnHeight * 4))];
		if (SteamUtils.GetImageRGBA(largeFriendAvatar, array, array.Length))
		{
			int num = checked((int)pnWidth * 4);
			byte[] array2 = new byte[num];
			for (int i = 0; i < (int)pnHeight / 2; i++)
			{
				int num2 = i * num;
				int num3 = ((int)(pnHeight - 1) - i) * num;
				Buffer.BlockCopy(array, num2, array2, 0, num);
				Buffer.BlockCopy(array, num3, array, num2, num);
				Buffer.BlockCopy(array2, 0, array, num3, num);
			}
			ReleaseAvatarImage();
			mAvatarTexture = new Texture2D((int)pnWidth, (int)pnHeight, TextureFormat.RGBA32, mipChain: false);
			mAvatarTexture.LoadRawTextureData(array);
			mAvatarTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			mAvatarSprite = Sprite.Create(mAvatarTexture, new Rect(0f, 0f, pnWidth, pnHeight), new Vector2(0.5f, 0.5f));
			mAvatarImageHandle = largeFriendAvatar;
			mPlayerHeadImg.sprite = mAvatarSprite;
			mPlayerHeadImg.type = Image.Type.Simple;
			mPlayerHeadImg.preserveAspect = true;
		}
	}

	private void ClearSteamAvatar()
	{
		mAvatarSteamID = 0uL;
		mAvatarLoaded?.Dispose();
		mAvatarLoaded = null;
		mUserInfoLoaded?.Dispose();
		mUserInfoLoaded = null;
		if (mPlayerHeadImg != null)
		{
			mPlayerHeadImg.sprite = mDefaultAvatar;
			mPlayerHeadImg.type = mDefaultAvatarType;
			mPlayerHeadImg.preserveAspect = mDefaultPreserveAspect;
		}
		ReleaseAvatarImage();
	}

	private void ReleaseAvatarImage()
	{
		if (mAvatarSprite != null)
		{
			UnityEngine.Object.Destroy(mAvatarSprite);
		}
		if (mAvatarTexture != null)
		{
			UnityEngine.Object.Destroy(mAvatarTexture);
		}
		mAvatarSprite = null;
		mAvatarTexture = null;
		mAvatarImageHandle = 0;
	}

	private void OnDestroy()
	{
		ClearSteamAvatar();
	}
}
