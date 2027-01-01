using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;

public class UIKeyBindCell : UILableCtrl
{
	public eCmdType cmdType;

	public UILableCtrl keyBindCtrl;

	private InputAction bindInputAction;

	public GameObject resetButton;

	[SerializeField]
	private Text boundKeyName;

	protected override void Initialize()
	{
		base.Initialize();
		keyBindCtrl?.SetOnClick(OnBindClick);
	}

	protected override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register(292, updateKeyShow);
	}

	protected override void OnPassive()
	{
		MsgCenter.UnRegister(292, this);
	}

	public void UpdateCmdType(eCmdType type)
	{
		cmdType = type;
		updateKeyShow();
		AllowKeyBind(cmdType != eCmdType.MoveStick);
	}

	private void updateKeyShow()
	{
		string text = null;
		Sprite sprite;
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			ActionElementMap actionElementMap = MonoSingletonT<InputManager>.Instance.GamepadBinding(cmdType.ToString(), worldOnly: true, out var controller);
			text = actionElementMap?.elementIdentifierName;
			sprite = ((cmdType != eCmdType.MoveStick || actionElementMap == null) ? ((actionElementMap == null) ? null : InputManager.TryGetGlyphFromActionElementMap(actionElementMap, controller)) : InputManager.GetMoveStickGlyph(controller, actionElementMap, out text));
		}
		else
		{
			ActionElementMap gameplayKeyBinding = MonoSingletonT<InputManager>.Instance.GetGameplayKeyBinding(cmdType, out var controller2);
			sprite = ((gameplayKeyBinding == null) ? null : InputManager.TryGetGlyphFromActionElementMap(gameplayKeyBinding, controller2));
			text = gameplayKeyBinding?.elementIdentifierName;
		}
		keyBindCtrl.SetIcon(sprite);
		keyBindCtrl.ShowIcon(sprite != null);
		boundKeyName.text = text;
		boundKeyName.gameObject.SetActive(sprite == null && !string.IsNullOrEmpty(text));
		bindInputAction = MonoSingletonT<InputManager>.Instance.GetAction(cmdType);
		if (bindInputAction != null)
		{
			keyBindCtrl.m_TextName.SetTextKey(InputManager.BindingLabel(cmdType, InputManager.currentControllerType == ControllerType.Joystick, bindInputAction.descriptiveName));
		}
	}

	public void AllowKeyBind(bool allow)
	{
		keyBindCtrl.SetSelectableActive(allow);
		resetButton.SetActive(allow);
	}

	public void OnBindClick(UILableCtrl ctrl)
	{
		UIPopRebindView2.ShowRebind(cmdType, updateKeyShow);
	}

	public void OnClickReset()
	{
		if (!ReInput.isReady)
		{
			return;
		}
		Player player = ReInput.players.GetPlayer(0);
		int actionId = ReInput.mapping.GetActionId(cmdType.ToString());
		if (player == null || actionId < 0)
		{
			return;
		}
		List<(ControllerMap, ControllerMap)> list = new List<(ControllerMap, ControllerMap)>();
		bool flag = InputManager.currentControllerType == ControllerType.Joystick;
		foreach (Controller controller in player.controllers.Controllers)
		{
			bool num;
			if (!flag)
			{
				if (controller.type == ControllerType.Keyboard)
				{
					goto IL_009b;
				}
				num = controller.type != ControllerType.Mouse;
			}
			else
			{
				num = controller != MonoSingletonT<InputManager>.Instance.ActiveGamepad;
			}
			if (num)
			{
				continue;
			}
			goto IL_009b;
			IL_009b:
			ControllerMap map = player.controllers.maps.GetMap(controller.type, controller.id, 0, 0);
			ControllerMap controllerMapInstance = ReInput.mapping.GetControllerMapInstance(controller, 0, 0);
			if (map == null || controllerMapInstance == null)
			{
				continue;
			}
			foreach (ActionElementMap item in controllerMapInstance.ElementMapsWithAction(actionId))
			{
				ElementAssignment bindingAssignment = InputManager.GetBindingAssignment(controller.type, item);
				if (UI_KeyBindSettingContainer.BindingConflicts(player, controller, cmdType, bindingAssignment, out var occupiedBy))
				{
					string occupiedKey = UIPopRebindView2.DescribeOccupiedBinding(item.elementIdentifierName, occupiedBy);
					UIPopRebindView2.ShowRebind(cmdType, updateKeyShow, occupiedKey);
					return;
				}
			}
			list.Add((map, controllerMapInstance));
		}
		foreach (var (controllerMap, controllerMap2) in list)
		{
			controllerMap.DeleteElementMapsWithAction(actionId);
			foreach (ActionElementMap item2 in controllerMap2.ElementMapsWithAction(actionId))
			{
				InputManager.CopyBinding(controllerMap, item2);
			}
		}
		MonoSingletonT<InputManager>.Instance.SaveUserBinding(cmdType.ToString(), InputManager.currentControllerType);
		updateKeyShow();
		MsgCenter.Broadcast(292);
	}
}
