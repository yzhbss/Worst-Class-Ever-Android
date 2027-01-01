using System;
using System.Collections.Generic;
using System.Reflection;
using Rewired;
using Rewired.Integration.UnityUI;
using Rewired.Interfaces;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class InputManager : MonoSingletonT<InputManager>
{
	public static ObjectPoolT<InputData> inputPool;

	public static Dictionary<eCmdType, KeyCode> inputKeySetting = new Dictionary<eCmdType, KeyCode>();

	public bool isCtrlHolding;

	public bool isAltHolding;

	public static EInputModel inputMode;

	private int inFocus;

	private List<InputData> activeInputs;

	private List<InputData> releaseInputs;

	private RectTransform rectTransform;

	private const string Mouse_Scroll = "Mouse ScrollWheel";

	public Dictionary<eCmdType, List<eCmdType>> CombinationKeyDictionary = new Dictionary<eCmdType, List<eCmdType>>();

	private EInputRule? primaryRule;

	private Player _rewirePlayer;

	private readonly HashSet<eCmdType> artSeatPresses = new HashSet<eCmdType>();

	public bool isCursorShowing;

	public static bool ShowCursorMode = false;

	public static ControllerType currentControllerType = ControllerType.Mouse;

	private Dictionary<eCmdType, float> _holdTimeDict = new Dictionary<eCmdType, float>();

	private Dictionary<eCmdType, float> _clickDict = new Dictionary<eCmdType, float>();

	private int _lastActiveJoystickIndex = -1;

	private float activePulseStrength;

	private float activePulseEnd;

	private static readonly string[] MicrophoneMenuCategories = new string[3] { "UIBase", "UI_Setting", "UI_Map" };

	private static readonly eCmdType[] ExpressionCommands = new eCmdType[6]
	{
		eCmdType.MoveForward,
		eCmdType.MoveBack,
		eCmdType.MoveLeft,
		eCmdType.MoveRight,
		eCmdType.ShowAnimations,
		eCmdType.Crawl
	};

	private static readonly eCmdType[] RadioExerciseCommands = new eCmdType[5]
	{
		eCmdType.Jump,
		eCmdType.RadioExerciseUp,
		eCmdType.RadioExerciseDown,
		eCmdType.RadioExerciseLeft,
		eCmdType.RadioExerciseRight
	};

	private bool submitPressedOnGamepad;

	private GameObject lastGamepadSelection;

	private const float MoveStickDeadZone = 0.02f;

	private const float LookStickDeadZone = 0.01f;

	private float configuredLookDeadZone = 0.01f;

	private const float LookResponsePower = 1.5f;

	private const float LegacyStickDeadZone = 0.1f;

	private const float MouseMotionWindow = 0.15f;

	private const float MouseMotionThreshold = 18f;

	private const float MaxMouseMotionPerSample = 6f;

	private const float GamepadReleaseGrace = 0.2f;

	private Vector2 mouseMotion;

	private float mouseMotionDeadline;

	private float ignoreKeyboardMouseUntil;

	private int ignoreMouseMotionThroughFrame = -1;

	private bool pendingItemInteractionPulse;

	private readonly List<(Joystick pad, ActionElementMap binding, string action)> heldAcrossMapChange = new List<(Joystick, ActionElementMap, string)>();

	private int mapChangeFrame = -1;

	public bool FrozedAllInput { get; private set; }

	public bool FrozedPlayerInput { get; private set; }

	public bool FrozedRejectInput { get; private set; }

	public bool FrozedAllWithoutBase { get; private set; }

	public bool FrozedAllWithoutMove { get; private set; }

	public bool FrozedMove { get; private set; }

	public bool FrozedSystem { get; private set; }

	public IPlayerInputContext PlayerInputContext { get; set; }

	internal bool PrimaryPressStartedWithBubbleGum { get; private set; }

	public bool CanUseItemInput
	{
		get
		{
			if (PlayerInputContext == null)
			{
				return CanReadGameplayInput;
			}
			return false;
		}
	}

	public bool CanReadGameplayInput
	{
		get
		{
			if (!FrozedPlayerInput)
			{
				return CanReadMappedWorldInput;
			}
			return false;
		}
	}

	internal bool CanReadMappedWorldInput
	{
		get
		{
			if (primaryRule == EInputRule.Rule_World && Application.isFocused && !FrozedAllInput && !isCursorShowing && !ShowCursorMode && !UIPopRebindView2.InKeyBinding && ReInput.isReady)
			{
				return _rewirePlayer != null;
			}
			return false;
		}
	}

	internal bool JumpStartedOnGamepad { get; private set; }

	public bool IsExpressionPressed
	{
		get
		{
			if (ReInput.isReady && _rewirePlayer != null)
			{
				return _rewirePlayer.GetButton("ShowAnimations");
			}
			return false;
		}
	}

	public bool CanReadExpressionInput
	{
		get
		{
			if (ReInput.isReady)
			{
				return _rewirePlayer != null;
			}
			return false;
		}
	}

	internal bool RadioExerciseJumpHeld
	{
		get
		{
			bool pressed = default;
			return (ReInput.isReady && _rewirePlayer != null && TryGetBoundControlPressed(eCmdType.Jump, out pressed)) & pressed;
		}
	}

	internal bool CanReadSprint
	{
		get
		{
			if (CanUseItemInput)
			{
				return !FrozedMove;
			}
			return false;
		}
	}

	public bool IsSprintHeld
	{
		get
		{
			if (CanReadSprint)
			{
				return ReadActionButton("Sprint");
			}
			return false;
		}
	}

	internal bool SprintPressedOnGamepad => _rewirePlayer.IsCurrentInputSource("Sprint", ControllerType.Joystick);

	internal bool GamepadMovingForward
	{
		get
		{
			if (CanReadSprint)
			{
				return GamepadDrivesMove("MoveForward");
			}
			return false;
		}
	}

	internal bool GamepadMoving
	{
		get
		{
			if (!GamepadMovingForward)
			{
				if (CanReadSprint)
				{
					if (!GamepadDrivesMove("MoveLeft"))
					{
						return GamepadDrivesMove("MoveRight");
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	public bool IsMicroActivePressed
	{
		get
		{
			if (!Application.isFocused || FrozedPlayerInput || FrozedAllInput || UIPopRebindView2.InKeyBinding || !ReInput.isReady || _rewirePlayer == null)
			{
				return false;
			}
			GameObject gameObject = ((EventSystem.current != null) ? EventSystem.current.currentSelectedGameObject : null);
			InputField inputField = ((gameObject != null) ? gameObject.GetComponent<InputField>() : null);
			if (inputField == null || !inputField.isFocused)
			{
				return ReadActionButton("MicroActive");
			}
			return false;
		}
	}

	private static bool RadioExerciseInputsActive
	{
		get
		{
			if (MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
				if (localPlayer == null)
				{
					return false;
				}
				return localPlayer.GetComponent<StudentRadioExerciseComponent>()?.IsParticipating == true;
			}
			return false;
		}
	}

	internal Joystick ActiveGamepad { get; private set; }

	public event Action<bool> ApplicationFocusChanged;

	public event Action UseInputSuspended;

	public event Action<eCmdType> BlockedUseInputReleased;

	public void SetPlayerInputFrozen(bool frozen)
	{
		if (PortDllVm.HasHookMethod("SetPlayerInputFrozen")) PortDllVm.PrefixByMethod("SetPlayerInputFrozen", this, new object[] { frozen });
		bool flag = FrozedPlayerInput != frozen;
		FrozedPlayerInput = frozen;
		if (frozen)
		{
			_holdTimeDict?.Clear();
			_clickDict?.Clear();
			if (flag)
			{
				UseInputSuspended?.Invoke();
			}
		}
	
		if (PortDllVm.HasHookMethod("SetPlayerInputFrozen")) PortDllVm.PostfixByMethod("SetPlayerInputFrozen", this, new object[] { frozen }, null);}

	internal void BeginRadioExerciseShowtime(StudentRadioExerciseComponent performer)
	{
		PlayerInputContext = performer;
		UseInputSuspended?.Invoke();
	}

	internal Vector3 ReadMovementDirection()
	{
		if (PortDllVm.HasHookMethod("ReadMovementDirection")) PortDllVm.PrefixByMethod("ReadMovementDirection", this, null);
		if (TouchInputBridge.Active) return TouchInputBridge.MoveDirection;
		return new Vector3(_rewirePlayer.GetAxis("MoveRight") - _rewirePlayer.GetAxis("MoveLeft"), 0f, _rewirePlayer.GetAxis("MoveForward") - _rewirePlayer.GetAxis("MoveBack"));
	}

	internal bool ReadActionButton(string action)
	{
		if (PortDllVm.HasHookMethod("ReadActionButton")) PortDllVm.PrefixByMethod("ReadActionButton", this, new object[] { action });
		if (TouchInputBridge.Active && TouchInputBridge.TryGetButton(action, out bool __touch)) return __touch;
		if (!IgnoreMapTransition(action))
		{
			return _rewirePlayer.GetButton(action);
		}
		return false;
	}

	internal bool ReadActionButtonDown(string action)
	{
		if (PortDllVm.HasHookMethod("ReadActionButtonDown")) PortDllVm.PrefixByMethod("ReadActionButtonDown", this, new object[] { action });
		if (TouchInputBridge.Active && TouchInputBridge.TryGetButtonDown(action, out bool __touch)) return __touch;
		if (!IgnoreMapTransition(action))
		{
			return _rewirePlayer.GetButtonDown(action);
		}
		return false;
	}

	internal bool ReadActionButtonUp(string action)
	{
		if (PortDllVm.HasHookMethod("ReadActionButtonUp")) PortDllVm.PrefixByMethod("ReadActionButtonUp", this, new object[] { action });
		if (TouchInputBridge.Active && TouchInputBridge.TryGetButtonUp(action, out bool __touch)) return __touch;
		if (!IgnoreMapTransition(action))
		{
			return _rewirePlayer.GetButtonUp(action);
		}
		return false;
	}

	internal bool ActionFromGamepad(eCmdType command)
	{
		if (PortDllVm.HasHookMethod("ActionFromGamepad")) PortDllVm.PrefixByMethod("ActionFromGamepad", this, new object[] { command });
		return _rewirePlayer.IsCurrentInputSource(command.ToString(), ControllerType.Joystick);
	}

	internal bool TryGetGamepadSliderHold(bool left, out float seconds)
	{
		seconds = 0f;
		if (_rewirePlayer == null || !_rewirePlayer.IsCurrentInputSource("UIHorizontal", ControllerType.Joystick))
		{
			return false;
		}
		seconds = (float)(left ? _rewirePlayer.GetNegativeButtonTimePressed("UIHorizontal") : _rewirePlayer.GetButtonTimePressed("UIHorizontal"));
		return true;
	}

	internal bool LookAxisFromGamepad(eCmdType command)
	{
		if (PortDllVm.HasHookMethod("LookAxisFromGamepad")) PortDllVm.PrefixByMethod("LookAxisFromGamepad", this, new object[] { command });
		string actionName = ((command == eCmdType.RotateCameraX) ? "RotateCameraX" : "RotateCameraY");
		if (!_rewirePlayer.IsCurrentInputSource(actionName, ControllerType.Joystick))
		{
			return false;
		}
		if (_rewirePlayer.IsCurrentInputSource(actionName, ControllerType.Mouse))
		{
			return _rewirePlayer.GetAxisRawCoordinateMode(actionName) == AxisCoordinateMode.Absolute;
		}
		return true;
	}

	internal bool ReadContextButton(string keyboardAction, string gamepadAction)
	{
		if (PortDllVm.HasHookMethod("ReadContextButton")) PortDllVm.PrefixByMethod("ReadContextButton", this, new object[] { keyboardAction, gamepadAction });
		if (!ReadActionButton(keyboardAction) || _rewirePlayer.IsCurrentInputSource(keyboardAction, ControllerType.Joystick))
		{
			if (ReadActionButton(gamepadAction))
			{
				return _rewirePlayer.IsCurrentInputSource(gamepadAction, ControllerType.Joystick);
			}
			return false;
		}
		return true;
	}

	public string BindingName(eCmdType command)
	{
		if (PortDllVm.HasHookMethod("BindingName")) PortDllVm.PrefixByMethod("BindingName", this, new object[] { command });
		string action = command.ToString();
		if (_rewirePlayer == null)
		{
			return action;
		}
		object obj;
		if (currentControllerType == ControllerType.Joystick)
		{
			obj = GamepadBinding(action, worldOnly: false, out var _)?.elementIdentifierName ?? action;
		}
		else
		{
			obj = FindBinding(ControllerType.Keyboard);
			if (obj == null)
			{
				obj = FindBinding(ControllerType.Mouse);
				if (obj == null)
				{
					return action;
				}
			}
		}
		return (string)obj;
		string FindBinding(ControllerType type)
		{
			foreach (ControllerMap allMap in _rewirePlayer.controllers.maps.GetAllMaps(type))
			{
				if (allMap.enabled)
				{
					foreach (ActionElementMap item in allMap.ElementMapsWithAction(action))
					{
						if (item.enabled)
						{
							if (!string.IsNullOrEmpty(item.elementIdentifierName))
							{
								return item.elementIdentifierName;
							}
							if (type == ControllerType.Keyboard)
							{
								return item.keyCode.ToString();
							}
						}
					}
				}
			}
			return null;
		}
	}

	public bool IsUseActionPressed(eCmdType command)
	{
		if (PortDllVm.HasHookMethod("IsUseActionPressed")) PortDllVm.PrefixByMethod("IsUseActionPressed", this, new object[] { command });
		if (CanUseItemInput)
		{
			return ReadActionButton(command.ToString());
		}
		return false;
	}

	public bool TryGetUseControlPressed(eCmdType command, out bool pressed)
	{
		pressed = false;
		if (!ReInput.isReady || _rewirePlayer == null || (command != eCmdType.UseItem && command != eCmdType.UseItem2))
		{
			return false;
		}
		return TryGetBoundControlPressed(command, out pressed);
	}

	private bool TryGetBoundControlPressed(eCmdType command, out bool pressed)
	{
		pressed = false;
		int actionId = ReInput.mapping.GetActionId(command.ToString());
		foreach (ControllerMap allMap in _rewirePlayer.controllers.maps.GetAllMaps())
		{
			Controller controller = _rewirePlayer.controllers.GetController(allMap.controllerType, allMap.controllerId);
			if (controller == null)
			{
				continue;
			}
			foreach (ActionElementMap item in allMap.ElementMapsWithAction(actionId))
			{
				if (item.enabled)
				{
					if (item.elementType == ControllerElementType.Button)
					{
						pressed = controller.GetButtonById(item.elementIdentifierId);
					}
					else if (controller is ControllerWithAxes controllerWithAxes)
					{
						float axisById = controllerWithAxes.GetAxisById(item.elementIdentifierId);
						pressed = ((item.axisRange == AxisRange.Positive) ? (axisById > 0.1f) : ((item.axisRange == AxisRange.Negative) ? (axisById < -0.1f) : (Mathf.Abs(axisById) > 0.1f)));
					}
					if (pressed)
					{
						return true;
					}
				}
			}
		}
		return true;
	}

	private bool GamepadDrivesMove(string action)
	{
		if (PortDllVm.HasHookMethod("GamepadDrivesMove")) PortDllVm.PrefixByMethod("GamepadDrivesMove", this, new object[] { action });
		if (_rewirePlayer.GetAxisRaw(action) > 0.1f)
		{
			return _rewirePlayer.IsCurrentInputSource(action, ControllerType.Joystick);
		}
		return false;
	}

	protected override void OnInit()
	{
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PrefixByMethod("OnInit", this, null);
		base.OnInit();
		InitManager();
		MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
	
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PostfixByMethod("OnInit", this, null, null);}

	protected void InitManager()
	{
		if (PortDllVm.HasHookMethod("InitManager")) PortDllVm.PrefixByMethod("InitManager", this, null);
		base.Awake();
		currentControllerType = ControllerType.Keyboard;
		_rewirePlayer = ReInput.players.GetPlayer(0);
		RewiredStandaloneInputModule.SuppressSubmit = SuppressCarriedSubmit;
		RewiredStandaloneInputModule.Submitting += OnUISubmitting;
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			submitPressedOnGamepad = data.IsCurrentInputSource(ControllerType.Joystick);
		}, UpdateLoopType.Update, InputActionEventType.ButtonJustPressed, "UISubmit");
		ChangeRuleSet(EInputRuleSets.RuleSet0, EInputRule.Rule_UIBase, activeState: true, closeAllBefore: true);
		ReInput.userDataStore.Load();
		RemoveRetiredBindings();
		foreach (Joystick joystick in _rewirePlayer.controllers.Joysticks)
		{
			UpdateGamepadMaps(joystick);
		}
		SyncMenuBindings();
		EnsureDefaultKeyboardBinding(eCmdType.ToggleFlashlight, KeyCode.F);
		EnsureDefaultKeyboardBinding(eCmdType.RadioExerciseUp, KeyCode.UpArrow);
		EnsureDefaultKeyboardBinding(eCmdType.RadioExerciseDown, KeyCode.DownArrow);
		EnsureDefaultKeyboardBinding(eCmdType.RadioExerciseLeft, KeyCode.LeftArrow);
		EnsureDefaultKeyboardBinding(eCmdType.RadioExerciseRight, KeyCode.RightArrow);
		ReInput.ControllerConnectedEvent += OnGamepadConnected;
		RegistEvent(eCmdType.ShowCursor, eClickType.Hold);
		RegistEvent(eCmdType.Jump, eClickType.Hold);
		RegistEvent(eCmdType.Jump, eClickType.Down);
		RegistEvent(eCmdType.Crawl, eClickType.Down);
		RegistEvent(eCmdType.ToggleFlashlight, eClickType.Down);
		RegistEvent(eCmdType.RadioExerciseUp, eClickType.Down);
		RegistEvent(eCmdType.RadioExerciseDown, eClickType.Down);
		RegistEvent(eCmdType.RadioExerciseLeft, eClickType.Down);
		RegistEvent(eCmdType.RadioExerciseRight, eClickType.Down);
		RegistEvent(eCmdType.Ctrl, eClickType.Down);
		RegisterAxisChangeEvent(eCmdType.MoveForward, UpdateLoopType.Update);
		RegisterAxisChangeEvent(eCmdType.MoveBack, UpdateLoopType.Update);
		RegisterAxisChangeEvent(eCmdType.MoveLeft, UpdateLoopType.Update);
		RegisterAxisChangeEvent(eCmdType.MoveRight, UpdateLoopType.Update);
		RegisterAxisRawChangeEvent(eCmdType.RotateCameraX, UpdateLoopType.Update);
		RegisterAxisRawChangeEvent(eCmdType.RotateCameraY, UpdateLoopType.Update);
		RegistEvent(eCmdType.Interect1, eClickType.Down);
		RegistEvent(eCmdType.Interect1, eClickType.Hold);
		RegistEvent(eCmdType.Menu, eClickType.Click);
		RegistEvent(eCmdType.Sprint, eClickType.Down);
		RegistEvent(eCmdType.Sprint, eClickType.Hold);
		RegistEvent(eCmdType.UIEscape, eClickType.Click);
		RegistEvent(eCmdType.UITabLeft, eClickType.Click);
		RegistEvent(eCmdType.UITabRight, eClickType.Click);
		RegistEvent(eCmdType.ThrowItem, eClickType.Hold);
		RegistEvent(eCmdType.ThrowItem, eClickType.Down);
		RegistEvent(eCmdType.UseItem, eClickType.Down);
		RegistEvent(eCmdType.UseItem, eClickType.Hold);
		RegistEvent(eCmdType.UseItem2, eClickType.Down);
		RegistEvent(eCmdType.UseItem2, eClickType.Hold);
		RegistEvent(eCmdType.UIFastConfirm, eClickType.Click);
		RegistEvent(eCmdType.UIKeyBindReset, eClickType.Click);
		RegistEvent(eCmdType.UIKeyBindReset, eClickType.Hold);
		RegistEvent(eCmdType.ShowAnimations, eClickType.Down);
		RegistEvent(eCmdType.ShowAnimations, eClickType.Click);
	
		if (PortDllVm.HasHookMethod("InitManager")) PortDllVm.PostfixByMethod("InitManager", this, null, null);}

	private void RegistEvent(eCmdType cmdType, eClickType clickType, UpdateLoopType updateType = UpdateLoopType.Update, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegistEvent")) PortDllVm.PrefixByMethod("RegistEvent", this, new object[] { cmdType, clickType, updateType, onUIType, modifierKey });
		if (_rewirePlayer != null)
		{
			switch (clickType)
			{
			case eClickType.Down:
				RegistInputDownEvent(cmdType, updateType, onUIType, modifierKey);
				break;
			case eClickType.Hold:
				RegistInputHoldEvent(cmdType, updateType, onUIType, modifierKey);
				break;
			case eClickType.Click:
				RegistInputClickEvent(cmdType, updateType, onUIType, modifierKey);
				break;
			case eClickType.LongClick:
				RegistInputLongClickEvent(cmdType, updateType, onUIType, modifierKey);
				break;
			case eClickType.DoubleClick:
				RegistInputDoubleClickEvent(cmdType, updateType, onUIType, modifierKey);
				break;
			case eClickType.Release:
				break;
			}
		}
	
		if (PortDllVm.HasHookMethod("RegistEvent")) PortDllVm.PostfixByMethod("RegistEvent", this, new object[] { cmdType, clickType, updateType, onUIType, modifierKey }, null);}

	public void RegistCombinationKeyMap(eCmdType cmdType, eModifierKey modifierKey)
	{
		if (PortDllVm.HasHookMethod("RegistCombinationKeyMap")) PortDllVm.PrefixByMethod("RegistCombinationKeyMap", this, new object[] { cmdType, modifierKey });
		int actionId = ReInput.mapping.GetActionId(cmdType.ToString());
		Mouse mouse = ReInput.controllers.Mouse;
		int elementIdentifierId = -1;
		foreach (ControllerElementIdentifier elementIdentifier in mouse.ElementIdentifiers)
		{
			if (elementIdentifier.get_name() == "Left Button" || elementIdentifier.get_name() == "LeftButton" || elementIdentifier.get_name().ToLower().Contains("left"))
			{
				elementIdentifierId = elementIdentifier.get_id();
				break;
			}
		}
		IList<ControllerMap> maps = _rewirePlayer.controllers.maps.GetMaps(ControllerType.Keyboard, 0);
		if (maps == null || maps.Count == 0)
		{
			Debug.LogError("Rewired: 该 player 没有 Keyboard maps");
			return;
		}
		for (int i = 0; i < maps.Count; i++)
		{
			maps[i].CreateElementMap(actionId, Pole.Positive, elementIdentifierId, ControllerElementType.Button, AxisRange.Full, invert: false, out var result);
			Type typeFromHandle = typeof(ActionElementMap);
			FieldInfo fieldInfo = null;
			FieldInfo[] fields = typeFromHandle.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (FieldInfo fieldInfo2 in fields)
			{
				if (fieldInfo2.FieldType == typeof(ModifierKeyFlags))
				{
					fieldInfo = fieldInfo2;
					break;
				}
			}
			if (fieldInfo != null)
			{
				fieldInfo.SetValue(result, ModifierKeyFlags.LeftShift);
			}
			else
			{
				Debug.LogWarning("Failed to find ModifierKeyFlags field on ActionElementMap via reflection.");
			}
		}
	
		if (PortDllVm.HasHookMethod("RegistCombinationKeyMap")) PortDllVm.PostfixByMethod("RegistCombinationKeyMap", this, new object[] { cmdType, modifierKey }, null);}

	private void RegistInputDownEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegistInputDownEvent")) PortDllVm.PrefixByMethod("RegistInputDownEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				// Android 移植：触屏下若触摸仍被 Unity 模拟成鼠标（例如 simulateMouseWithTouches 被外部打开、
				// 或现实鼠标与触摸混用），鼠标来源的 UseItem / UseItem2 一律忽略——它们由触屏 HUD 按钮显式发送，
				// 避免划屏移动视角时误触发左右键动作。
				if (TouchInputBridge.Active && (eCmdType == eCmdType.UseItem || eCmdType == eCmdType.UseItem2) && data.IsCurrentInputSource(ControllerType.Mouse))
				{
					return;
				}
				if (eCmdType == eCmdType.Jump)
				{
					JumpStartedOnGamepad = data.IsCurrentInputSource(ControllerType.Joystick);
				}
				SendMsg(eCmdType, eClickType.Down, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustPressed, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				SendMsg(onUIType, eClickType.Down, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustPressed, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegistInputDownEvent")) PortDllVm.PostfixByMethod("RegistInputDownEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private void RegistInputHoldEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None, bool releaseHoldingOnUI = false)
	{
		if (PortDllVm.HasHookMethod("RegistInputHoldEvent")) PortDllVm.PrefixByMethod("RegistInputHoldEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey, releaseHoldingOnUI });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				// Android 移植：忽略触摸模拟鼠标来源的 UseItem/UseItem2 按住事件（由触屏 HUD 按钮负责发送）
				if (TouchInputBridge.Active && (eCmdType == eCmdType.UseItem || eCmdType == eCmdType.UseItem2) && data.IsCurrentInputSource(ControllerType.Mouse))
				{
					return;
				}
				if (_holdTimeDict.TryGetValue(eCmdType, out var value))
				{
					value += Time.deltaTime;
				}
				_holdTimeDict.SetKeyValue(eCmdType, value);
				SendMsg(eCmdType, eClickType.Hold, value);
			}
		}, updateType, InputActionEventType.ButtonPressed, eCmdType.ToString());
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!releaseHoldingOnUI || !isUIActionEnable(data, onUIType))
			{
				// Android 移植：与上面的按下/按住屏蔽保持成对，鼠标来源的 UseItem/UseItem2 抬起也忽略
				if (TouchInputBridge.Active && (eCmdType == eCmdType.UseItem || eCmdType == eCmdType.UseItem2) && data.IsCurrentInputSource(ControllerType.Mouse))
				{
					_holdTimeDict.SetKeyValue(eCmdType, 0f);
					return;
				}
				float valueOrDefault = _holdTimeDict.GetValueOrDefault(eCmdType);
				SendMsg(eCmdType, eClickType.Release, valueOrDefault);
				_holdTimeDict.SetKeyValue(eCmdType, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustReleased, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				if (_holdTimeDict.TryGetValue(onUIType, out var value))
				{
					value += Time.deltaTime;
				}
				_holdTimeDict[onUIType] = value;
				SendMsg(onUIType, eClickType.Hold, value);
			}
		}, updateType, InputActionEventType.ButtonPressed, onUIType.ToString());
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (releaseHoldingOnUI && isUIActionEnable(data, onUIType))
			{
				_holdTimeDict[onUIType] = 0f;
				SendMsg(onUIType, eClickType.Release, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustReleased, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegistInputHoldEvent")) PortDllVm.PostfixByMethod("RegistInputHoldEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey, releaseHoldingOnUI }, null);}

	private void RegisterAxisRawChangeEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegisterAxisRawChangeEvent")) PortDllVm.PrefixByMethod("RegisterAxisRawChangeEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				// Android 移植：触屏下 Unity 会把触摸模拟成鼠标移动，驱动 Rewired 鼠标轴导致视角乱转/灵敏度过高；
				// 触屏视角统一由 TouchHud 注入，这里屏蔽模拟鼠标来源的视角轴（手柄来源仍保留）。
				if (TouchInputBridge.Active && (eCmdType == eCmdType.RotateCameraX || eCmdType == eCmdType.RotateCameraY) && data.IsCurrentInputSource(ControllerType.Mouse))
				{
					return;
				}
				float num = data.GetAxisRaw();
				if (LookAxisFromGamepad(eCmdType))
				{
					num *= 60f * Time.unscaledDeltaTime;
				}
				BroadcastAxisInput(eCmdType, num);
			}
		}, updateType, InputActionEventType.AxisRawActiveOrJustInactive, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				float axisDelta = data.GetAxisDelta();
				BroadcastAxisInput(onUIType, axisDelta);
			}
		}, updateType, InputActionEventType.AxisRawActive, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegisterAxisRawChangeEvent")) PortDllVm.PostfixByMethod("RegisterAxisRawChangeEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private void RegisterAxisChangeEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegisterAxisChangeEvent")) PortDllVm.PrefixByMethod("RegisterAxisChangeEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				if (TouchInputBridge.Active && (eCmdType == eCmdType.RotateCameraX || eCmdType == eCmdType.RotateCameraY) && data.IsCurrentInputSource(ControllerType.Mouse))
				{
					return;
				}
				float axis = data.GetAxis();
				BroadcastAxisInput(eCmdType, axis);
			}
		}, updateType, InputActionEventType.AxisActiveOrJustInactive, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				float axisDelta = data.GetAxisDelta();
				BroadcastAxisInput(onUIType, axisDelta);
			}
		}, updateType, InputActionEventType.AxisActive, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegisterAxisChangeEvent")) PortDllVm.PostfixByMethod("RegisterAxisChangeEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private void RegistInputClickEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegistInputClickEvent")) PortDllVm.PrefixByMethod("RegistInputClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType))
			{
				_clickDict.SetKeyValue(eCmdType, Time.time);
			}
		}, updateType, InputActionEventType.ButtonJustPressed, eCmdType.ToString());
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				float holdTime = 0f;
				if (_clickDict.TryGetValue(eCmdType, out var value))
				{
					holdTime = Time.time - value;
				}
				SendMsg(eCmdType, eClickType.Click, holdTime);
				_clickDict[eCmdType] = 0f;
			}
		}, updateType, InputActionEventType.ButtonJustReleased, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (isUIActionEnable(data, onUIType))
			{
				if (_clickDict.TryGetValue(onUIType, out var value))
				{
					value += Time.deltaTime;
				}
				_clickDict[onUIType] = value;
			}
		}, updateType, InputActionEventType.ButtonJustPressed, onUIType.ToString());
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				float valueOrDefault = _clickDict.GetValueOrDefault(onUIType);
				SendMsg(onUIType, eClickType.Click, valueOrDefault);
				_clickDict[onUIType] = 0f;
			}
		}, updateType, InputActionEventType.ButtonJustReleased, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegistInputClickEvent")) PortDllVm.PostfixByMethod("RegistInputClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private void RegistInputLongClickEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegistInputLongClickEvent")) PortDllVm.PrefixByMethod("RegistInputLongClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				SendMsg(eCmdType, eClickType.LongClick, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustLongPressed, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (isUIActionEnable(data, onUIType))
			{
				SendMsg(onUIType, eClickType.LongClick, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustLongPressed, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegistInputLongClickEvent")) PortDllVm.PostfixByMethod("RegistInputLongClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private void RegistInputDoubleClickEvent(eCmdType eCmdType, UpdateLoopType updateType, eCmdType onUIType = eCmdType.Direct, eModifierKey modifierKey = eModifierKey.None)
	{
		if (PortDllVm.HasHookMethod("RegistInputDoubleClickEvent")) PortDllVm.PrefixByMethod("RegistInputDoubleClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey });
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (!isUIActionEnable(data, onUIType) && IsCombinationPass(data, modifierKey))
			{
				SendMsg(eCmdType, eClickType.DoubleClick, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustDoublePressed, eCmdType.ToString());
		if (onUIType == eCmdType.Direct)
		{
			return;
		}
		_rewirePlayer.AddInputEventDelegate((InputActionEventData data) =>
		{
			if (IsCombinationPass(data, modifierKey) && isUIActionEnable(data, onUIType))
			{
				SendMsg(onUIType, eClickType.DoubleClick, 0f);
			}
		}, updateType, InputActionEventType.ButtonJustDoublePressed, onUIType.ToString());
	
		if (PortDllVm.HasHookMethod("RegistInputDoubleClickEvent")) PortDllVm.PostfixByMethod("RegistInputDoubleClickEvent", this, new object[] { eCmdType, updateType, onUIType, modifierKey }, null);}

	private bool isUIActionEnable(InputActionEventData data, eCmdType onUIType)
	{
		if (PortDllVm.HasHookMethod("isUIActionEnable")) PortDllVm.PrefixByMethod("isUIActionEnable", this, new object[] { data, onUIType });
		if (onUIType != eCmdType.Direct && !data.IsCurrentInputSource(ControllerType.Joystick))
		{
			return EventSystem.current.IsPointerOverGameObject();
		}
		return false;
	}

	private bool IsCombinationPass(InputActionEventData data, eModifierKey modifierKey)
	{
		if (PortDllVm.HasHookMethod("IsCombinationPass")) PortDllVm.PrefixByMethod("IsCombinationPass", this, new object[] { data, modifierKey });
		switch (modifierKey)
		{
		case eModifierKey.None:
			return true;
		case eModifierKey.Alt:
			if (isAltHolding && !data.IsCurrentInputSource(ControllerType.Joystick))
			{
				return true;
			}
			break;
		}
		if (modifierKey == eModifierKey.Ctrl && isCtrlHolding && !data.IsCurrentInputSource(ControllerType.Joystick))
		{
			return true;
		}
		return false;
	}

	private void RegistInputAxisEvent()
	{
		if (PortDllVm.HasHookMethod("RegistInputAxisEvent")) PortDllVm.PrefixByMethod("RegistInputAxisEvent", this, null);
	
		if (PortDllVm.HasHookMethod("RegistInputAxisEvent")) PortDllVm.PostfixByMethod("RegistInputAxisEvent", this, null, null);}

	public void ChangeRuleSet(EInputRuleSets ruleSetsTag, EInputRule ruleTag, bool activeState, bool closeAllBefore)
	{
		if (PortDllVm.HasHookMethod("ChangeRuleSet")) PortDllVm.PrefixByMethod("ChangeRuleSet", this, new object[] { ruleSetsTag, ruleTag, activeState, closeAllBefore });
		if (closeAllBefore)
		{
			if (RadioExerciseInputsActive)
			{
				MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<InputComponent>()?.BlockHeldRadioExerciseJump();
			}
			UseInputSuspended?.Invoke();
			CloseAllSet(ruleSetsTag);
		}
		if (_rewirePlayer != null)
		{
			ControllerMapEnabler.RuleSet ruleSet = _rewirePlayer.controllers.maps.mapEnabler.ruleSets.Find((ControllerMapEnabler.RuleSet item) => item.tag == ruleSetsTag.ToString());
			if (activeState && ruleTag == EInputRule.Rule_Expression)
			{
				SyncExpressionBindings();
			}
			ruleSet.rules.Find((ControllerMapEnabler.Rule rule) => rule.tag == ruleTag.ToString()).enable = activeState;
			if (closeAllBefore & activeState)
			{
				primaryRule = ruleTag;
			}
			SetRadioExerciseRule(ruleSet);
			_rewirePlayer.controllers.maps.mapEnabler.Apply();
			if ((closeAllBefore & activeState) && (ruleTag == EInputRule.Rule_World || ruleTag == EInputRule.Rule_UIBase))
			{
				CaptureHeldGamepadButtons();
			}
			else if (closeAllBefore)
			{
				heldAcrossMapChange.Clear();
				mapChangeFrame = -1;
			}
		}
	
		if (PortDllVm.HasHookMethod("ChangeRuleSet")) PortDllVm.PostfixByMethod("ChangeRuleSet", this, new object[] { ruleSetsTag, ruleTag, activeState, closeAllBefore }, null);}

	public void CloseAllSet(EInputRuleSets ruleSetsTag)
	{
		if (PortDllVm.HasHookMethod("CloseAllSet")) PortDllVm.PrefixByMethod("CloseAllSet", this, new object[] { ruleSetsTag });
		if (_rewirePlayer == null)
		{
			return;
		}
		primaryRule = null;
		_holdTimeDict.Clear();
		_clickDict.Clear();
		foreach (ControllerMapEnabler.Rule item in _rewirePlayer.controllers.maps.mapEnabler.ruleSets.Find((ControllerMapEnabler.RuleSet item) => item.tag == ruleSetsTag.ToString()))
		{
			if (item.enable)
			{
				item.enable = false;
			}
		}
		_rewirePlayer.controllers.maps.mapEnabler.Apply();
	
		if (PortDllVm.HasHookMethod("CloseAllSet")) PortDllVm.PostfixByMethod("CloseAllSet", this, new object[] { ruleSetsTag }, null);}

	internal void ApplyWindowInput(EUIWindowType type)
	{
		if (PortDllVm.HasHookMethod("ApplyWindowInput")) PortDllVm.PrefixByMethod("ApplyWindowInput", this, new object[] { type });
		if (_rewirePlayer != null)
		{
			int num;
			switch (type)
			{
			case EUIWindowType.Expression:
				return;
			default:
				num = 1;
				break;
			case EUIWindowType.None:
				num = 0;
				break;
			}
			EInputRule eInputRule = (EInputRule)num;
			if (primaryRule != eInputRule)
			{
				ChangeRuleSet(EInputRuleSets.RuleSet0, eInputRule, activeState: true, closeAllBefore: true);
			}
			ControllerMapEnabler.Rule rule = _rewirePlayer.controllers.maps.mapEnabler.ruleSets.Find((ControllerMapEnabler.RuleSet set) => set.tag == "RuleSet0").rules.Find((ControllerMapEnabler.Rule rule2) => rule2.tag == "Rule_UISetting");
			bool flag = type == EUIWindowType.Setting;
			if (rule.enable != flag)
			{
				_holdTimeDict.Remove(eCmdType.UIKeyBindReset);
				_clickDict.Remove(eCmdType.UIKeyBindReset);
				ChangeRuleSet(EInputRuleSets.RuleSet0, EInputRule.Rule_UISetting, flag, closeAllBefore: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyWindowInput")) PortDllVm.PostfixByMethod("ApplyWindowInput", this, new object[] { type }, null);}

	private void SendMsg(eCmdType command, eClickType click, float holdTime)
	{
		if (PortDllVm.HasHookMethod("SendMsg")) PortDllVm.PrefixByMethod("SendMsg", this, new object[] { command, click, holdTime });
		if ((FrozedPlayerInput || UIPopRebindView2.InKeyBinding) && click == eClickType.Release && (command == eCmdType.UseItem || command == eCmdType.UseItem2))
		{
			BlockedUseInputReleased?.Invoke(command);
		}
		if (UIPopRebindView2.InKeyBinding || ((mapChangeFrame == Time.frameCount || heldAcrossMapChange.Count > 0) && IgnoreMapTransition(command.ToString())))
		{
			return;
		}
		if (command == eCmdType.Crawl && click == eClickType.Down && ExamPaperView.IsViewingPaper && ActionFromGamepad(command))
		{
			ExamPaperView.HandlePostureBack(this);
		}
		else if (command == eCmdType.Menu && primaryRule == EInputRule.Rule_UIBase)
		{
			UIWindow topInputWindow = SingletonT<UIManager>.Instance.GetTopInputWindow();
			if (click == eClickType.Click && (object)topInputWindow != null && topInputWindow.m_WindowType == EUIWindowType.Menu)
			{
				topInputWindow.UIBack();
			}
		}
		else
		{
			if (ExamPaperView.HandleMenuInput(command, click))
			{
				return;
			}
			if (primaryRule == EInputRule.Rule_UIBase && (command == eCmdType.UIEscape || command == eCmdType.UITabLeft || command == eCmdType.UITabRight || command == eCmdType.UIFastConfirm || command == eCmdType.UIKeyBindReset))
			{
				MsgCenter.Broadcast(100, command, click, holdTime);
			}
			else
			{
				if (FrozedPlayerInput)
				{
					return;
				}
				if (command == eCmdType.UseItem && click == eClickType.Down)
				{
					int primaryPressStartedWithBubbleGum;
					if (MonoSingletonT<UnitManager>.IsSingletonActive())
					{
						Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
						primaryPressStartedWithBubbleGum = ((localPlayer != null && localPlayer.GetComponent<MouthItemUseComponent>()?.currentMouthItem?.UnitSubType == EUnitSubType.BubbleGum) ? 1 : 0);
					}
					else
					{
						primaryPressStartedWithBubbleGum = 0;
					}
					PrimaryPressStartedWithBubbleGum = (byte)primaryPressStartedWithBubbleGum != 0;
				}
				if (artSeatPresses.Count > 0 && ((click == eClickType.Hold) ? artSeatPresses.Contains(command) : artSeatPresses.Remove(command)) && click != eClickType.Down)
				{
					if (PlayerInputContext is DoodleBoardComponent doodleBoardComponent)
					{
						doodleBoardComponent.HandleButton(command, click);
					}
					return;
				}
				IPlayerInputContext playerInputContext = PlayerInputContext;
				if (playerInputContext != null && playerInputContext.HandleButton(command, click))
				{
					if (PlayerInputContext is DoodleBoardComponent && click == eClickType.Down && (command == eCmdType.UseItem || command == eCmdType.UseItem2))
					{
						artSeatPresses.Add(command);
					}
					return;
				}
				if (click == eClickType.Down && (command == eCmdType.UseItem || command == eCmdType.UseItem2) && CanUseItemInput && MonoSingletonT<UnitManager>.IsSingletonActive())
				{
					Unit localPlayer2 = MonoSingletonT<UnitManager>.Instance.localPlayer;
					if (command == eCmdType.UseItem && localPlayer2 != null && localPlayer2.GetComponent<BeCatchedComponent>()?.TryHandlePliersUse() == true)
					{
						return;
					}
					DoodleBoardComponent doodleBoardComponent2 = localPlayer2?.currentSitUnit?.GetComponent<ChairComponent>()?.config?.DrawingBoard;
					if (doodleBoardComponent2 != null && !ActionFromGamepad(command) && doodleBoardComponent2.TryUseFromSeat(localPlayer2, command))
					{
						artSeatPresses.Add(command);
						return;
					}
				}
				if (command == eCmdType.ThrowItem && MonoSingletonT<UnitManager>.IsSingletonActive())
				{
					Unit localPlayer3 = MonoSingletonT<UnitManager>.Instance.localPlayer;
					if (localPlayer3 != null && localPlayer3.GetComponent<BeCatchedComponent>()?.HandleNpcShieldInput(command, click) == true)
					{
						return;
					}
				}
				if (command != eCmdType.Interect1 || click != eClickType.Down || !MonoSingletonT<UnitManager>.IsSingletonActive() || !MonoSingletonT<TargetManager>.IsSingletonActive() || !MonoSingletonT<TargetManager>.Instance.TryShowInteractionRejection())
				{
					MsgCenter.Broadcast(100, command, click, holdTime);
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("SendMsg")) PortDllVm.PostfixByMethod("SendMsg", this, new object[] { command, click, holdTime }, null);}

	private void BroadcastAxisInput(eCmdType commandType, float delta)
	{
		if (PortDllVm.HasHookMethod("BroadcastAxisInput")) PortDllVm.PrefixByMethod("BroadcastAxisInput", this, new object[] { commandType, delta });
		// 触屏注入的电脑方向键（WASD 等价轴）：坐在微机室电脑前即使玩家移动输入被冻结，
		// 也要把 Move* 轴送进 MsgCenter 供 StudentComputerControlComponent 消费；考试答题时仍严格拦截。
		bool allowTouchComputerAxis = IsTouchInjectedAxis && !ExamPaperView.IsViewingPaper
			&& commandType >= eCmdType.MoveForward && commandType <= eCmdType.MoveLeft;
		if (UIPopRebindView2.InKeyBinding
			|| (FrozedPlayerInput && !IsAxisAllowedWhilePlayerInputFrozen(commandType) && !allowTouchComputerAxis))
		{
			return;
		}
		if (PlayerInputContext != null)
		{
			if (CanReadGameplayInput)
			{
				PlayerInputContext.HandleAxis(commandType, delta);
			}
		}
		else
		{
			MsgCenter.Broadcast(150, commandType, delta);
		}
	
		if (PortDllVm.HasHookMethod("BroadcastAxisInput")) PortDllVm.PostfixByMethod("BroadcastAxisInput", this, new object[] { commandType, delta }, null);}

	private bool IsAxisAllowedWhilePlayerInputFrozen(eCmdType commandType)
	{
		if (PortDllVm.HasHookMethod("IsAxisAllowedWhilePlayerInputFrozen")) PortDllVm.PrefixByMethod("IsAxisAllowedWhilePlayerInputFrozen", this, new object[] { commandType });
		if (commandType != eCmdType.RotateCameraX)
		{
			return commandType == eCmdType.RotateCameraY;
		}
		return true;
	}

	protected override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		if (MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			bool flag = MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.Instance.localPlayer != null && MonoSingletonT<UnitManager>.Instance.localPlayer.isActived;
			VoiceManager instance = MonoSingletonT<VoiceManager>.Instance;
			bool isPushToTalkPressed = instance.IsPushToTalkPressed;
			instance.SetPushToTalk(flag && IsMicroActivePressed);
			if (!isPushToTalkPressed && instance.IsPushToTalkPressed)
			{
				QueueInteractionPulse();
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ItemPickup_sfx);
			}
		}
		if (!UIPopRebindView2.InKeyBinding && _rewirePlayer != null)
		{
			isCtrlHolding = _rewirePlayer.GetButton("Ctrl");
			RefreshActiveController();
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}

	private void UpdateControllerType(ControllerType type)
	{
		if (PortDllVm.HasHookMethod("UpdateControllerType")) PortDllVm.PrefixByMethod("UpdateControllerType", this, new object[] { type });
		if (!UIPopRebindView2.InKeyBinding)
		{
			currentControllerType = type;
			MsgCenter.Broadcast(151);
		}
	
		if (PortDllVm.HasHookMethod("UpdateControllerType")) PortDllVm.PostfixByMethod("UpdateControllerType", this, new object[] { type }, null);}

	internal void PlayGamepadPulse(float strength, float duration, bool continuous = false)
	{
		if (PortDllVm.HasHookMethod("PlayGamepadPulse")) PortDllVm.PrefixByMethod("PlayGamepadPulse", this, new object[] { strength, duration, continuous });
		if (currentControllerType != ControllerType.Joystick || strength <= 0f || duration <= 0f)
		{
			return;
		}
		float unscaledTime = Time.unscaledTime;
		if (!(unscaledTime < activePulseEnd) || !(strength < activePulseStrength))
		{
			if (!continuous)
			{
				activePulseStrength = strength;
				activePulseEnd = unscaledTime + duration;
			}
			PlayJoystickVibration(strength, duration);
		}
	
		if (PortDllVm.HasHookMethod("PlayGamepadPulse")) PortDllVm.PostfixByMethod("PlayGamepadPulse", this, new object[] { strength, duration, continuous }, null);}

	public void PlayJoystickVibration(float motorLevel, float duration, bool stopOtherMotors = false, bool allJoysticks = false, int joystickIndex = -1)
	{
		if (PortDllVm.HasHookMethod("PlayJoystickVibration")) PortDllVm.PrefixByMethod("PlayJoystickVibration", this, new object[] { motorLevel, duration, stopOtherMotors, allJoysticks, joystickIndex });
		if (_rewirePlayer == null || _rewirePlayer.controllers.Joysticks.Count <= 0)
		{
			return;
		}
		motorLevel = Mathf.Clamp01(motorLevel);
		if (duration <= 0f)
		{
			StopJoystickVibration(allJoysticks, joystickIndex);
			return;
		}
		if (allJoysticks)
		{
			for (int i = 0; i < _rewirePlayer.controllers.Joysticks.Count; i++)
			{
				SetJoystickVibration(_rewirePlayer.controllers.Joysticks[i], motorLevel, motorLevel, duration, stopOtherMotors);
			}
			return;
		}
		int num = ResolveJoystickIndex(joystickIndex);
		if (num >= 0)
		{
			SetJoystickVibration(_rewirePlayer.controllers.Joysticks[num], motorLevel, motorLevel, duration, stopOtherMotors);
		}
	
		if (PortDllVm.HasHookMethod("PlayJoystickVibration")) PortDllVm.PostfixByMethod("PlayJoystickVibration", this, new object[] { motorLevel, duration, stopOtherMotors, allJoysticks, joystickIndex }, null);}

	public void StopJoystickVibration(bool allJoysticks = false, int joystickIndex = -1)
	{
		if (PortDllVm.HasHookMethod("StopJoystickVibration")) PortDllVm.PrefixByMethod("StopJoystickVibration", this, new object[] { allJoysticks, joystickIndex });
		if (_rewirePlayer == null || _rewirePlayer.controllers.Joysticks.Count <= 0)
		{
			return;
		}
		if (allJoysticks)
		{
			for (int i = 0; i < _rewirePlayer.controllers.Joysticks.Count; i++)
			{
				StopJoystickVibration(_rewirePlayer.controllers.Joysticks[i]);
			}
			return;
		}
		int num = ResolveJoystickIndex(joystickIndex);
		if (num >= 0)
		{
			StopJoystickVibration(_rewirePlayer.controllers.Joysticks[num]);
		}
	
		if (PortDllVm.HasHookMethod("StopJoystickVibration")) PortDllVm.PostfixByMethod("StopJoystickVibration", this, new object[] { allJoysticks, joystickIndex }, null);}

	private int ResolveJoystickIndex(int joystickIndex)
	{
		if (PortDllVm.HasHookMethod("ResolveJoystickIndex")) PortDllVm.PrefixByMethod("ResolveJoystickIndex", this, new object[] { joystickIndex });
		if (_rewirePlayer == null || _rewirePlayer.controllers.Joysticks.Count <= 0)
		{
			return -1;
		}
		if (IsVibrationSupportedJoystick(joystickIndex))
		{
			return joystickIndex;
		}
		if (IsVibrationSupportedJoystick(_lastActiveJoystickIndex))
		{
			return _lastActiveJoystickIndex;
		}
		for (int i = 0; i < _rewirePlayer.controllers.Joysticks.Count; i++)
		{
			if (IsVibrationSupportedJoystick(i))
			{
				return i;
			}
		}
		return -1;
	}

	private bool IsVibrationSupportedJoystick(int joystickIndex)
	{
		if (PortDllVm.HasHookMethod("IsVibrationSupportedJoystick")) PortDllVm.PrefixByMethod("IsVibrationSupportedJoystick", this, new object[] { joystickIndex });
		if (_rewirePlayer == null || joystickIndex < 0 || joystickIndex >= _rewirePlayer.controllers.Joysticks.Count)
		{
			return false;
		}
		Joystick joystick = _rewirePlayer.controllers.Joysticks[joystickIndex];
		if (joystick != null)
		{
			return joystick.vibrationMotorCount > 0;
		}
		return false;
	}

	private void SetJoystickVibration(Joystick joystick, float leftMotorLevel, float rightMotorLevel, float duration, bool stopOtherMotors)
	{
		if (PortDllVm.HasHookMethod("SetJoystickVibration")) PortDllVm.PrefixByMethod("SetJoystickVibration", this, new object[] { joystick, leftMotorLevel, rightMotorLevel, duration, stopOtherMotors });
		if (joystick != null && joystick.vibrationMotorCount > 0)
		{
			if (joystick.vibrationMotorCount == 1)
			{
				joystick.SetVibration(0, Mathf.Max(leftMotorLevel, rightMotorLevel), duration, stopOtherMotors);
				return;
			}
			joystick.SetVibration(0, leftMotorLevel, duration, stopOtherMotors);
			joystick.SetVibration(1, rightMotorLevel, duration, stopOtherMotors: false);
		}
	
		if (PortDllVm.HasHookMethod("SetJoystickVibration")) PortDllVm.PostfixByMethod("SetJoystickVibration", this, new object[] { joystick, leftMotorLevel, rightMotorLevel, duration, stopOtherMotors }, null);}

	private void StopJoystickVibration(Joystick joystick)
	{
		if (PortDllVm.HasHookMethod("StopJoystickVibration")) PortDllVm.PrefixByMethod("StopJoystickVibration", this, new object[] { joystick });
		if (joystick != null && joystick.vibrationMotorCount > 0)
		{
			for (int i = 0; i < joystick.vibrationMotorCount; i++)
			{
				joystick.SetVibration(i, 0f, 0f, stopOtherMotors: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("StopJoystickVibration")) PortDllVm.PostfixByMethod("StopJoystickVibration", this, new object[] { joystick }, null);}

	private void EnsureDefaultKeyboardBinding(eCmdType command, KeyCode key)
	{
		if (PortDllVm.HasHookMethod("EnsureDefaultKeyboardBinding")) PortDllVm.PrefixByMethod("EnsureDefaultKeyboardBinding", this, new object[] { command, key });
		int actionId = ReInput.mapping.GetActionId(command.ToString());
		if (actionId < 0 || GetGameplayKeyBinding(command, out var _) != null)
		{
			return;
		}
		foreach (ControllerMap allMap in _rewirePlayer.controllers.maps.GetAllMaps(ControllerType.Keyboard))
		{
			if (allMap.categoryId != 0)
			{
				continue;
			}
			bool flag = false;
			using (IEnumerator<ActionElementMap> enumerator2 = allMap.ElementMapsWithAction(actionId).GetEnumerator())
			{
				if (enumerator2.MoveNext())
				{
					_ = enumerator2.Current;
					flag = true;
				}
			}
			if (!flag)
			{
				allMap.CreateElementMap(actionId, Pole.Positive, key, ModifierKeyFlags.None);
			}
		}
	
		if (PortDllVm.HasHookMethod("EnsureDefaultKeyboardBinding")) PortDllVm.PostfixByMethod("EnsureDefaultKeyboardBinding", this, new object[] { command, key }, null);}

	private static bool HasMenuShortcut(ControllerMap map, ActionElementMap binding)
	{
		if (PortDllVm.HasHookMethod("HasMenuShortcut")) PortDllVm.PrefixByMethod("HasMenuShortcut", null, new object[] { map, binding });
		if (map == null)
		{
			return false;
		}
		foreach (ActionElementMap elementMap in map.ElementMaps)
		{
			if (elementMap.enabled && elementMap.actionId != binding.actionId && elementMap.CheckForAssignmentConflict(binding))
			{
				return true;
			}
		}
		return false;
	}

	private void SyncMenuBindings(Controller onlyDevice = null)
	{
		if (PortDllVm.HasHookMethod("SyncMenuBindings")) PortDllVm.PrefixByMethod("SyncMenuBindings", this, new object[] { onlyDevice });
		Player.ControllerHelper.MapHelper maps = _rewirePlayer.controllers.maps;
		int actionId = ReInput.mapping.GetActionId("MicroActive");
		foreach (Controller controller in _rewirePlayer.controllers.Controllers)
		{
			if (controller.type == ControllerType.Custom || (onlyDevice != null && controller != onlyDevice))
			{
				continue;
			}
			ControllerMap map = maps.GetMap(controller.type, controller.id, 0, 0);
			ControllerMap map2 = maps.GetMap(controller.type, controller.id, ReInput.mapping.GetMapCategoryId("UIBase"), 0);
			ControllerMap map3 = maps.GetMap(controller.type, controller.id, ReInput.mapping.GetMapCategoryId("UI_Setting"), 0);
			if (controller.type == ControllerType.Joystick && map2 != null && map != null)
			{
				int actionId2 = ReInput.mapping.GetActionId("Menu");
				map2.DeleteElementMapsWithAction(actionId2);
				foreach (ActionElementMap item in map.ElementMapsWithAction(actionId2))
				{
					if (item.enabled && !HasMenuShortcut(map2, item))
					{
						CopyBinding(map2, item);
					}
				}
			}
			string[] microphoneMenuCategories = MicrophoneMenuCategories;
			foreach (string text in microphoneMenuCategories)
			{
				int mapCategoryId = ReInput.mapping.GetMapCategoryId(text);
				if (mapCategoryId < 0)
				{
					continue;
				}
				ControllerMap map4 = maps.GetMap(controller.type, controller.id, mapCategoryId, 0);
				map4?.DeleteElementMapsWithAction(actionId);
				if (map == null)
				{
					continue;
				}
				foreach (ActionElementMap item2 in map.ElementMapsWithAction(actionId))
				{
					if (!item2.enabled)
					{
						continue;
					}
					ControllerMap map5 = ((text == "UIBase") ? map3 : ((text == "UI_Setting") ? map2 : null));
					if (HasMenuShortcut(map4, item2) || HasMenuShortcut(map5, item2))
					{
						continue;
					}
					if (map4 == null)
					{
						maps.AddEmptyMap(controller.type, controller.id, mapCategoryId, 0);
						map4 = maps.GetMap(controller.type, controller.id, mapCategoryId, 0);
						if (map4 == null)
						{
							break;
						}
					}
					CopyBinding(map4, item2);
				}
			}
		}
		maps.mapEnabler.Apply();
	
		if (PortDllVm.HasHookMethod("SyncMenuBindings")) PortDllVm.PostfixByMethod("SyncMenuBindings", this, new object[] { onlyDevice }, null);}

	public void SaveUserBinding(string actionName, ControllerType deviceType)
	{
		if (PortDllVm.HasHookMethod("SaveUserBinding")) PortDllVm.PrefixByMethod("SaveUserBinding", this, new object[] { actionName, deviceType });
		if (actionName == "MicroActive" || (deviceType == ControllerType.Joystick && actionName == "Menu"))
		{
			SyncMenuBindings();
		}
		ReInput.userDataStore?.Save();
	
		if (PortDllVm.HasHookMethod("SaveUserBinding")) PortDllVm.PostfixByMethod("SaveUserBinding", this, new object[] { actionName, deviceType }, null);}

	public void ResetUserInputData(bool fromShortcut = false)
	{
		if (PortDllVm.HasHookMethod("ResetUserInputData")) PortDllVm.PrefixByMethod("ResetUserInputData", this, new object[] { fromShortcut });
		if (!ReInput.isReady || _rewirePlayer == null)
		{
			return;
		}
		Player.ControllerHelper controllers = _rewirePlayer.controllers;
		if (currentControllerType == ControllerType.Joystick)
		{
			Joystick activeGamepad = ActiveGamepad;
			if (activeGamepad == null || controllers.GetController(ControllerType.Joystick, activeGamepad.id) != activeGamepad || (fromShortcut && !_rewirePlayer.IsCurrentInputSource("UIKeyBindReset", activeGamepad)))
			{
				return;
			}
			ResetGameplayBindings(activeGamepad);
		}
		else
		{
			if (fromShortcut && !_rewirePlayer.IsCurrentInputSource("UIKeyBindReset", ControllerType.Keyboard) && !_rewirePlayer.IsCurrentInputSource("UIKeyBindReset", ControllerType.Mouse))
			{
				return;
			}
			ResetGameplayBindings(controllers.Keyboard);
			ResetGameplayBindings(controllers.Mouse);
		}
		MsgCenter.Broadcast(292);
	
		if (PortDllVm.HasHookMethod("ResetUserInputData")) PortDllVm.PostfixByMethod("ResetUserInputData", this, new object[] { fromShortcut }, null);}

	private void ResetGameplayBindings(Controller device)
	{
		if (PortDllVm.HasHookMethod("ResetGameplayBindings")) PortDllVm.PrefixByMethod("ResetGameplayBindings", this, new object[] { device });
		if (device != null)
		{
			_rewirePlayer.controllers.maps.LoadMap(device.type, device.id, 0, 0);
			SyncMenuBindings(device);
			ReInput.userDataStore.SavePlayerData(_rewirePlayer.id);
		}
	
		if (PortDllVm.HasHookMethod("ResetGameplayBindings")) PortDllVm.PostfixByMethod("ResetGameplayBindings", this, new object[] { device }, null);}

	private void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PrefixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime });
		if (cmdType == eCmdType.ShowCursor)
		{
			switch (clickType)
			{
			case eClickType.Hold:
				SetCursorState(CursorLockMode.Confined);
				break;
			case eClickType.Release:
				SetCursorState(CursorLockMode.Locked);
				break;
			}
		}
	
		if (PortDllVm.HasHookMethod("GetCmdInput")) PortDllVm.PostfixByMethod("GetCmdInput", this, new object[] { cmdType, clickType, holdTime }, null);}

	public InputAction GetAction(eCmdType cmdType)
	{
		if (PortDllVm.HasHookMethod("GetAction")) PortDllVm.PrefixByMethod("GetAction", this, new object[] { cmdType });
		InputAction action = ReInput.mapping.GetAction(cmdType.ToString());
		if (action == null)
		{
			return null;
		}
		return action;
	}

	public ActionElementMap GetGameplayKeyBinding(eCmdType command, out Controller controller)
	{
		controller = null;
		InputAction action = GetAction(command);
		if (action == null)
		{
			return null;
		}
		foreach (Controller controller2 in _rewirePlayer.controllers.Controllers)
		{
			if (controller2.type != ControllerType.Keyboard && controller2.type != ControllerType.Mouse)
			{
				continue;
			}
			ControllerMap map = _rewirePlayer.controllers.maps.GetMap(controller2.type, controller2.id, 0, 0);
			if (map == null)
			{
				continue;
			}
			foreach (ActionElementMap item in map.ElementMapsWithAction(action.id))
			{
				if (item.enabled && item.ShowInField(AxisRange.Positive))
				{
					controller = controller2;
					return item;
				}
			}
		}
		return null;
	}

	private void SetRadioExerciseRule(ControllerMapEnabler.RuleSet rules)
	{
		ControllerMapEnabler.Rule rule = rules.Find((ControllerMapEnabler.Rule rule3) => rule3.tag == "Rule_RadioExercise");
		if (rule != null)
		{
			ControllerMapEnabler.Rule rule2 = rule;
			bool flag;
			switch (primaryRule)
			{
			case EInputRule.Rule_World:
			case EInputRule.Rule_Expression:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			rule2.enable = flag && RadioExerciseInputsActive;
		}
	}

	internal void RefreshRadioExerciseBindings()
	{
		if (ReInput.isReady && _rewirePlayer != null)
		{
			if (primaryRule == EInputRule.Rule_Expression)
			{
				MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<InputComponent>()?.BlockHeldRadioExerciseJump();
				SyncExpressionBindings(exerciseOnly: true);
			}
			ControllerMapEnabler mapEnabler = _rewirePlayer.controllers.maps.mapEnabler;
			SetRadioExerciseRule(mapEnabler.ruleSets.Find((ControllerMapEnabler.RuleSet set) => set.tag == "RuleSet0"));
			mapEnabler.Apply();
		}
	}

	private void SyncExpressionBindings(bool exerciseOnly = false)
	{
		if (PortDllVm.HasHookMethod("SyncExpressionBindings")) PortDllVm.PrefixByMethod("SyncExpressionBindings", this, null);
		int mapCategoryId = ReInput.mapping.GetMapCategoryId("UI_Expression");
		if (mapCategoryId < 0)
		{
			return;
		}
		Player.ControllerHelper.MapHelper maps = _rewirePlayer.controllers.maps;
		bool radioExerciseInputsActive = RadioExerciseInputsActive;
		foreach (Controller controller in _rewirePlayer.controllers.Controllers)
		{
			if (controller.type == ControllerType.Custom)
			{
				continue;
			}
			ControllerMap map = maps.GetMap(controller.type, controller.id, 0, 0);
			if (map == null)
			{
				continue;
			}
			ControllerMap map2 = maps.GetMap(controller.type, controller.id, mapCategoryId, 0);
			if (map2 == null)
			{
				maps.AddEmptyMap(controller.type, controller.id, mapCategoryId, 0);
				map2 = maps.GetMap(controller.type, controller.id, mapCategoryId, 0);
				if (map2 == null)
				{
					continue;
				}
			}
			if (!exerciseOnly)
			{
				SyncWheelCommands(map2, map, ExpressionCommands, enable: true);
			}
			SyncWheelCommands(map2, map, RadioExerciseCommands, radioExerciseInputsActive);
		}
	}

	private static void SyncWheelCommands(ControllerMap wheel, ControllerMap gameplay, eCmdType[] commands, bool enable)
	{
		for (int i = 0; i < commands.Length; i++)
		{
			eCmdType eCmdType2 = commands[i];
			int actionId = ReInput.mapping.GetActionId(eCmdType2.ToString());
			wheel.DeleteElementMapsWithAction(actionId);
			if (!enable)
			{
				continue;
			}
			foreach (ActionElementMap item in gameplay.ElementMapsWithAction(actionId))
			{
				if (item.enabled)
				{
					CopyBinding(wheel, item);
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("SyncExpressionBindings")) PortDllVm.PostfixByMethod("SyncExpressionBindings", this, null, null);}

	public static void CopyBinding(ControllerMap target, ActionElementMap source)
	{
		if (PortDllVm.HasHookMethod("CopyBinding")) PortDllVm.PrefixByMethod("CopyBinding", null, new object[] { target, source });
		target.CreateElementMap(GetBindingAssignment(target.controllerType, source));
	
		if (PortDllVm.HasHookMethod("CopyBinding")) PortDllVm.PostfixByMethod("CopyBinding", null, new object[] { target, source }, null);}

	public static ElementAssignment GetBindingAssignment(ControllerType deviceType, ActionElementMap source)
	{
		if (PortDllVm.HasHookMethod("GetBindingAssignment")) PortDllVm.PrefixByMethod("GetBindingAssignment", null, new object[] { deviceType, source });
		return new ElementAssignment(deviceType, source.elementType, source.elementIdentifierId, source.axisRange, source.keyCode, source.modifierKeyFlags, source.actionId, source.axisContribution, source.invert);
	}

	public Sprite GetActionBindedKey(eCmdType cmdType)
	{
		if (PortDllVm.HasHookMethod("GetActionBindedKey")) PortDllVm.PrefixByMethod("GetActionBindedKey", this, new object[] { cmdType });
		if (cmdType == eCmdType.Direct)
		{
			return null;
		}
		return GetActionBindedKey(cmdType.ToString());
	}

	public Sprite GetActionBindedKey(string cmdTypeName)
	{
		if (PortDllVm.HasHookMethod("GetActionBindedKey")) PortDllVm.PrefixByMethod("GetActionBindedKey", this, new object[] { cmdTypeName });
		if (_rewirePlayer == null || !ReInput.isReady)
		{
			return null;
		}
		if (currentControllerType == ControllerType.Joystick)
		{
			ActionElementMap actionElementMap = GamepadBinding(cmdTypeName, worldOnly: false, out var controller);
			if (actionElementMap != null)
			{
				return TryGetGlyphFromActionElementMap(actionElementMap, controller);
			}
			return null;
		}
		if (Enum.TryParse<eCmdType>(cmdTypeName, out var result))
		{
			ActionElementMap gameplayKeyBinding = GetGameplayKeyBinding(result, out var controller2);
			if (gameplayKeyBinding != null)
			{
				return TryGetGlyphFromActionElementMap(gameplayKeyBinding, controller2);
			}
		}
		foreach (ControllerMap allMap in _rewirePlayer.controllers.maps.GetAllMaps(ControllerType.Keyboard))
		{
			foreach (ActionElementMap item in allMap.ElementMapsWithAction(cmdTypeName))
			{
				if (item.actionId == ReInput.mapping.GetActionId(cmdTypeName))
				{
					Controller controller3 = _rewirePlayer.controllers.GetController(ControllerType.Keyboard, allMap.controllerId);
					return TryGetGlyphFromActionElementMap(item, controller3);
				}
			}
		}
		foreach (ControllerMap allMap2 in _rewirePlayer.controllers.maps.GetAllMaps(ControllerType.Mouse))
		{
			foreach (ActionElementMap item2 in allMap2.ElementMapsWithAction(cmdTypeName))
			{
				if (item2.actionId == ReInput.mapping.GetActionId(cmdTypeName))
				{
					Controller controller4 = _rewirePlayer.controllers.GetController(ControllerType.Mouse, allMap2.controllerId);
					return TryGetGlyphFromActionElementMap(item2, controller4);
				}
			}
		}
		return null;
	}

	public static Sprite TryGetGlyphFromActionElementMap(ActionElementMap aem, Controller controller)
	{
		if (PortDllVm.HasHookMethod("TryGetGlyphFromActionElementMap")) PortDllVm.PrefixByMethod("TryGetGlyphFromActionElementMap", null, new object[] { aem, controller });
		object elementIdentifierGlyph = aem.elementIdentifierGlyph;
		if (elementIdentifierGlyph is Sprite result)
		{
			return result;
		}
		ControllerElementIdentifier elementIdentifierById = controller.GetElementIdentifierById(aem.elementIdentifierId);
		if (elementIdentifierById == null)
		{
			return null;
		}
		elementIdentifierGlyph = elementIdentifierById.GetGlyph(aem.axisRange);
		if (elementIdentifierGlyph is Sprite result2)
		{
			return result2;
		}
		if (ReInput.glyphs.glyphProvider == null)
		{
			return null;
		}
		string text = BuildFallbackGlyphKey(elementIdentifierById, aem.axisRange);
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (ReInput.glyphs.glyphProvider.TryGetGlyph(text, out elementIdentifierGlyph) && elementIdentifierGlyph is Sprite result3)
		{
			return result3;
		}
		return null;
	}

	private static string BuildFallbackGlyphKey(ControllerElementIdentifier cei, AxisRange axisRange)
	{
		if (PortDllVm.HasHookMethod("BuildFallbackGlyphKey")) PortDllVm.PrefixByMethod("BuildFallbackGlyphKey", null, new object[] { cei, axisRange });
		string finalGlyphKey = cei.GetFinalGlyphKey(axisRange);
		if (string.IsNullOrEmpty(finalGlyphKey))
		{
			return finalGlyphKey;
		}
		string key = cei.key;
		if (key == null || !key.Contains("_stick/") || key.Contains("button"))
		{
			return finalGlyphKey;
		}
		int num = key.IndexOf("/");
		if (num <= 0)
		{
			return finalGlyphKey;
		}
		string text = key.Substring(0, num);
		if (!finalGlyphKey.StartsWith("controller/"))
		{
			return finalGlyphKey;
		}
		int num2 = finalGlyphKey.IndexOf('/', "controller/".Length);
		if (num2 <= 0)
		{
			return finalGlyphKey;
		}
		return finalGlyphKey.Substring(0, num2 + 1) + text;
	}

	public bool IsCurrentPointOverUI()
	{
		if (PortDllVm.HasHookMethod("IsCurrentPointOverUI")) PortDllVm.PrefixByMethod("IsCurrentPointOverUI", this, null);
		if (EventSystem.current.IsPointerOverGameObject())
		{
			return true;
		}
		return false;
	}

	public void SetCursorState(CursorLockMode mode)
	{
		if (PortDllVm.HasHookMethod("SetCursorState")) PortDllVm.PrefixByMethod("SetCursorState", this, new object[] { mode });
		if (RuntimeDebugPanel.IsOpen)
		{
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			isCursorShowing = true;
			return;
		}
		if (currentControllerType == ControllerType.Joystick)
		{
			Cursor.lockState = CursorLockMode.Locked;
			Cursor.visible = false;
			isCursorShowing = false;
			return;
		}
		if (ShowCursorMode)
		{
			Cursor.lockState = CursorLockMode.None;
			Cursor.visible = true;
			isCursorShowing = true;
			return;
		}
		Cursor.lockState = mode;
		switch (mode)
		{
		case CursorLockMode.Locked:
			Cursor.visible = false;
			isCursorShowing = false;
			break;
		case CursorLockMode.None:
		case CursorLockMode.Confined:
			Cursor.visible = true;
			isCursorShowing = true;
			break;
		}
	
		if (PortDllVm.HasHookMethod("SetCursorState")) PortDllVm.PostfixByMethod("SetCursorState", this, new object[] { mode }, null);}

	private void OnApplicationFocus(bool hasFocus)
	{
		if (PortDllVm.HasHookMethod("OnApplicationFocus")) PortDllVm.PrefixByMethod("OnApplicationFocus", this, new object[] { hasFocus });
		ResetMouseMotion();
		if (RadioExerciseInputsActive)
		{
			MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<InputComponent>()?.BlockHeldRadioExerciseJump();
		}
		if (!hasFocus)
		{
			if (MonoSingletonT<VoiceManager>.IsSingletonActive())
			{
				MonoSingletonT<VoiceManager>.Instance.SetPushToTalk(pressed: false);
			}
			UseInputSuspended?.Invoke();
		}
		ApplicationFocusChanged?.Invoke(hasFocus);
		SingletonT<UIManager>.Instance?.RefreshCursorState();
	
		if (PortDllVm.HasHookMethod("OnApplicationFocus")) PortDllVm.PostfixByMethod("OnApplicationFocus", this, new object[] { hasFocus }, null);}

	private void OnUISubmitting(Player player, GameObject target)
	{
		if (PortDllVm.HasHookMethod("OnUISubmitting")) PortDllVm.PrefixByMethod("OnUISubmitting", this, new object[] { player, target });
		if (player == _rewirePlayer && submitPressedOnGamepad)
		{
			UIAudio.PlayGamepadSubmitSfx(target);
		}
	
		if (PortDllVm.HasHookMethod("OnUISubmitting")) PortDllVm.PostfixByMethod("OnUISubmitting", this, new object[] { player, target }, null);}

	private void CaptureHeldGamepadButtons()
	{
		if (PortDllVm.HasHookMethod("CaptureHeldGamepadButtons")) PortDllVm.PrefixByMethod("CaptureHeldGamepadButtons", this, null);
		heldAcrossMapChange.Clear();
		foreach (Joystick joystick in _rewirePlayer.controllers.Joysticks)
		{
			foreach (ControllerMap map in _rewirePlayer.controllers.maps.GetMaps(ControllerType.Joystick, joystick.id))
			{
				if (!map.enabled)
				{
					continue;
				}
				foreach (ActionElementMap elementMap in map.ElementMaps)
				{
					InputAction action = ReInput.mapping.GetAction(elementMap.actionId);
					if (elementMap.enabled && action != null && action.type == InputActionType.Button && ((action.name == "UISubmit" && elementMap.elementType == ControllerElementType.Button && joystick.GetButtonUpById(elementMap.elementIdentifierId)) || GamepadControlHeld(joystick, elementMap)))
					{
						heldAcrossMapChange.Add((joystick, elementMap, action.name));
					}
				}
			}
		}
		mapChangeFrame = ((currentControllerType == ControllerType.Joystick || heldAcrossMapChange.Count > 0) ? Time.frameCount : (-1));
	
		if (PortDllVm.HasHookMethod("CaptureHeldGamepadButtons")) PortDllVm.PostfixByMethod("CaptureHeldGamepadButtons", this, null, null);}

	private static bool GamepadControlHeld(Joystick pad, ActionElementMap binding)
	{
		if (PortDllVm.HasHookMethod("GamepadControlHeld")) PortDllVm.PrefixByMethod("GamepadControlHeld", null, new object[] { pad, binding });
		if (binding.elementType == ControllerElementType.Button)
		{
			return pad.GetButtonById(binding.elementIdentifierId);
		}
		float axisById = pad.GetAxisById(binding.elementIdentifierId);
		if (binding.axisRange != AxisRange.Negative)
		{
			if (binding.axisRange != AxisRange.Positive)
			{
				return Mathf.Abs(axisById) > 0.1f;
			}
			return axisById > 0.1f;
		}
		return axisById < -0.1f;
	}

	private bool IgnoreMapTransition(string action)
	{
		if (PortDllVm.HasHookMethod("IgnoreMapTransition")) PortDllVm.PrefixByMethod("IgnoreMapTransition", this, new object[] { action });
		if (Time.frameCount == mapChangeFrame)
		{
			return true;
		}
		foreach (var item in heldAcrossMapChange)
		{
			if (item.action == action)
			{
				return true;
			}
		}
		return false;
	}

	private bool SuppressCarriedSubmit(Player player, int actionId)
	{
		if (PortDllVm.HasHookMethod("SuppressCarriedSubmit")) PortDllVm.PrefixByMethod("SuppressCarriedSubmit", this, new object[] { player, actionId });
		if (player != _rewirePlayer || heldAcrossMapChange.Count == 0)
		{
			return false;
		}
		if (player.IsCurrentInputSource(actionId, ControllerType.Keyboard) || player.IsCurrentInputSource(actionId, ControllerType.Mouse))
		{
			return false;
		}
		foreach (var item in heldAcrossMapChange)
		{
			if (item.binding.actionId == actionId)
			{
				return true;
			}
		}
		return false;
	}

	private void OnDisable()
	{
		if (PortDllVm.HasHookMethod("OnDisable")) PortDllVm.PrefixByMethod("OnDisable", this, null);
		pendingItemInteractionPulse = false;
	
		if (PortDllVm.HasHookMethod("OnDisable")) PortDllVm.PostfixByMethod("OnDisable", this, null, null);}

	internal void QueueInteractionPulse()
	{
		if (PortDllVm.HasHookMethod("QueueInteractionPulse")) PortDllVm.PrefixByMethod("QueueInteractionPulse", this, null);
		pendingItemInteractionPulse = true;
	
		if (PortDllVm.HasHookMethod("QueueInteractionPulse")) PortDllVm.PostfixByMethod("QueueInteractionPulse", this, null, null);}

	protected override void OnLateUpdate(float deltaTime)
	{
		if (PortDllVm.HasHookMethod("OnLateUpdate")) PortDllVm.PrefixByMethod("OnLateUpdate", this, new object[] { deltaTime });
		GameObject gameObject = ((currentControllerType != ControllerType.Joystick) ? null : EventSystem.current?.currentSelectedGameObject);
		if (gameObject != lastGamepadSelection)
		{
			lastGamepadSelection = gameObject;
			if (gameObject != null)
			{
				UIAudio.PlayHoverSfx(gameObject);
			}
		}
		for (int num = heldAcrossMapChange.Count - 1; num >= 0; num--)
		{
			(Joystick, ActionElementMap, string) tuple = heldAcrossMapChange[num];
			if (_rewirePlayer.controllers.GetController(ControllerType.Joystick, tuple.Item1.id) != tuple.Item1 || !GamepadControlHeld(tuple.Item1, tuple.Item2))
			{
				heldAcrossMapChange.RemoveAt(num);
			}
		}
		if (pendingItemInteractionPulse)
		{
			pendingItemInteractionPulse = false;
			ConfigManager.CombatFeedbackSetting.itemInteraction.Play();
		}
	
		if (PortDllVm.HasHookMethod("OnLateUpdate")) PortDllVm.PostfixByMethod("OnLateUpdate", this, new object[] { deltaTime }, null);}

	private void RefreshActiveController()
	{
		if (PortDllVm.HasHookMethod("RefreshActiveController")) PortDllVm.PrefixByMethod("RefreshActiveController", this, null);
		if (!Application.isFocused)
		{
			return;
		}
		Player.ControllerHelper controllers = _rewirePlayer.controllers;
		for (int i = 0; i < controllers.Joysticks.Count; i++)
		{
			Joystick joystick = controllers.Joysticks[i];
			bool flag = joystick.GetAnyButtonDown();
			int num = 0;
			while (!flag && num < joystick.axisCount)
			{
				float num2 = Mathf.Abs(joystick.GetAxis(num));
				float num3 = Mathf.Abs(joystick.GetAxisPrev(num));
				flag = num2 > 0.25f && (num3 <= 0.25f || num2 - num3 > 0.025f);
				num++;
			}
			if (flag)
			{
				_lastActiveJoystickIndex = i;
				if (currentControllerType != ControllerType.Joystick || ActiveGamepad != joystick)
				{
					ActiveGamepad = joystick;
					UpdateControllerType(ControllerType.Joystick);
				}
				KeepGamepadControl();
				if (!RuntimeDebugPanel.IsOpen)
				{
					SingletonT<UIManager>.Instance.ActiveSelectObject();
				}
				return;
			}
		}
		if (currentControllerType == ControllerType.Keyboard)
		{
			return;
		}
		bool flag2 = ActiveGamepad != null && controllers.GetController(ControllerType.Joystick, ActiveGamepad.id) != ActiveGamepad;
		if (ActiveGamepad != null && !flag2)
		{
			if (ActiveGamepad.GetAnyButtonUp() || GamepadHoldsDirection("UIHorizontal") || GamepadHoldsDirection("UIVertical"))
			{
				KeepGamepadControl();
				return;
			}
			if (Time.unscaledTime < ignoreKeyboardMouseUntil)
			{
				return;
			}
		}
		Mouse mouse = controllers.Mouse;
		string text;
		if (flag2)
		{
			text = "手柄断开";
		}
		else
		{
			Keyboard keyboard = controllers.Keyboard;
			if (keyboard != null && keyboard.GetAnyButtonDown())
			{
				text = "键盘按下";
			}
			else if (mouse != null && mouse.GetAnyButtonDown())
			{
				text = "鼠标按下";
			}
			else if (mouse != null && Mathf.Abs(mouse.GetAxis(2)) >= 0.01f)
			{
				text = "鼠标滚轮";
			}
			else
			{
				if (mouse == null || !MouseMovedForTakeover(mouse))
				{
					return;
				}
				text = "鼠标移动";
			}
		}
		if (Debug.isDebugBuild && currentControllerType == ControllerType.Joystick && DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("[Input] 手柄切回键鼠：" + text);
		}
		ActiveGamepad = null;
		_lastActiveJoystickIndex = -1;
		UpdateControllerType(ControllerType.Keyboard);
		SingletonT<UIManager>.Instance.RefreshCursorState();
	
		if (PortDllVm.HasHookMethod("RefreshActiveController")) PortDllVm.PostfixByMethod("RefreshActiveController", this, null, null);}

	private bool GamepadHoldsDirection(string action)
	{
		if (PortDllVm.HasHookMethod("GamepadHoldsDirection")) PortDllVm.PrefixByMethod("GamepadHoldsDirection", this, new object[] { action });
		if (Mathf.Abs(_rewirePlayer.GetAxisRaw(action)) > 0.25f)
		{
			return _rewirePlayer.IsCurrentInputSource(action, ActiveGamepad);
		}
		return false;
	}

	private void KeepGamepadControl()
	{
		if (PortDllVm.HasHookMethod("KeepGamepadControl")) PortDllVm.PrefixByMethod("KeepGamepadControl", this, null);
		ignoreKeyboardMouseUntil = Time.unscaledTime + 0.2f;
		ResetMouseMotion();
		if (!RuntimeDebugPanel.IsOpen && (Cursor.visible || Cursor.lockState != CursorLockMode.Locked || isCursorShowing))
		{
			SetCursorState(CursorLockMode.Locked);
		}
	
		if (PortDllVm.HasHookMethod("KeepGamepadControl")) PortDllVm.PostfixByMethod("KeepGamepadControl", this, null, null);}

	private void ResetMouseMotion()
	{
		if (PortDllVm.HasHookMethod("ResetMouseMotion")) PortDllVm.PrefixByMethod("ResetMouseMotion", this, null);
		mouseMotion = Vector2.zero;
		mouseMotionDeadline = 0f;
		ignoreMouseMotionThroughFrame = Time.frameCount + 1;
	
		if (PortDllVm.HasHookMethod("ResetMouseMotion")) PortDllVm.PostfixByMethod("ResetMouseMotion", this, null, null);}

	private bool MouseMovedForTakeover(Mouse mouse)
	{
		if (PortDllVm.HasHookMethod("MouseMovedForTakeover")) PortDllVm.PrefixByMethod("MouseMovedForTakeover", this, new object[] { mouse });
		if (Time.frameCount <= ignoreMouseMotionThroughFrame)
		{
			return false;
		}
		Vector2 vector = new Vector2(mouse.GetAxisRaw(0), mouse.GetAxisRaw(1));
		if (vector == Vector2.zero)
		{
			return false;
		}
		float unscaledTime = Time.unscaledTime;
		if (unscaledTime >= mouseMotionDeadline)
		{
			mouseMotion = Vector2.zero;
			mouseMotionDeadline = unscaledTime + 0.15f;
		}
		mouseMotion += Vector2.ClampMagnitude(vector, 6f);
		return mouseMotion.sqrMagnitude >= 324f;
	}

	private void OnGamepadConnected(ControllerStatusChangedEventArgs args)
	{
		if (PortDllVm.HasHookMethod("OnGamepadConnected")) PortDllVm.PrefixByMethod("OnGamepadConnected", this, new object[] { args });
		if (args.controllerType == ControllerType.Joystick && _rewirePlayer.controllers.GetController(ControllerType.Joystick, args.controllerId) is Joystick joystick)
		{
			UpdateGamepadMaps(joystick);
			SyncMenuBindings();
		}
	
		if (PortDllVm.HasHookMethod("OnGamepadConnected")) PortDllVm.PostfixByMethod("OnGamepadConnected", this, new object[] { args }, null);}

	private void OnDestroy()
	{
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PrefixByMethod("OnDestroy", this, null);
		RewiredStandaloneInputModule.Submitting -= OnUISubmitting;
		if (RewiredStandaloneInputModule.SuppressSubmit == new Func<Player, int, bool>(SuppressCarriedSubmit))
		{
			RewiredStandaloneInputModule.SuppressSubmit = null;
		}
		ReInput.ControllerConnectedEvent -= OnGamepadConnected;
	
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PostfixByMethod("OnDestroy", this, null, null);}

	private void RemoveRetiredBindings()
	{
		if (PortDllVm.HasHookMethod("RemoveRetiredBindings")) PortDllVm.PrefixByMethod("RemoveRetiredBindings", this, null);
		foreach (ControllerMap allMap in _rewirePlayer.controllers.maps.GetAllMaps())
		{
			RemoveRetiredBindings(allMap);
		}
	
		if (PortDllVm.HasHookMethod("RemoveRetiredBindings")) PortDllVm.PostfixByMethod("RemoveRetiredBindings", this, null, null);}

	private static void RemoveRetiredBindings(ControllerMap map)
	{
		if (PortDllVm.HasHookMethod("RemoveRetiredBindings")) PortDllVm.PrefixByMethod("RemoveRetiredBindings", null, new object[] { map });
		List<int> list = new List<int>();
		foreach (ActionElementMap elementMap in map.ElementMaps)
		{
			if (ReInput.mapping.GetAction(elementMap.actionId) == null)
			{
				list.Add(elementMap.id);
			}
		}
		foreach (int item in list)
		{
			map.DeleteElementMap(item);
		}
	
		if (PortDllVm.HasHookMethod("RemoveRetiredBindings")) PortDllVm.PostfixByMethod("RemoveRetiredBindings", null, new object[] { map }, null);}

	private static AxisCalibration GetStickAxis(Joystick joystick, IControllerTemplateAxis templateAxis)
	{
		if (PortDllVm.HasHookMethod("GetStickAxis")) PortDllVm.PrefixByMethod("GetStickAxis", null, new object[] { joystick, templateAxis });
		IControllerElementTarget controllerElementTarget = templateAxis?.source?.fullTarget;
		if (controllerElementTarget == null || !controllerElementTarget.hasTarget || controllerElementTarget.elementType != ControllerElementType.Axis)
		{
			return null;
		}
		int axisIndexById = joystick.GetAxisIndexById(controllerElementTarget.elementIdentifierId);
		if (axisIndexById >= 0)
		{
			return joystick.calibrationMap.GetAxis(axisIndexById);
		}
		return null;
	}

	private static bool HasLegacyStickResponse(AxisCalibration axis, bool isLookStick)
	{
		if (PortDllVm.HasHookMethod("HasLegacyStickResponse")) PortDllVm.PrefixByMethod("HasLegacyStickResponse", null, new object[] { axis, isLookStick });
		bool flag = Mathf.Approximately(axis.deadZone, 0.1f) || Mathf.Approximately(axis.deadZone, isLookStick ? 0.05f : 0.08f);
		if (axis.sensitivityType == AxisSensitivityType.Multiplier)
		{
			if (flag)
			{
				return Mathf.Approximately(axis.sensitivity, 1f);
			}
			return false;
		}
		if ((isLookStick & flag) && axis.sensitivityType == AxisSensitivityType.Power)
		{
			return Mathf.Approximately(axis.sensitivity, 1.5f);
		}
		return false;
	}

	private static bool HasStockStickResponse(AxisCalibration axis)
	{
		if (PortDllVm.HasHookMethod("HasStockStickResponse")) PortDllVm.PrefixByMethod("HasStockStickResponse", null, new object[] { axis });
		AxisCalibrationData data = axis.GetData();
		axis.Reset();
		bool result = data.sensitivityType == axis.sensitivityType && data.sensitivityType != AxisSensitivityType.Curve && Mathf.Approximately(data.sensitivity, axis.sensitivity) && Mathf.Approximately(data.deadZone, axis.deadZone);
		axis.SetData(data);
		return result;
	}

	private static void ApplyStickDefaults(Joystick joystick, IControllerTemplateThumbStick stick, bool isLookStick)
	{
		if (PortDllVm.HasHookMethod("ApplyStickDefaults")) PortDllVm.PrefixByMethod("ApplyStickDefaults", null, new object[] { joystick, stick, isLookStick, allowLegacyLeft });
		AxisCalibration stickAxis = GetStickAxis(joystick, stick?.horizontal);
		AxisCalibration stickAxis2 = GetStickAxis(joystick, stick?.vertical);
		if (stickAxis != null && stickAxis.enabled && stickAxis2 != null && stickAxis2.enabled && ((stickAxis.sensitivityType == stickAxis2.sensitivityType && Mathf.Approximately(stickAxis.deadZone, stickAxis2.deadZone) && HasLegacyStickResponse(stickAxis, isLookStick) && HasLegacyStickResponse(stickAxis2, isLookStick)) || (HasStockStickResponse(stickAxis) && HasStockStickResponse(stickAxis2))))
		{
			float deadZone = (stickAxis2.deadZone = (isLookStick ? 0.01f : 0.02f));
			stickAxis.deadZone = deadZone;
			AxisSensitivityType sensitivityType = (stickAxis2.sensitivityType = AxisSensitivityType.Multiplier);
			stickAxis.sensitivityType = sensitivityType;
			deadZone = (stickAxis2.sensitivity = 1f);
			stickAxis.sensitivity = deadZone;
		}
	
		if (PortDllVm.HasHookMethod("ApplyStickDefaults")) PortDllVm.PostfixByMethod("ApplyStickDefaults", null, new object[] { joystick, stick, isLookStick, allowLegacyLeft }, null);}

	private bool UsesDefaultLookResponse(AxisCalibration axis)
	{
		if (PortDllVm.HasHookMethod("UsesDefaultLookResponse")) PortDllVm.PrefixByMethod("UsesDefaultLookResponse", this, new object[] { axis });
		if (axis != null && axis.enabled && Mathf.Approximately(axis.deadZone, configuredLookDeadZone) && axis.sensitivityType == AxisSensitivityType.Multiplier)
		{
			return Mathf.Approximately(axis.sensitivity, 1f);
		}
		return false;
	}

	private static IControllerTemplateThumbStick GetStick(Joystick joystick, ESettingType type)
	{
		if (PortDllVm.HasHookMethod("GetStick")) PortDllVm.PrefixByMethod("GetStick", null, new object[] { joystick, type });
		IGamepadTemplate gamepadTemplate = joystick?.GetTemplate<IGamepadTemplate>();
		if (type != ESettingType.LeftStickDeadZone)
		{
			return gamepadTemplate?.rightStick;
		}
		return gamepadTemplate?.leftStick;
	}

	internal float GetCurrentStickDeadZonePercent(ESettingType type, float fallback)
	{
		if (PortDllVm.HasHookMethod("GetCurrentStickDeadZonePercent")) PortDllVm.PrefixByMethod("GetCurrentStickDeadZonePercent", this, new object[] { type, fallback });
		IList<Joystick> list = _rewirePlayer?.controllers.Joysticks;
		if (list == null || list.Count == 0)
		{
			return fallback;
		}
		Joystick joystick = ActiveGamepad ?? list[0];
		AxisCalibration stickAxis = GetStickAxis(joystick, GetStick(joystick, type)?.horizontal);
		if (stickAxis == null || !stickAxis.enabled)
		{
			return fallback;
		}
		return Mathf.Clamp(stickAxis.deadZone * 100f, 0.1f, 10f);
	}

	internal void ApplyStickDeadZone(ESettingType type, float radius)
	{
		if (PortDllVm.HasHookMethod("ApplyStickDeadZone")) PortDllVm.PrefixByMethod("ApplyStickDeadZone", this, new object[] { type, radius });
		if (_rewirePlayer == null)
		{
			return;
		}
		foreach (Joystick joystick in _rewirePlayer.controllers.Joysticks)
		{
			SetStickDeadZone(joystick, type, radius);
		}
	
		if (PortDllVm.HasHookMethod("ApplyStickDeadZone")) PortDllVm.PostfixByMethod("ApplyStickDeadZone", this, new object[] { type, radius }, null);}

	private void SetStickDeadZone(Joystick joystick, ESettingType type, float radius)
	{
		if (PortDllVm.HasHookMethod("SetStickDeadZone")) PortDllVm.PrefixByMethod("SetStickDeadZone", this, new object[] { joystick, type, radius });
		IControllerTemplateThumbStick stick = GetStick(joystick, type);
		AxisCalibration stickAxis = GetStickAxis(joystick, stick?.horizontal);
		AxisCalibration stickAxis2 = GetStickAxis(joystick, stick?.vertical);
		if (stickAxis != null && stickAxis.enabled && stickAxis2 != null && stickAxis2.enabled)
		{
			float deadZone = (stickAxis2.deadZone = radius);
			stickAxis.deadZone = deadZone;
			if (type == ESettingType.RightStickDeadZone)
			{
				configuredLookDeadZone = radius;
			}
		}
	
		if (PortDllVm.HasHookMethod("SetStickDeadZone")) PortDllVm.PostfixByMethod("SetStickDeadZone", this, new object[] { joystick, type, radius }, null);}

	internal float GetGamepadLookGain(eCmdType command)
	{
		if (PortDllVm.HasHookMethod("GetGamepadLookGain")) PortDllVm.PrefixByMethod("GetGamepadLookGain", this, new object[] { command });
		string actionName = ((command == eCmdType.RotateCameraX) ? "RotateCameraX" : "RotateCameraY");
		IList<InputActionSourceData> currentInputSources = _rewirePlayer.GetCurrentInputSources(actionName);
		for (int i = 0; i < currentInputSources.Count; i++)
		{
			InputActionSourceData inputActionSourceData = currentInputSources[i];
			if (!(inputActionSourceData.controller is Joystick joystick) || inputActionSourceData.actionElementMap.elementType != ControllerElementType.Axis)
			{
				continue;
			}
			IControllerTemplateThumbStick controllerTemplateThumbStick = joystick.GetTemplate<IGamepadTemplate>()?.rightStick;
			if (controllerTemplateThumbStick == null || !UsesDefaultLookResponse(GetStickAxis(joystick, controllerTemplateThumbStick.horizontal)) || !UsesDefaultLookResponse(GetStickAxis(joystick, controllerTemplateThumbStick.vertical)))
			{
				continue;
			}
			int elementIdentifierId = inputActionSourceData.actionElementMap.elementIdentifierId;
			if (elementIdentifierId == controllerTemplateThumbStick.horizontal.source.fullTarget.elementIdentifierId || elementIdentifierId == controllerTemplateThumbStick.vertical.source.fullTarget.elementIdentifierId)
			{
				float num = Mathf.Pow(controllerTemplateThumbStick.value.magnitude, 0.5f);
				float num2 = Mathf.Abs(joystick.GetAxisById(elementIdentifierId));
				if (!(num * num2 > 1f))
				{
					return num;
				}
				return 1f / num2;
			}
		}
		return 1f;
	}

	private void UpdateGamepadMaps(Joystick joystick)
	{
		if (PortDllVm.HasHookMethod("UpdateGamepadMaps")) PortDllVm.PrefixByMethod("UpdateGamepadMaps", this, new object[] { joystick });
		IGamepadTemplate template = joystick.GetTemplate<IGamepadTemplate>();
		string text = null;
		bool checkedFirstLayout = false;
		if (template != null)
		{
			ApplyStickDefaults(joystick, template.leftStick, isLookStick: false);
			ApplyStickDefaults(joystick, template.rightStick, isLookStick: true);
			if (SettingManager.TryReadStickDeadZone(ESettingType.LeftStickDeadZone, out var percent))
			{
				SetStickDeadZone(joystick, ESettingType.LeftStickDeadZone, percent * 0.01f);
			}
			if (SettingManager.TryReadStickDeadZone(ESettingType.RightStickDeadZone, out var percent2))
			{
				SetStickDeadZone(joystick, ESettingType.RightStickDeadZone, percent2 * 0.01f);
			}
			int num = 0;
			foreach (Joystick joystick2 in _rewirePlayer.controllers.Joysticks)
			{
				if (joystick2 == joystick)
				{
					break;
				}
				if (joystick2.hardwareTypeGuid == joystick.hardwareTypeGuid && (joystick.hardwareTypeGuid != Guid.Empty || joystick2.hardwareIdentifier == joystick.hardwareIdentifier))
				{
					num++;
				}
			}
			string arg = ((joystick.hardwareTypeGuid == Guid.Empty) ? joystick.hardwareIdentifier : joystick.hardwareTypeGuid.ToString());
			string text2 = $"{_rewirePlayer.id}.{arg}.{num}";
			checkedFirstLayout = PlayerPrefs.HasKey("WorldGamepadLayout.v2." + text2);
			text = "WorldGamepadLayout.v4." + text2;
		}
		bool flag = text != null && !PlayerPrefs.HasKey(text);
		bool flag2 = false;
		foreach (ControllerMap map in _rewirePlayer.controllers.maps.GetMaps(ControllerType.Joystick, joystick.id))
		{
			RemoveRetiredBindings(map);
			ControllerMap controllerMapInstance = ReInput.mapping.GetControllerMapInstance(joystick, map.categoryId, map.layoutId);
			if (controllerMapInstance == null)
			{
				continue;
			}
			if (map.categoryId == 0)
			{
				if (flag && map.layoutId == 0)
				{
					IControllerElementTarget controllerElementTarget = template.rightStick?.press?.source?.target;
					UpgradeDefaultGamepadButtons(map, controllerMapInstance, checkedFirstLayout, (controllerElementTarget != null && controllerElementTarget.hasTarget) ? controllerElementTarget.elementIdentifierId : (-1));
					flag2 = true;
				}
				foreach (ActionElementMap elementMap in controllerMapInstance.ElementMaps)
				{
					if (!map.ContainsAction(elementMap.actionId) && !map.DoesElementAssignmentConflict(elementMap))
					{
						CopyBinding(map, elementMap);
					}
				}
				continue;
			}
			map.ClearElementMaps();
			foreach (ActionElementMap elementMap2 in controllerMapInstance.ElementMaps)
			{
				CopyBinding(map, elementMap2);
			}
		}
		if (flag2)
		{
			ReInput.userDataStore.SavePlayerData(_rewirePlayer.id);
			PlayerPrefs.SetInt(text, 1);
			PlayerPrefs.Save();
		}
	
		if (PortDllVm.HasHookMethod("UpdateGamepadMaps")) PortDllVm.PostfixByMethod("UpdateGamepadMaps", this, new object[] { joystick }, null);}

	private static ActionElementMap SingleBinding(ControllerMap map, string action)
	{
		if (PortDllVm.HasHookMethod("SingleBinding")) PortDllVm.PrefixByMethod("SingleBinding", null, new object[] { map, action });
		ActionElementMap actionElementMap = null;
		foreach (ActionElementMap item in map.ElementMapsWithAction(action))
		{
			if (!item.enabled || actionElementMap != null)
			{
				return null;
			}
			actionElementMap = item;
		}
		return actionElementMap;
	}

	private static void UpgradeDefaultGamepadButtons(ControllerMap map, ControllerMap defaults, bool checkedFirstLayout, int oldVoiceElement)
	{
		if (PortDllVm.HasHookMethod("UpgradeDefaultGamepadButtons")) PortDllVm.PrefixByMethod("UpgradeDefaultGamepadButtons", null, new object[] { map, defaults, checkedFirstLayout, oldVoiceElement });
		bool flag = UpgradeButtonGroup(map, defaults, (eCmdType.UseItem, eCmdType.Interect1), (eCmdType.ThrowItem, eCmdType.UseItem), (eCmdType.Crawl, eCmdType.ThrowItem), (eCmdType.Jump, eCmdType.Crawl), (eCmdType.Interect1, eCmdType.Jump));
		UpgradeButtonGroup(map, defaults, (eCmdType.Jump, eCmdType.Interect1), (eCmdType.Interect1, eCmdType.Jump));
		if (!checkedFirstLayout || flag)
		{
			ActionElementMap actionElementMap = SingleBinding(map, "MicroActive");
			ActionElementMap actionElementMap2 = SingleBinding(defaults, "MicroActive");
			if (actionElementMap != null && actionElementMap2 != null && oldVoiceElement >= 0 && actionElementMap.elementIdentifierId == oldVoiceElement && !map.DoesElementAssignmentConflict(actionElementMap2))
			{
				map.DeleteElementMap(actionElementMap.id);
				CopyBinding(map, actionElementMap2);
			}
		}
	
		if (PortDllVm.HasHookMethod("UpgradeDefaultGamepadButtons")) PortDllVm.PostfixByMethod("UpgradeDefaultGamepadButtons", null, new object[] { map, defaults, checkedFirstLayout, oldVoiceElement }, null);}

	private static bool UpgradeButtonGroup(ControllerMap map, ControllerMap defaults, params (eCmdType action, eCmdType oldPosition)[] moves)
	{
		HashSet<int> hashSet = new HashSet<int>();
		List<ActionElementMap> list = new List<ActionElementMap>();
		for (int i = 0; i < moves.Length; i++)
		{
			(eCmdType, eCmdType) tuple = moves[i];
			ActionElementMap actionElementMap = SingleBinding(map, tuple.Item1.ToString());
			ActionElementMap actionElementMap2 = SingleBinding(defaults, tuple.Item2.ToString());
			ActionElementMap actionElementMap3 = SingleBinding(defaults, tuple.Item1.ToString());
			if (actionElementMap == null || actionElementMap2 == null || actionElementMap3 == null || actionElementMap.elementIdentifierId != actionElementMap2.elementIdentifierId)
			{
				return false;
			}
			hashSet.Add(actionElementMap.id);
			list.Add(actionElementMap3);
		}
		foreach (ActionElementMap other in map.ElementMaps)
		{
			if (!hashSet.Contains(other.id) && list.Exists((ActionElementMap next) => next.CheckForAssignmentConflict(other)))
			{
				return false;
			}
		}
		foreach (int item in hashSet)
		{
			map.DeleteElementMap(item);
		}
		foreach (ActionElementMap item2 in list)
		{
			CopyBinding(map, item2);
		}
		return true;
	}

	internal static string BindingLabel(eCmdType action, bool gamepad, string defaultKey)
	{
		if (PortDllVm.HasHookMethod("BindingLabel")) PortDllVm.PrefixByMethod("BindingLabel", null, new object[] { action, gamepad, defaultKey });
		if (!gamepad)
		{
			return defaultKey;
		}
		return action switch
		{
			eCmdType.Crawl => "Action_Gamepad_Posture", 
			eCmdType.Jump => "Action_Gamepad_Jump", 
			_ => defaultKey, 
		};
	}

	internal ActionElementMap GamepadBinding(string action, bool worldOnly, out Controller controller)
	{
		controller = ActiveGamepad;
		if (controller == null)
		{
			return null;
		}
		ActionElementMap actionElementMap = null;
		foreach (ControllerMap map in _rewirePlayer.controllers.maps.GetMaps(controller.type, controller.id))
		{
			if (worldOnly && map.categoryId != 0)
			{
				continue;
			}
			foreach (ActionElementMap item in map.ElementMapsWithAction(action))
			{
				if (item.enabled)
				{
					if (map.enabled | worldOnly)
					{
						return item;
					}
					if (actionElementMap == null)
					{
						actionElementMap = item;
					}
				}
			}
		}
		return actionElementMap;
	}

	internal static Sprite GetMoveStickGlyph(Controller controller, ActionElementMap binding, out string name)
	{
		string fallbackName = controller.GetTemplate<IGamepadTemplate>()?.leftStick?.descriptiveName ?? "LS";
		return GetControlGroupGlyph(controller, binding, "left_stick", fallbackName, out name);
	}

	internal static Sprite GetControlGroupGlyph(Controller controller, ActionElementMap binding, string templateKey, string fallbackName, out string name)
	{
		ControllerElementIdentifier controllerElementIdentifier = controller.GetElementById(binding.elementIdentifierId)?.compoundElement?.elementIdentifier;
		name = controllerElementIdentifier?.get_name() ?? fallbackName;
		if (controllerElementIdentifier?.glyph is Sprite result)
		{
			return result;
		}
		string text;
		switch (controllerElementIdentifier?.key)
		{
		default:
			text = templateKey;
			break;
		case "left_stick":
		case "right_stick":
		case "dpad":
			text = controllerElementIdentifier.key;
			break;
		}
		string text2 = text;
		IGlyphProvider glyphProvider = ReInput.glyphs.glyphProvider;
		if (glyphProvider == null || !glyphProvider.TryGetGlyph("controller/template/gamepad/" + text2, out var result2))
		{
			return null;
		}
		return result2 as Sprite;
	}

	// ===== Android 移植补丁：触屏注入入口 =====
	internal bool IsTouchInjectedAxis { get; private set; }

	public void TouchBroadcastAxis(eCmdType command, float delta)
	{
		if (PortDllVm.HasHookMethod("TouchBroadcastAxis")) PortDllVm.PrefixByMethod("TouchBroadcastAxis", this, new object[] { command, delta });
		IsTouchInjectedAxis = true;
		try
		{
			BroadcastAxisInput(command, delta);
		}
		finally
		{
			IsTouchInjectedAxis = false;
		}
	
		if (PortDllVm.HasHookMethod("TouchBroadcastAxis")) PortDllVm.PostfixByMethod("TouchBroadcastAxis", this, new object[] { command, delta }, null);}

	public void TouchSendMsg(eCmdType command, eClickType click, float holdTime)
	{
		if (PortDllVm.HasHookMethod("TouchSendMsg")) PortDllVm.PrefixByMethod("TouchSendMsg", this, new object[] { command, click, holdTime });
		SendMsg(command, click, holdTime);
	
		if (PortDllVm.HasHookMethod("TouchSendMsg")) PortDllVm.PostfixByMethod("TouchSendMsg", this, new object[] { command, click, holdTime }, null);}
}
