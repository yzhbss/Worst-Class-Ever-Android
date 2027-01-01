using System;
using Steamworks;
using UnityEngine;
using UnityEngine.UI;

public class UIFinishPlayerCellItem : UILableCtrl
{
	public Text scoreText;

	private ulong avatarSteamID;

	private int avatarImageHandle;

	private Callback<AvatarImageLoaded_t> avatarLoaded;

	private Callback<PersonaStateChange_t> userInfoLoaded;

	private Texture2D avatarTexture;

	private Sprite avatarSprite;

	private Sprite defaultIcon;

	private Image.Type defaultIconType;

	private bool defaultPreserveAspect;

	private bool hasDefaultIcon;

	public void SetSteamAvatar(ulong steamID)
	{
		ClearSteamAvatar();
		if (!(m_Icon == null) && steamID != 0L && SteamManager.Initialized)
		{
			avatarSteamID = steamID;
			avatarLoaded = Callback<AvatarImageLoaded_t>.Create(OnAvatarLoaded);
			userInfoLoaded = Callback<PersonaStateChange_t>.Create(OnUserInfoLoaded);
			SteamFriends.RequestUserInformation(new CSteamID(steamID), bRequireNameOnly: false);
			TryShowSteamAvatar();
		}
	}

	private void OnAvatarLoaded(AvatarImageLoaded_t result)
	{
		if (result.m_steamID.m_SteamID == avatarSteamID)
		{
			TryShowSteamAvatar();
		}
	}

	private void OnUserInfoLoaded(PersonaStateChange_t result)
	{
		if (result.m_ulSteamID == avatarSteamID)
		{
			TryShowSteamAvatar();
		}
	}

	private void TryShowSteamAvatar()
	{
		if (avatarSteamID == 0L || m_Icon == null || !SteamManager.Initialized)
		{
			return;
		}
		int largeFriendAvatar = SteamFriends.GetLargeFriendAvatar(new CSteamID(avatarSteamID));
		if (largeFriendAvatar <= 0 || largeFriendAvatar == avatarImageHandle || !SteamUtils.GetImageSize(largeFriendAvatar, out var pnWidth, out var pnHeight) || pnWidth == 0 || pnHeight == 0)
		{
			return;
		}
		byte[] array = new byte[checked((int)(pnWidth * pnHeight * 4))];
		if (SteamUtils.GetImageRGBA(largeFriendAvatar, array, array.Length))
		{
			int num = checked((int)pnWidth * 4);
			int num2 = (int)pnHeight;
			byte[] array2 = new byte[num];
			for (int i = 0; i < num2 / 2; i++)
			{
				int num3 = i * num;
				int num4 = (num2 - 1 - i) * num;
				Buffer.BlockCopy(array, num3, array2, 0, num);
				Buffer.BlockCopy(array, num4, array, num3, num);
				Buffer.BlockCopy(array2, 0, array, num4, num);
			}
			ReleaseAvatarImage();
			avatarTexture = new Texture2D((int)pnWidth, (int)pnHeight, TextureFormat.RGBA32, mipChain: false);
			avatarTexture.LoadRawTextureData(array);
			avatarTexture.Apply(updateMipmaps: false, makeNoLongerReadable: true);
			avatarSprite = Sprite.Create(avatarTexture, new Rect(0f, 0f, pnWidth, pnHeight), new Vector2(0.5f, 0.5f));
			avatarImageHandle = largeFriendAvatar;
			m_Icon.type = Image.Type.Simple;
			m_Icon.preserveAspect = true;
			SetIcon(avatarSprite);
			ShowIcon(show: true);
		}
	}

	public void ClearSteamAvatar()
	{
		avatarSteamID = 0uL;
		avatarLoaded?.Dispose();
		avatarLoaded = null;
		userInfoLoaded?.Dispose();
		userInfoLoaded = null;
		if (m_Icon != null)
		{
			if (!hasDefaultIcon)
			{
				defaultIcon = m_Icon.sprite;
				defaultIconType = m_Icon.type;
				defaultPreserveAspect = m_Icon.preserveAspect;
				hasDefaultIcon = true;
			}
			SetIcon(defaultIcon);
			m_Icon.type = defaultIconType;
			m_Icon.preserveAspect = defaultPreserveAspect;
		}
		ReleaseAvatarImage();
	}

	private void ReleaseAvatarImage()
	{
		if (avatarSprite != null)
		{
			UnityEngine.Object.Destroy(avatarSprite);
		}
		if (avatarTexture != null)
		{
			UnityEngine.Object.Destroy(avatarTexture);
		}
		avatarSprite = null;
		avatarTexture = null;
		avatarImageHandle = 0;
	}

	private void OnDisable()
	{
		ClearSteamAvatar();
	}

	private void OnDestroy()
	{
		ClearSteamAvatar();
	}

	public void SetScore(float score, bool isTeacher)
	{
		scoreText.SetLocalizedContent(isTeacher ? string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_ClassFinish_CatchScore"), score) : ("+" + ClassroomManager.FormatScoreForDisplay(score)));
	}
}
