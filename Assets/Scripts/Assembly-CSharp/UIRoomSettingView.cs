using System;
using System.Threading;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIRoomSettingView : UIWindow
{
	[SerializeField]
	[Tooltip("房间设置页签。")]
	private ToggleEx mRoomTog;

	[SerializeField]
	[Tooltip("规则页签。")]
	private ToggleEx mRuleTog;

	[SerializeField]
	[Tooltip("关闭房间设置窗口。")]
	private Button mCloseBtn;

	[SerializeField]
	[Tooltip("房间设置面板。")]
	private RoomSettingPanel mRoomSettingPanel;

	[SerializeField]
	[Tooltip("规则展示和本地编辑面板。")]
	private RoomRulePanel mRoomRulePanel;

	private CancellationTokenSource mClosePromptLoad;

	private UICommonPopupView mClosePrompt;

	private bool mCloseAfterPrompt;

	private readonly GeneratedNavigation mHeaderNavigation = new GeneratedNavigation();

	private Selectable FirstContentControl
	{
		get
		{
			if (!mRoomSettingPanel.gameObject.activeSelf)
			{
				return mRoomRulePanel.FirstRule;
			}
			return mRoomSettingPanel.FirstNavigationControl;
		}
	}

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.RoomSetting;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
		mRoomSettingPanel.SetNavigationHeader(mRoomTog);
		mRoomRulePanel.SetHintTemplate(mRoomSettingPanel.HintTemplate);
		mRoomRulePanel.InitData();
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		mRoomSettingPanel?.InitPanel();
		mRoomRulePanel?.InitPanel();
		RemoveEvent();
		if (mRoomTog != null)
		{
			mRoomTog.isOn = true;
		}
		if (mRuleTog != null)
		{
			mRuleTog.isOn = false;
			mRuleTog.interactable = mRoomRulePanel != null;
		}
		AddEvent();
		ShowRoomPanel(showRoom: true, moveFocus: false);
	}

	protected override void OnPassive()
	{
		mClosePromptLoad?.Cancel();
		mClosePromptLoad = null;
		mCloseAfterPrompt = false;
		if (mClosePrompt != null)
		{
			UICommonPopupView uICommonPopupView = mClosePrompt;
			mClosePrompt = null;
			uICommonPopupView.Closed -= OnClosePromptClosed;
			uICommonPopupView.CloseWindow();
		}
		canvasGroup.interactable = true;
		base.OnPassive();
		RemoveEvent();
		mRoomSettingPanel?.UnInitPanel();
		mRoomRulePanel?.UnInitPanel();
	}

	private void AddEvent()
	{
		MsgCenter.Register<eCmdType, eClickType, float>(100, OnTabShortcut);
		if (mRoomTog != null)
		{
			mRoomTog.AddCallback(OnRoomTogClick);
		}
		if (mRuleTog != null)
		{
			mRuleTog.AddCallback(OnRuleTogClick);
		}
		if (mRoomSettingPanel != null)
		{
			mRoomSettingPanel.RuleSettingRequested += OnRoomRuleSettingRequested;
		}
		if (mCloseBtn != null)
		{
			mCloseBtn.AddCallback(OnCloseBtnClick);
		}
	}

	private void RemoveEvent()
	{
		MsgCenter.UnRegister(100, this);
		if (mRoomTog != null)
		{
			mRoomTog.RemoveCallback(OnRoomTogClick);
		}
		if (mRuleTog != null)
		{
			mRuleTog.RemoveCallback(OnRuleTogClick);
		}
		if (mRoomSettingPanel != null)
		{
			mRoomSettingPanel.RuleSettingRequested -= OnRoomRuleSettingRequested;
		}
		if (mCloseBtn != null)
		{
			mCloseBtn.RemoveCallback(OnCloseBtnClick);
		}
	}

	private void OnRoomTogClick(bool isOn)
	{
		if (isOn)
		{
			ShowRoomPanel(showRoom: true);
		}
	}

	private void OnRuleTogClick(bool isOn)
	{
		if (isOn)
		{
			ShowRoomPanel(showRoom: false);
		}
	}

	private void OnRoomRuleSettingRequested()
	{
		if (!mRoomRulePanel.HasUnsavedChanges)
		{
			mRoomRulePanel.SelectSavedOrDraftTab();
		}
		ShowRoomPanel(showRoom: false);
	}

	private void OnTabShortcut(eCmdType command, eClickType click, float holdTime)
	{
		if ((command != eCmdType.UITabLeft && command != eCmdType.UITabRight) || click != eClickType.Click || InputManager.currentControllerType != ControllerType.Joystick || !canvasGroup.interactable || SingletonT<UIManager>.Instance.GetTopInputWindow() != this || mRoomRulePanel.IsPresetListOpen)
		{
			return;
		}
		bool flag = command == eCmdType.UITabLeft;
		if (mRoomSettingPanel.gameObject.activeSelf == flag || GamepadTextEntry.RestoreSelection())
		{
			return;
		}
		GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
		if (gameObject != null)
		{
			Dropdown componentInParent = gameObject.GetComponentInParent<Dropdown>();
			if (componentInParent != null && componentInParent.transform.Find("Dropdown List") != null)
			{
				return;
			}
			InputField component = gameObject.GetComponent<InputField>();
			if ((object)component != null && component.isFocused)
			{
				return;
			}
		}
		ShowRoomPanel(flag);
	}

	public override GameObject FindDefaultSelectable()
	{
		Selectable firstContentControl = FirstContentControl;
		if (InputManager.currentControllerType == ControllerType.Joystick && firstContentControl != null && firstContentControl.isActiveAndEnabled && firstContentControl.IsInteractable())
		{
			return firstContentControl.gameObject;
		}
		return base.FindDefaultSelectable();
	}

	internal void RefreshHeaderNavigation()
	{
		Selectable firstContentControl = FirstContentControl;
		mHeaderNavigation.Set(mRoomTog, null, firstContentControl, null, mRuleTog);
		mHeaderNavigation.Set(mRuleTog, null, firstContentControl, mRoomTog, mCloseBtn);
		mHeaderNavigation.Set(mCloseBtn, null, firstContentControl, mRuleTog);
	}

	private void ShowRoomPanel(bool showRoom, bool moveFocus = true)
	{
		mRoomTog.SetIsOnWithoutNotify(showRoom);
		mRuleTog.SetIsOnWithoutNotify(!showRoom);
		mRoomTog.RefreshDisplay();
		mRuleTog.RefreshDisplay();
		if (showRoom)
		{
			mRoomRulePanel.gameObject.SetActive(value: false);
			mRoomSettingPanel.FreshPanel();
		}
		else
		{
			mRoomSettingPanel.gameObject.SetActive(value: false);
			mRoomRulePanel.FreshPanel(mRuleTog);
		}
		RefreshHeaderNavigation();
		if (moveFocus && InputManager.currentControllerType == ControllerType.Joystick)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, FindDefaultSelectable());
		}
	}

	public override void UIBack()
	{
		if (!canvasGroup.interactable)
		{
			return;
		}
		if (mRoomRulePanel.gameObject.activeSelf)
		{
			if (!mRoomRulePanel.TryClosePresetList() && !mRoomRulePanel.TryExitRuleEditor())
			{
				ShowRoomPanel(showRoom: true);
			}
		}
		else
		{
			OnCloseBtnClick();
		}
	}

	private async void OnCloseBtnClick()
	{
		if (mClosePromptLoad != null || mClosePrompt != null)
		{
			return;
		}
		RoomRulePanel roomRulePanel = mRoomRulePanel;
		if ((object)roomRulePanel == null || !roomRulePanel.HasUnsavedChanges)
		{
			CloseWindow();
			return;
		}
		UIManager instance = SingletonT<UIManager>.Instance;
		if (instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup))
		{
			return;
		}
		using CancellationTokenSource load = new CancellationTokenSource();
		mClosePromptLoad = load;
		canvasGroup.interactable = false;
		try
		{
			UICommonPopupView uICommonPopupView = (await instance.ShowUI(EUIWindowType.CommonPopup, null, load.Token)) as UICommonPopupView;
			if (!(uICommonPopupView == null) && !load.IsCancellationRequested)
			{
				mClosePrompt = uICommonPopupView;
				uICommonPopupView.Closed += OnClosePromptClosed;
				LocalizationMgr instance2 = SingletonT<LocalizationMgr>.Instance;
				uICommonPopupView.SetInfo(instance2.GetText("UI_RoomSettting_P_Rule_Unsaved"), instance2.GetText("UI_RoomSettting_P_Rule_Save"), instance2.GetText("UI_RoomSettting_P_Rule_Discard"), () =>
				{
					mCloseAfterPrompt = mRoomRulePanel.TrySaveChanges();
				}, () =>
				{
					mRoomRulePanel.DiscardChanges();
					mCloseAfterPrompt = true;
				}, cancelOnBack: false);
				(uICommonPopupView.contentTxt as TextEx)?.SetKey("UI_RoomSettting_P_Rule_Unsaved");
				(uICommonPopupView.confirmTxt as TextEx)?.SetKey("UI_RoomSettting_P_Rule_Save");
				(uICommonPopupView.cancelTxt as TextEx)?.SetKey("UI_RoomSettting_P_Rule_Discard");
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			Debug.LogException(exception, this);
		}
		finally
		{
			if (mClosePromptLoad == load)
			{
				mClosePromptLoad = null;
				canvasGroup.interactable = mClosePrompt == null;
			}
		}
	}

	private void OnClosePromptClosed()
	{
		mClosePrompt = null;
		bool num = mCloseAfterPrompt;
		mCloseAfterPrompt = false;
		if (num)
		{
			CloseWindow();
			return;
		}
		canvasGroup.interactable = true;
		if (mCloseBtn != null)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, mCloseBtn.gameObject);
		}
	}
}
