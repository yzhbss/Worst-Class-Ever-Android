using System;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.Modding;

public class UISettingView : UIWindow
{
	public List<UI_SettingTab> tabList = new List<UI_SettingTab>();

	public List<UI_SettingPanel> panelList = new List<UI_SettingPanel>();

	public UI_ModSettingsPanel modSettingsPanel;

	public UI_SettingTab modSettingsTab;

	private bool modSettingsDirty;

	private int currentIndex = -1;

	[SerializeField]
	private UIKeyTipsCtrl keyResetCtrl;

	private bool resetTriggered;

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Setting;
		base.m_CanvasOrder = ECanvasOrderType.Special;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		RegisterAction();
		RefreshModSettingsTab();
		SwitchTab(0);
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		UnregisterAction();
		SingletonT<SettingManager>.Instance.ClearDirtyData();
		for (int i = 0; i < panelList.Count; i++)
		{
			SetPanelVisible(panelList[i], visible: false);
		}
		currentIndex = -1;
		ResetKeyBindResetHoldState();
	}

	public void RegisterAction()
	{
		ModSettingsRegistry.Changed += OnModSettingsChanged;
		MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
		MsgCenter.Register(151, RememberCurrentSelection);
	}

	public void UnregisterAction()
	{
		ModSettingsRegistry.Changed -= OnModSettingsChanged;
		MsgCenter.UnRegister(100, this);
		MsgCenter.UnRegister(151, this);
	}

	private void RememberCurrentSelection()
	{
		if (InputManager.currentControllerType == ControllerType.Joystick && !(SingletonT<UIManager>.Instance.GetTopInputWindow() != this) && currentIndex >= 0)
		{
			UI_SettingPanel uI_SettingPanel = panelList[currentIndex];
			GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
			Selectable selectable = ((gameObject != null) ? gameObject.GetComponent<Selectable>() : null);
			bool flag = selectable != null && gameObject.transform.IsChildOf(uI_SettingPanel.transform) && !(selectable is Scrollbar) && selectable.isActiveAndEnabled && selectable.IsInteractable() && selectable.navigation.mode != Navigation.Mode.None;
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, flag ? gameObject : FindDefaultSelectable());
		}
	}

	public override GameObject FindDefaultSelectable()
	{
		if (currentIndex >= 0 && currentIndex < panelList.Count)
		{
			Selectable firstNavigationControl = panelList[currentIndex].FirstNavigationControl;
			if (firstNavigationControl != null)
			{
				return firstNavigationControl.gameObject;
			}
		}
		return base.FindDefaultSelectable();
	}

	public void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if ((cmdType != eCmdType.UIKeyBindReset && cmdType != eCmdType.UITabLeft && cmdType != eCmdType.UITabRight) || UIPopRebindView2.InKeyBinding || SingletonT<UIManager>.Instance.GetTopInputWindow() != this)
		{
			return;
		}
		GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
		Dropdown dropdown = ((gameObject != null) ? gameObject.GetComponentInParent<Dropdown>() : null);
		if (dropdown != null && dropdown.transform.Find("Dropdown List") != null)
		{
			return;
		}
		switch (cmdType)
		{
		case eCmdType.UIKeyBindReset:
			if (IsKeyBindPanelActive())
			{
				HandleResetInput(clickType, holdTime);
			}
			break;
		case eCmdType.UITabLeft:
		{
			int index2 = FindVisibleTab(-1);
			SwitchTab(index2);
			break;
		}
		case eCmdType.UITabRight:
		{
			int index = FindVisibleTab(1);
			SwitchTab(index);
			break;
		}
		}
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}

	public void OnClickTab(int index)
	{
		SwitchTab(index);
	}

	public void SwitchTab(int index)
	{
		if (currentIndex == index || index < 0 || index >= panelList.Count || !tabList[index].gameObject.activeSelf)
		{
			return;
		}
		bool flag = currentIndex < 0;
		currentIndex = index;
		for (int i = 0; i < tabList.Count; i++)
		{
			tabList[i].SetState(i == index);
		}
		for (int j = 0; j < panelList.Count; j++)
		{
			SetPanelVisible(panelList[j], j == index);
		}
		UI_SettingPanel panel = panelList[index];
		if (panel == modSettingsPanel)
		{
			RunModSettings(() =>
			{
				panel.SetInfo();
				panel.ResetScrollToTop();
				panel.RebuildNavigation();
			});
		}
		else
		{
			panel.SetInfo();
			panel.ResetScrollToTop();
			panel.RebuildNavigation();
		}
		keyResetCtrl?.SetVisible(IsKeyBindPanelActive());
		ResetKeyBindResetHoldState();
		if (!flag)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(base.m_WindowType, FindDefaultSelectable());
		}
	}

	public void ForceRefreshMicro()
	{
		SettingManager instance = SingletonT<SettingManager>.Instance;
		instance.ApplyMicrophone(instance.GetSetting(ESettingType.Micro));
		MonoSingletonT<VoiceManager>.Instance.ResetMicrophoneCapture();
		UI_VoiceSettingContainer uI_VoiceSettingContainer = panelList[currentIndex] as UI_VoiceSettingContainer;
		if (uI_VoiceSettingContainer != null)
		{
			uI_VoiceSettingContainer.microItem.RefreshPanel();
			uI_VoiceSettingContainer.RebuildNavigation();
		}
	}

	private void HandleResetInput(eClickType clickType, float holdTime)
	{
		if (!IsKeyBindPanelActive())
		{
			ResetKeyBindResetHoldState();
			return;
		}
		switch (clickType)
		{
		case eClickType.Click:
		case eClickType.Release:
			ResetKeyBindResetHoldState();
			break;
		case eClickType.Hold:
			if (resetTriggered)
			{
				break;
			}
			keyResetCtrl?.PressProgress(holdTime);
			if (holdTime >= GetKeyBindResetPressDuration())
			{
				if (!ReInput.isReady)
				{
					keyResetCtrl?.PressProgress(0f);
					break;
				}
				resetTriggered = true;
				keyResetCtrl?.PressProgress(0f);
				MonoSingletonT<InputManager>.Instance.ResetUserInputData(fromShortcut: true);
			}
			break;
		case eClickType.LongClick:
		case eClickType.DoubleClick:
			break;
		}
	}

	private bool IsKeyBindPanelActive()
	{
		if (currentIndex >= 0 && currentIndex < panelList.Count)
		{
			return panelList[currentIndex] is UI_KeyBindSettingContainer;
		}
		return false;
	}

	private float GetKeyBindResetPressDuration()
	{
		if (!(keyResetCtrl != null) || !(keyResetCtrl.pressDuration > 0f))
		{
			return 1f;
		}
		return keyResetCtrl.pressDuration;
	}

	private void ResetKeyBindResetHoldState()
	{
		resetTriggered = false;
		keyResetCtrl?.PressProgress(0f);
	}

	public void OnClickClose()
	{
		CloseWindow();
	}

	private void SetPanelVisible(UI_SettingPanel panel, bool visible)
	{
		if (panel == modSettingsPanel)
		{
			RunModSettings(() =>
			{
				panel.SetVisible(visible);
			});
		}
		else
		{
			panel.SetVisible(visible);
		}
	}

	private void RunModSettings(Action action)
	{
		try
		{
			action();
		}
		catch (Exception exception)
		{
			modSettingsPanel.ShowFailure(exception);
		}
	}

	private int FindVisibleTab(int direction)
	{
		for (int i = currentIndex + direction; i >= 0 && i < panelList.Count; i += direction)
		{
			if (tabList[i].gameObject.activeSelf)
			{
				return i;
			}
		}
		return currentIndex;
	}

	private void OnModSettingsChanged()
	{
		modSettingsDirty = true;
	}

	protected override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (modSettingsDirty)
		{
			RefreshModSettingsTab();
		}
	}

	private void RefreshModSettingsTab()
	{
		modSettingsDirty = false;
		if (!(modSettingsTab == null) && !(modSettingsPanel == null))
		{
			bool flag = ModSettingsRegistry.Available.Count > 0;
			bool flag2 = currentIndex >= 0 && panelList[currentIndex] == modSettingsPanel;
			if (!flag & flag2)
			{
				SwitchTab(0);
			}
			modSettingsTab.gameObject.SetActive(flag);
			if (flag & flag2)
			{
				RunModSettings(modSettingsPanel.SetInfo);
			}
		}
	}
}
