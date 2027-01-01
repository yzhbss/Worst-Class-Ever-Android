using System;
using System.Collections;
using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UIPopRebindView2 : UIWindow
{
	private sealed class BindParam : IUIParam
	{
		public eCmdType command;

		public Action callback;

		public string occupiedKey;
	}

	private enum BindingResult
	{
		Applied = 0,
		Conflict = 1,
		Failed = 2
	}

	[SerializeField]
	private Text bindText;

	[SerializeField]
	private float bindTimeout = 5f;

	private Player player;

	private InputAction action;

	private eCmdType command;

	private Action completeCallback;

	private Coroutine bindingCoroutine;

	private bool bindJoystick;

	private Joystick bindingPad;

	private ActionElementMap cancelBinding;

	private const float CancelHoldSeconds = 0.7f;

	private EventSystem capturedEventSystem;

	private bool savedNavigationEvents;

	private string prompt;

	private string cancelHint;

	public static bool InKeyBinding { get; private set; }

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.PopRebind;
		base.m_CanvasOrder = ECanvasOrderType.Special;
	}

	public static async void ShowRebind(eCmdType type, Action callback, string occupiedKey = null)
	{
		if (InKeyBinding || !ReInput.isReady || type == eCmdType.MoveStick)
		{
			return;
		}
		InKeyBinding = true;
		try
		{
			if (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.PopRebind, new BindParam
			{
				command = type,
				callback = callback,
				occupiedKey = occupiedKey
			}) == null)
			{
				InKeyBinding = false;
			}
		}
		catch (Exception arg)
		{
			InKeyBinding = false;
			DebugUtil.LogE($"打开键位重绑失败：{arg}");
		}
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		StopBinding();
		BindParam bindParam = param as BindParam;
		player = (ReInput.isReady ? ReInput.players.GetPlayer(0) : null);
		action = ((bindParam != null) ? MonoSingletonT<InputManager>.Instance.GetAction(bindParam.command) : null);
		if (player == null || action == null)
		{
			CloseWindow();
			return;
		}
		command = bindParam.command;
		completeCallback = bindParam.callback;
		bindJoystick = InputManager.currentControllerType == ControllerType.Joystick;
		prompt = string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_PopRebind_p_Desc1"), SingletonT<LocalizationMgr>.Instance.GetText(InputManager.BindingLabel(command, bindJoystick, action.descriptiveName)));
		bindingPad = (bindJoystick ? MonoSingletonT<InputManager>.Instance.ActiveGamepad : null);
		cancelBinding = (bindJoystick ? MonoSingletonT<InputManager>.Instance.GamepadBinding("UIEscape", worldOnly: false, out var _) : null);
		if (!bindJoystick)
		{
			cancelHint = SingletonT<LocalizationMgr>.Instance.GetText("UI_PopRebind_EscCancel");
		}
		else if (cancelBinding != null)
		{
			cancelHint = string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Gamepad_HoldToCancel"), cancelBinding.elementIdentifierName);
		}
		else
		{
			cancelHint = string.Empty;
		}
		bool flag = !string.IsNullOrEmpty(bindParam.occupiedKey);
		if (flag)
		{
			prompt = ConflictPrompt(bindParam.occupiedKey);
		}
		InKeyBinding = true;
		capturedEventSystem = EventSystem.current;
		if (capturedEventSystem != null)
		{
			savedNavigationEvents = capturedEventSystem.sendNavigationEvents;
			capturedEventSystem.sendNavigationEvents = false;
		}
		bindingCoroutine = StartCoroutine(BindingRoutine(flag));
	}

	protected override void OnPassive()
	{
		StopBinding();
		base.OnPassive();
	}

	private void StopBinding()
	{
		if (bindingCoroutine != null)
		{
			StopCoroutine(bindingCoroutine);
			bindingCoroutine = null;
		}
		if (capturedEventSystem != null)
		{
			capturedEventSystem.sendNavigationEvents = savedNavigationEvents;
		}
		capturedEventSystem = null;
		bindingPad = null;
		cancelBinding = null;
		completeCallback = null;
		InKeyBinding = false;
	}

	private IEnumerator BindingRoutine(bool retryAfterConflict)
	{
		float cancelHoldStart = -1f;
		SetPrompt(bindTimeout);
		yield return new WaitForSecondsRealtime(0.5f);
		float remaining = bindTimeout;
		ControllerPollingInfo input = default;
		while (bindTimeout <= 0f || remaining > 0f)
		{
			if (!bindJoystick && Input.GetKey(KeyCode.Escape))
			{
				while (Input.GetKey(KeyCode.Escape))
				{
					yield return null;
				}
				break;
			}
			bool cancelHeld = IsCancelHeld();
			if (cancelHeld && cancelHoldStart < 0f)
			{
				cancelHoldStart = Time.unscaledTime;
			}
			if (cancelHoldStart >= 0f && Time.unscaledTime - cancelHoldStart >= 0.7f)
			{
				while (IsCancelHeld())
				{
					yield return null;
				}
				break;
			}
			if (!cancelHeld)
			{
				cancelHoldStart = -1f;
			}
			if (!input.success)
			{
				SetPrompt(remaining);
				input = PollInput();
				if (retryAfterConflict && input.success && cancelBinding != null && input.elementIdentifierId == cancelBinding.elementIdentifierId)
				{
					input = default;
				}
				if (input.success && bindText != null)
				{
					bindText.SetLocalizedContent(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_PopRebind_p_Desc2"), input.elementIdentifierName) + (cancelHeld ? ("\n" + cancelHint) : string.Empty));
				}
			}
			else if (!cancelHeld && IsReleased(input))
			{
				BindingResult result = ApplyBinding(input);
				if (result == BindingResult.Applied)
				{
					MonoSingletonT<InputManager>.Instance.SaveUserBinding(action.name, input.controllerType);
					completeCallback?.Invoke();
					MsgCenter.Broadcast(292);
				}
				if (result == BindingResult.Failed)
				{
					if (bindText != null)
					{
						bindText.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText("UI_PopRebind_ApplyFailed"));
					}
					yield return new WaitForSecondsRealtime(2.5f);
				}
				if (result != BindingResult.Conflict)
				{
					break;
				}
				retryAfterConflict = true;
				input = default;
				remaining = bindTimeout;
				SetPrompt(remaining);
			}
			if (!cancelHeld)
			{
				remaining -= Time.unscaledDeltaTime;
			}
			yield return null;
		}
		yield return new WaitForEndOfFrame();
		bindingCoroutine = null;
		CloseWindow();
	}

	private bool IsCancelHeld()
	{
		if (bindingPad != null && cancelBinding != null && ReInput.isReady && player.controllers.GetController(ControllerType.Joystick, bindingPad.id) == bindingPad)
		{
			return bindingPad.GetButtonById(cancelBinding.elementIdentifierId);
		}
		return false;
	}

	private ControllerPollingInfo PollInput()
	{
		if (bindJoystick)
		{
			Joystick joystick = bindingPad;
			if (joystick != null && player.controllers.GetController(ControllerType.Joystick, joystick.id) == joystick)
			{
				return ReInput.controllers.polling.PollControllerForFirstElementDown(ControllerType.Joystick, joystick.id);
			}
			return default;
		}
		ControllerPollingInfo result = ReInput.controllers.polling.PollControllerForFirstButtonDown(ControllerType.Keyboard, 0);
		if (result.success)
		{
			return result;
		}
		foreach (ControllerPollingInfo item in ReInput.controllers.polling.PollControllerForAllElementsDown(ControllerType.Mouse, 0))
		{
			if (item.elementType != ControllerElementType.Axis || item.elementIndex >= 2)
			{
				return item;
			}
		}
		return default;
	}

	private bool IsReleased(ControllerPollingInfo info)
	{
		if (!ReInput.isReady || player.controllers.GetController(info.controllerType, info.controllerId) == null)
		{
			return true;
		}
		if (info.controllerType == ControllerType.Keyboard)
		{
			return !Input.GetKey(info.keyboardKey);
		}
		if (info.controllerType == ControllerType.Mouse)
		{
			if (info.elementType != ControllerElementType.Button)
			{
				return Mathf.Abs(ReInput.controllers.Mouse.GetAxis(info.elementIndex)) < 0.1f;
			}
			return !Input.GetMouseButton(info.elementIndex);
		}
		if (!(player.controllers.GetController(ControllerType.Joystick, info.controllerId) is Joystick joystick))
		{
			return true;
		}
		if (info.elementType != ControllerElementType.Button)
		{
			return Mathf.Abs(joystick.GetAxis(info.elementIndex)) < 0.1f;
		}
		return !joystick.GetButton(info.elementIndex);
	}

	private BindingResult ApplyBinding(ControllerPollingInfo info)
	{
		if (!ReInput.isReady)
		{
			return BindingResult.Failed;
		}
		Controller controller = player.controllers.GetController(info.controllerType, info.controllerId);
		ControllerMap map = player.controllers.maps.GetMap(info.controllerType, info.controllerId, 0, 0);
		if (controller == null || map == null)
		{
			return BindingResult.Failed;
		}
		AxisRange axisRange = ((info.elementType != ControllerElementType.Axis || info.axisPole != Pole.Negative) ? AxisRange.Positive : AxisRange.Negative);
		ElementAssignment elementAssignment = new ElementAssignment(info.controllerType, info.elementType, info.elementIdentifierId, axisRange, info.keyboardKey, ModifierKeyFlags.None, action.id, Pole.Positive, false);
		if (UI_KeyBindSettingContainer.BindingConflicts(player, controller, command, elementAssignment, out var occupiedBy))
		{
			prompt = ConflictPrompt(DescribeOccupiedBinding(info.elementIdentifierName, occupiedBy));
			return BindingResult.Conflict;
		}
		List<(ControllerMap, int, ElementAssignment, bool)> list = new List<(ControllerMap, int, ElementAssignment, bool)>();
		foreach (Controller controller2 in player.controllers.Controllers)
		{
			bool num;
			if (!bindJoystick)
			{
				if (controller2.type == ControllerType.Keyboard)
				{
					goto IL_012e;
				}
				num = controller2.type != ControllerType.Mouse;
			}
			else
			{
				num = controller2 != controller;
			}
			if (num)
			{
				continue;
			}
			goto IL_012e;
			IL_012e:
			ControllerMap map2 = player.controllers.maps.GetMap(controller2.type, controller2.id, 0, 0);
			if (map2 == null)
			{
				continue;
			}
			foreach (ActionElementMap item in map2.ElementMapsWithAction(action.id))
			{
				if (item.ShowInField(AxisRange.Positive))
				{
					list.Add((map2, item.id, InputManager.GetBindingAssignment(controller2.type, item), item.enabled));
					if (bindJoystick)
					{
						break;
					}
				}
			}
		}
		ActionElementMap result = null;
		try
		{
			if (!map.CreateElementMap(elementAssignment, out result) || result == null)
			{
				return BindingResult.Failed;
			}
			foreach (var item2 in list)
			{
				if (!item2.Item1.DeleteElementMap(item2.Item2))
				{
					throw new InvalidOperationException($"无法删除旧映射 {item2.Item2}");
				}
			}
			return BindingResult.Applied;
		}
		catch (Exception arg)
		{
			DebugUtil.LogE($"键位重绑失败：{arg}");
		}
		if (result == null)
		{
			return BindingResult.Failed;
		}
		if (result != null && map.ContainsElementMap(result.id) && !map.DeleteElementMap(result.id))
		{
			DebugUtil.LogE("键位重绑回滚失败：无法移除新绑定");
		}
		foreach (var item3 in list)
		{
			if (!item3.Item1.ContainsElementMap(item3.Item2))
			{
				if (item3.Item1.CreateElementMap(item3.Item3, out var result2))
				{
					result2.enabled = item3.Item4;
				}
				else
				{
					DebugUtil.LogE("键位重绑回滚失败：无法恢复原绑定");
				}
			}
		}
		return BindingResult.Failed;
	}

	internal static string DescribeOccupiedBinding(string keyName, eCmdType occupiedBy)
	{
		LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
		string defaultKey = ((occupiedBy == eCmdType.Menu) ? "UI_Menu_p_Settings" : ReInput.mapping.GetAction(occupiedBy.ToString())?.descriptiveName);
		defaultKey = InputManager.BindingLabel(occupiedBy, InputManager.currentControllerType == ControllerType.Joystick, defaultKey);
		string text = instance.GetText(defaultKey);
		if (occupiedBy == eCmdType.ShowCursor && text == "ShowCursor")
		{
			text = instance.GetCurrentLanguage() switch
			{
				ELanguage.zh => "显示光标", 
				ELanguage.zht => "顯示游標", 
				_ => "Show cursor", 
			};
		}
		if (string.IsNullOrEmpty(text) || (text == defaultKey && defaultKey.Contains("_")))
		{
			return keyName;
		}
		return keyName + " (" + text + ")";
	}

	private static string ConflictPrompt(string keyName)
	{
		return string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_PopRebind_KeyOccupied"), keyName);
	}

	private void SetPrompt(float remaining)
	{
		if (!(bindText == null))
		{
			string text = (string.IsNullOrEmpty(cancelHint) ? prompt : (prompt + "\n" + cancelHint));
			bindText.SetLocalizedContent((bindTimeout > 0f) ? $"{text}\n({Mathf.Max(0, Mathf.CeilToInt(remaining))}s)" : text);
		}
	}

	public override void UIBack()
	{
		if (!InKeyBinding)
		{
			base.UIBack();
		}
	}
}
