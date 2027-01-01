using Rewired;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
	[AddComponentMenu("UI/InputFieldEx", 12)]
	public class InputFieldEx : InputField
	{
		[SerializeField]
		private bool gamepadTextEntry;

		private bool UseGamepadKeyboard
		{
			get
			{
				if (gamepadTextEntry)
				{
					return InputManager.currentControllerType == ControllerType.Joystick;
				}
				return false;
			}
		}

		public override bool shouldActivateOnSelect
		{
			get
			{
				if (!UseGamepadKeyboard)
				{
					return base.shouldActivateOnSelect;
				}
				return false;
			}
			set
			{
				base.shouldActivateOnSelect = value;
			}
		}

		public override void OnSubmit(BaseEventData eventData)
		{
			if (!UseGamepadKeyboard)
			{
				base.OnSubmit(eventData);
			}
			else if (IsActive() && IsInteractable() && !base.readOnly)
			{
				GamepadTextEntry.Open(this);
				eventData.Use();
			}
		}

		protected override void OnDisable()
		{
			GamepadTextEntry.CancelFor(this);
			base.OnDisable();
		}
	}
}
