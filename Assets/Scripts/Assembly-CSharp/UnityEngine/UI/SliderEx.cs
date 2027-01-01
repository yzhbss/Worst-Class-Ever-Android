using System;
using Rewired.Integration.UnityUI;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
	[AddComponentMenu("UI/SliderEx", 12)]
	public class SliderEx : Slider, IMoveRepeatRate
	{
		private int? pressedPointer;

		private MoveDirection heldDirection = MoveDirection.None;

		private float adjustmentStartedAt;

		public bool IsPointerPressed => pressedPointer.HasValue;

		public event Action PointerReleased;

		public float GetMoveRepeatRate(MoveDirection move, float defaultRate)
		{
			bool flag = move == MoveDirection.Left;
			if (heldDirection == MoveDirection.None || heldDirection != move || !IsInteractable() || (flag ? FindSelectableOnLeft() : FindSelectableOnRight()) != null || !MonoSingletonT<InputManager>.IsSingletonActive() || !MonoSingletonT<InputManager>.Instance.TryGetGamepadSliderHold(flag, out var seconds))
			{
				return defaultRate;
			}
			float num = Mathf.Min(seconds, Time.unscaledTime - adjustmentStartedAt);
			float t = Mathf.InverseLerp(0.5f, 1.5f, num);
			return Mathf.Lerp(defaultRate, Mathf.Max(defaultRate, 30f), t);
		}

		public override void OnMove(AxisEventData eventData)
		{
			float num = value;
			bool flag = eventData.moveDir == MoveDirection.Left;
			bool flag2 = flag || eventData.moveDir == MoveDirection.Right;
			if (flag2 && IsActive() && IsInteractable())
			{
				Direction direction = base.direction;
				if ((direction == Direction.LeftToRight || direction == Direction.RightToLeft) && (flag ? FindSelectableOnLeft() : FindSelectableOnRight()) == null)
				{
					UI_SettingSlider componentInParent = GetComponentInParent<UI_SettingSlider>();
					if ((object)componentInParent != null && MonoSingletonT<InputManager>.IsSingletonActive() && MonoSingletonT<InputManager>.Instance.TryGetGamepadSliderHold(flag, out var _))
					{
						int num2 = ((flag != (base.direction == Direction.LeftToRight)) ? 1 : (-1));
						if (heldDirection != eventData.moveDir)
						{
							adjustmentStartedAt = Time.unscaledTime;
						}
						heldDirection = eventData.moveDir;
						componentInParent.StepValue(num2);
						if (value != num)
						{
							UIAudio.PlayHoverSfx(base.gameObject);
						}
						eventData.Use();
						return;
					}
				}
			}
			heldDirection = MoveDirection.None;
			base.OnMove(eventData);
			if (value != num && MonoSingletonT<InputManager>.IsSingletonActive() && MonoSingletonT<InputManager>.Instance.ActionFromGamepad(flag2 ? eCmdType.UIHorizontal : eCmdType.UIVertical))
			{
				UIAudio.PlayHoverSfx(base.gameObject);
			}
		}

		public override void OnDeselect(BaseEventData eventData)
		{
			heldDirection = MoveDirection.None;
			base.OnDeselect(eventData);
		}

		public override void OnPointerDown(PointerEventData eventData)
		{
			heldDirection = MoveDirection.None;
			if (eventData.button == PointerEventData.InputButton.Left && IsActive() && IsInteractable())
			{
				pressedPointer = eventData.pointerId;
			}
			base.OnPointerDown(eventData);
		}

		public override void OnPointerUp(PointerEventData eventData)
		{
			base.OnPointerUp(eventData);
			if (pressedPointer == eventData.pointerId)
			{
				pressedPointer = null;
				PointerReleased?.Invoke();
			}
		}

		protected override void OnDisable()
		{
			heldDirection = MoveDirection.None;
			pressedPointer = null;
			base.OnDisable();
		}
	}
}
