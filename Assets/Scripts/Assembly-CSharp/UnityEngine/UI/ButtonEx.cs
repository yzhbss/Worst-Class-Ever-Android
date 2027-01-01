using DG.Tweening;
using Rewired;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
	[AddComponentMenu("UI/ButtonEx", 11)]
	public class ButtonEx : Button
	{
		[Header("Scale Animation Settings")]
		private float highlightScale = 1.15f;

		private float pressedScale = 0.85f;

		private float normalScale = 1f;

		private float scaleDuration = 0.1f;

		public bool isWaitForAnimComplete;

		private Sequence clickSequence;

		private bool m_IsHovering;

		private bool HasGamepadFocus
		{
			get
			{
				if (InputManager.currentControllerType == ControllerType.Joystick && EventSystem.current?.currentSelectedGameObject == base.gameObject)
				{
					return IsInteractable();
				}
				return false;
			}
		}

		private float RestingScale
		{
			get
			{
				if (!HasGamepadFocus && (!m_IsHovering || !IsInteractable() || InputManager.currentControllerType == ControllerType.Joystick))
				{
					return normalScale;
				}
				return highlightScale;
			}
		}

		protected override void Start()
		{
			base.Start();
			base.transform.localScale = Vector3.one * RestingScale;
		}

		public override void OnPointerEnter(PointerEventData eventData)
		{
			if (InputManager.currentControllerType != ControllerType.Joystick && IsInteractable())
			{
				base.OnPointerEnter(eventData);
				bool num = !m_IsHovering;
				m_IsHovering = true;
				if (num && IsInteractable())
				{
					UIAudio.PlayHoverSfx(base.gameObject);
				}
				if (IsInteractable() && (clickSequence == null || !clickSequence.IsPlaying()))
				{
					base.transform.DOKill();
					base.transform.DOScale(highlightScale, scaleDuration).SetEase(Ease.OutSine);
				}
				UIWindow componentInParent = GetComponentInParent<UIWindow>();
				if (componentInParent != null)
				{
					SingletonT<UIManager>.Instance.SwitchSelectObject(componentInParent.m_WindowType, base.gameObject);
				}
			}
		}

		public override void OnPointerExit(PointerEventData eventData)
		{
			base.OnPointerExit(eventData);
			m_IsHovering = false;
			if (!HasGamepadFocus && (clickSequence == null || !clickSequence.IsPlaying()))
			{
				base.transform.DOKill();
				base.transform.DOScale(normalScale, scaleDuration).SetEase(Ease.OutSine);
			}
		}

		public override void OnSelect(BaseEventData eventData)
		{
			base.OnSelect(eventData);
			if (InputManager.currentControllerType == ControllerType.Joystick)
			{
				if (IsInteractable() && (clickSequence == null || !clickSequence.IsPlaying()))
				{
					base.transform.DOKill();
					base.transform.DOScale(highlightScale, scaleDuration).SetEase(Ease.OutSine);
				}
				UIWindow componentInParent = GetComponentInParent<UIWindow>();
				if (componentInParent != null)
				{
					SingletonT<UIManager>.Instance.SwitchSelectObject(componentInParent.m_WindowType, base.gameObject);
				}
			}
		}

		public override void OnDeselect(BaseEventData eventData)
		{
			base.OnDeselect(eventData);
			if (clickSequence == null || !clickSequence.IsPlaying())
			{
				base.transform.DOKill();
				base.transform.DOScale(normalScale, scaleDuration).SetEase(Ease.OutSine);
			}
		}

		public override void OnSubmit(BaseEventData eventData)
		{
			PlayClick(pointer: false);
		}

		public override void OnPointerClick(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				PlayClick(pointer: true);
			}
		}

		private void PlayClick(bool pointer)
		{
			if (!IsActive() || !IsInteractable())
			{
				return;
			}
			base.transform.DOKill();
			clickSequence?.Kill();
			bool wait = isWaitForAnimComplete;
			clickSequence = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
			clickSequence.Append(base.transform.DOScale(pressedScale, scaleDuration).SetEase(Ease.OutSine));
			clickSequence.Append(base.transform.DOScale(RestingScale, scaleDuration).SetEase(Ease.OutSine));
			clickSequence.OnComplete(() =>
			{
				clickSequence = null;
				base.transform.localScale = Vector3.one * RestingScale;
				if (wait && IsInteractable())
				{
					UIWindow componentInParent = GetComponentInParent<UIWindow>();
					if (!(componentInParent != null) || !(SingletonT<UIManager>.Instance.GetTopInputWindow() != componentInParent))
					{
						base.onClick.Invoke();
						if (pointer)
						{
							UIAudio.PlayClickSfx();
						}
					}
				}
			});
			if (!wait)
			{
				base.onClick.Invoke();
				if (pointer)
				{
					UIAudio.PlayClickSfx();
				}
			}
		}

		public override void OnPointerDown(PointerEventData eventData)
		{
		}

		protected override void OnDidApplyAnimationProperties()
		{
			base.OnDidApplyAnimationProperties();
			if (!IsInteractable())
			{
				base.transform.DOKill();
				base.transform.localScale = Vector3.one * normalScale;
				clickSequence?.Kill();
				clickSequence = null;
			}
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			m_IsHovering = false;
			clickSequence?.Kill();
			clickSequence = null;
			base.transform.DOKill();
			base.transform.localScale = Vector3.one * normalScale;
		}

		public override Selectable FindSelectableOnDown()
		{
			if (base.navigation.mode == Navigation.Mode.None)
			{
				return null;
			}
			if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
			{
				return base.navigation.selectOnDown;
			}
			return UINavigationTool.FindInDirection(ENavigationDir.Down, this);
		}

		public override Selectable FindSelectableOnUp()
		{
			if (base.navigation.mode == Navigation.Mode.None)
			{
				return null;
			}
			if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
			{
				return base.navigation.selectOnUp;
			}
			return UINavigationTool.FindInDirection(ENavigationDir.Up, this);
		}

		public override Selectable FindSelectableOnLeft()
		{
			if (base.navigation.mode == Navigation.Mode.None)
			{
				return null;
			}
			if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
			{
				return base.navigation.selectOnLeft;
			}
			return UINavigationTool.FindInDirection(ENavigationDir.Left, this);
		}

		public override Selectable FindSelectableOnRight()
		{
			if (base.navigation.mode == Navigation.Mode.None)
			{
				return null;
			}
			if (base.navigation.mode == Navigation.Mode.Explicit || base.navigation.mode == Navigation.Mode.Vertical)
			{
				return base.navigation.selectOnRight;
			}
			return UINavigationTool.FindInDirection(ENavigationDir.Right, this);
		}
	}
}
