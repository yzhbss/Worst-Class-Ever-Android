using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UI_KeyBindSettingContainer : UI_SettingPanel
{
	[Flags]
	private enum InputContext
	{
		None = 0,
		Student = 1,
		Teacher = 2,
		Gameplay = Student | Teacher
	}

	[CompilerGenerated]
	private sealed class _003CGetBindings_003Ed__15 : IEnumerable<(eCmdType command, InputContext context, ActionElementMap element)>, IEnumerable, IEnumerator<(eCmdType command, InputContext context, ActionElementMap element)>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private (eCmdType command, InputContext context, ActionElementMap element) _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private Player player;

		public Player _003C_003E3__player;

		private Controller device;

		public Controller _003C_003E3__device;

		private IEnumerator<ActionElementMap> _003C_003E7__wrap1;

		(eCmdType command, InputContext context, ActionElementMap element) IEnumerator<(eCmdType command, InputContext context, ActionElementMap element)>.Current
		{
			[DebuggerHidden]
			get
			{
				return System_002ECollections_002EGeneric_002EIEnumerator_003C_0028eCmdTypecommand_002CUI_KeyBindSettingContainer_002EInputContextcontext_002CRewired_002EActionElementMapelement_0029_003E_002Eget_Current();
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CGetBindings_003Ed__15(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if (num == -3 || num == 1)
			{
				try
				{
				}
				finally
				{
					_003C_003Em__Finally1();
				}
			}
		}

		private bool MoveNext()
		{
			try
			{
				switch (_003C_003E1__state)
				{
				default:
					return false;
				case 0:
				{
					_003C_003E1__state = -1;
					ControllerMap map = player.controllers.maps.GetMap(device.type, device.id, 0, 0);
					if (map == null)
					{
						return false;
					}
					_003C_003E7__wrap1 = map.ElementMaps.GetEnumerator();
					_003C_003E1__state = -3;
					break;
				}
				case 1:
					_003C_003E1__state = -3;
					break;
				}
				while (_003C_003E7__wrap1.MoveNext())
				{
					ActionElementMap current = _003C_003E7__wrap1.Current;
					if (!current.enabled)
					{
						continue;
					}
					InputAction action = ReInput.mapping.GetAction(current.actionId);
					if (action != null && Enum.TryParse<eCmdType>(action.name, out var result))
					{
						InputContext bindingContext = GetBindingContext(result);
						if (bindingContext != InputContext.None)
						{
							_003C_003E2__current = (command: result, context: bindingContext, element: current);
							_003C_003E1__state = 1;
							return true;
						}
					}
				}
				_003C_003Em__Finally1();
				_003C_003E7__wrap1 = null;
				return false;
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			_003C_003E1__state = -1;
			if (_003C_003E7__wrap1 != null)
			{
				_003C_003E7__wrap1.Dispose();
			}
		}

		[DebuggerHidden]
		private (eCmdType command, InputContext context, ActionElementMap element) System_002ECollections_002EGeneric_002EIEnumerator_003C_0028eCmdTypecommand_002CUI_KeyBindSettingContainer_002EInputContextcontext_002CRewired_002EActionElementMapelement_0029_003E_002Eget_Current()
		{
			return _003C_003E2__current;
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<(eCmdType command, InputContext context, ActionElementMap element)> IEnumerable<(eCmdType command, InputContext context, ActionElementMap element)>.GetEnumerator()
		{
			_003CGetBindings_003Ed__15 obj;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				obj = this;
			}
			else
			{
				obj = new _003CGetBindings_003Ed__15(0);
			}
			obj.player = _003C_003E3__player;
			obj.device = _003C_003E3__device;
			return obj;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<(eCmdType, InputContext, ActionElementMap)>)this).GetEnumerator();
		}
	}

	public UILableListCtrl keyBindList;

	public List<eCmdType> keyBoardCmds;

	public List<eCmdType> joyStickCmds;

	protected override void Initialize()
	{
		base.Initialize();
	}

	protected override void OnActive()
	{
		base.OnActive();
		RegisterAction();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		UnregisterAction();
	}

	public void RegisterAction()
	{
		MsgCenter.Register(151, RefreshControls);
		MsgCenter.Register(292, RefreshControls);
	}

	public void UnregisterAction()
	{
		MsgCenter.UnRegister(151, this);
		MsgCenter.UnRegister(292, this);
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
		keyBindList.Clear();
	}

	public override void SetInfo()
	{
		RefreshKeyBindList();
	}

	public void OnClickResetAll()
	{
		if (ReInput.isReady)
		{
			MonoSingletonT<InputManager>.Instance.ResetUserInputData();
		}
	}

	private void RefreshControls()
	{
		UIManager instance = SingletonT<UIManager>.Instance;
		UIWindow topInputWindow = instance.GetTopInputWindow();
		GameObject gameObject = ((topInputWindow != null && topInputWindow.m_WindowType != EUIWindowType.Setting) ? instance.GetSavedSelection(EUIWindowType.Setting) : EventSystem.current?.currentSelectedGameObject);
		UIKeyBindCell uIKeyBindCell = ((gameObject != null) ? gameObject.GetComponentInParent<UIKeyBindCell>() : null);
		int num;
		int num2;
		if (uIKeyBindCell != null)
		{
			num = (uIKeyBindCell.transform.IsChildOf(base.transform) ? 1 : 0);
			if (num != 0)
			{
				num2 = (int)uIKeyBindCell.cmdType;
				goto IL_007e;
			}
		}
		else
		{
			num = 0;
		}
		num2 = 0;
		goto IL_007e;
		IL_007e:
		eCmdType eCmdType2 = (eCmdType)num2;
		bool flag = num != 0 && gameObject == uIKeyBindCell.resetButton;
		RefreshKeyBindList();
		RebuildNavigation();
		if (num == 0)
		{
			return;
		}
		foreach (UILableCtrl lable in keyBindList.m_Lables)
		{
			if (lable is UIKeyBindCell uIKeyBindCell2 && uIKeyBindCell2.cmdType == eCmdType2)
			{
				GameObject gameObject2 = (flag ? uIKeyBindCell2.resetButton : uIKeyBindCell2.keyBindCtrl.gameObject);
				Selectable component = gameObject2.GetComponent<Selectable>();
				if (component != null && component.isActiveAndEnabled && component.interactable)
				{
					SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.Setting, gameObject2);
					return;
				}
			}
		}
		if (base.FirstNavigationControl != null)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.Setting, base.FirstNavigationControl.gameObject);
		}
	}

	private void RefreshKeyBindList()
	{
		List<eCmdType> list = ((InputManager.currentControllerType == ControllerType.Joystick) ? joyStickCmds : keyBoardCmds);
		if (!keyBindList.usePrefabAsFirster && keyBindList.m_LablePrefab.GetVisible())
		{
			keyBindList.m_LablePrefab.SetVisible(value: false);
		}
		for (int i = list.Count; i < keyBindList.GetLength(); i++)
		{
			if (keyBindList.m_Lables[i].GetVisible())
			{
				keyBindList.m_Lables[i].SetVisible(value: false);
			}
		}
		HashSet<eCmdType> conflictCmds = GetConflictCmds(list);
		for (int j = 0; j < list.Count; j++)
		{
			UIKeyBindCell uIKeyBindCell = keyBindList.GetCtrlByIdx(j) as UIKeyBindCell;
			if (!(uIKeyBindCell == null))
			{
				if (!uIKeyBindCell.GetVisible())
				{
					uIKeyBindCell.SetVisible(value: true);
				}
				uIKeyBindCell.UpdateCmdType(list[j]);
				uIKeyBindCell.SetLocked(conflictCmds.Contains(list[j]));
			}
		}
	}

	private static InputContext GetBindingContext(eCmdType cmd)
	{
		switch (cmd)
		{
		case eCmdType.Ctrl:
		case eCmdType.Crawl:
		case eCmdType.ShowAnimations:
			return InputContext.Student;
		case eCmdType.Jump:
		case eCmdType.RadioExerciseUp:
		case eCmdType.RadioExerciseDown:
		case eCmdType.RadioExerciseLeft:
		case eCmdType.RadioExerciseRight:
			return InputContext.Gameplay;
		case eCmdType.Sprint:
		case eCmdType.ToggleFlashlight:
			return InputContext.Teacher;
		case eCmdType.Interect1:
		case eCmdType.Menu:
		case eCmdType.MoveForward:
		case eCmdType.MoveBack:
		case eCmdType.MoveLeft:
		case eCmdType.MoveRight:
		case eCmdType.RotateCameraX:
		case eCmdType.RotateCameraY:
		case eCmdType.ShowCursor:
		case eCmdType.ThrowItem:
		case eCmdType.UseItem:
		case eCmdType.MicroActive:
		case eCmdType.UseItem2:
			return InputContext.Gameplay;
		default:
			return InputContext.None;
		}
	}

	[IteratorStateMachine(typeof(_003CGetBindings_003Ed__15))]
	private static IEnumerable<(eCmdType command, InputContext context, ActionElementMap element)> GetBindings(Player player, Controller device)
	{
		//yield-return decompiler failed: Could not find currentField
		return new _003CGetBindings_003Ed__15(-2)
		{
			_003C_003E3__player = player,
			_003C_003E3__device = device
		};
	}

	public static bool BindingConflicts(Player player, Controller device, eCmdType command, ElementAssignment assignment)
	{
		eCmdType occupiedBy;
		return BindingConflicts(player, device, command, assignment, out occupiedBy);
	}

	public static bool BindingConflicts(Player player, Controller device, eCmdType command, ElementAssignment assignment, out eCmdType occupiedBy)
	{
		InputContext bindingContext = GetBindingContext(command);
		foreach (var binding in GetBindings(player, device))
		{
			if (binding.command != command && (binding.context & bindingContext) != InputContext.None && binding.element.CheckForAssignmentConflict(assignment))
			{
				(occupiedBy, _, _) = binding;
				return true;
			}
		}
		occupiedBy = eCmdType.Direct;
		return false;
	}

	private HashSet<eCmdType> GetConflictCmds(List<eCmdType> displayed)
	{
		HashSet<eCmdType> hashSet = new HashSet<eCmdType>();
		if (!ReInput.isReady || displayed == null)
		{
			return hashSet;
		}
		Player player = ReInput.players.GetPlayer(0);
		if (player == null)
		{
			return hashSet;
		}
		bool flag = InputManager.currentControllerType == ControllerType.Joystick;
		foreach (Controller controller in player.controllers.Controllers)
		{
			bool num;
			if (!flag)
			{
				if (controller.type == ControllerType.Keyboard)
				{
					goto IL_007e;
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
			goto IL_007e;
			IL_007e:
			List<(eCmdType, InputContext, ActionElementMap)> list = new List<(eCmdType, InputContext, ActionElementMap)>();
			foreach (var (eCmdType2, inputContext, actionElementMap) in GetBindings(player, controller))
			{
				foreach (var item in list)
				{
					if (item.Item1 != eCmdType2 && (item.Item2 & inputContext) != InputContext.None && item.Item3.CheckForAssignmentConflict(actionElementMap))
					{
						hashSet.Add(item.Item1);
						hashSet.Add(eCmdType2);
					}
				}
				list.Add((eCmdType2, inputContext, actionElementMap));
			}
		}
		return hashSet;
	}
}
