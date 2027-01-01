using Steamworks;
using UnityEngine;
using UnityEngine.UI;

public sealed class UIGiftListView : UIWindow
{
	[SerializeField]
	private Button closeButton;

	[SerializeField]
	[Tooltip("打开游戏的 Steam 商店页面，供玩家添加至愿望单")]
	private Button mWYDBtn;

	private UIWindow loginWindow;

	private bool loginWasInteractable;

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.GiftList;
		base.m_CanvasOrder = ECanvasOrderType.PopUp;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		closeButton.AddCallback(CloseWindow);
		mWYDBtn.AddCallback(OnWYDBtnClick);
		loginWindow = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Login);
		if (loginWindow != null)
		{
			loginWasInteractable = loginWindow.canvasGroup.interactable;
			loginWindow.canvasGroup.interactable = false;
		}
	}

	protected override void OnPassive()
	{
		closeButton.RemoveCallback(CloseWindow);
		mWYDBtn.RemoveCallback(OnWYDBtnClick);
		if (loginWindow != null)
		{
			loginWindow.canvasGroup.interactable = loginWasInteractable;
			loginWindow = null;
		}
		base.OnPassive();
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
}
