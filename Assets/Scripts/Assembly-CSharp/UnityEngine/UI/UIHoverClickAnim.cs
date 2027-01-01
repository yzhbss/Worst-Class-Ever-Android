using DG.Tweening;
using UnityEngine.EventSystems;

namespace UnityEngine.UI
{
	[RequireComponent(typeof(RectTransform))]
	[AddComponentMenu("UI/Effects/UI Hover Click Anim")]
	public class UIHoverClickAnim : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
	{
		[Header("Scale Animation Settings")]
		[SerializeField]
		private float highlightScale = 1.15f;

		[SerializeField]
		private float pressedScale = 0.85f;

		[SerializeField]
		private float normalScale = 1f;

		[SerializeField]
		private float scaleDuration = 0.1f;

		[Header("Audio Settings")]
		[SerializeField]
		private bool playAudio = true;

		[Header("Input Settings")]
		[Tooltip("开启后，选中该UI(如手柄/键盘导航)时也会放大。纯鼠标游戏建议关闭，防止点击后残留选中放大状态")]
		[SerializeField]
		private bool scaleOnSelect;

		private Selectable selectable;

		private bool isHovering;

		private bool isPressed;

		private bool isSelected;

		private void Awake()
		{
			selectable = GetComponent<Selectable>();
		}

		private void Start()
		{
			base.transform.localScale = Vector3.one * normalScale;
		}

		private bool IsInteractable()
		{
			if (!(selectable == null))
			{
				return selectable.interactable;
			}
			return true;
		}

		private void UpdateVisualState()
		{
			if (!IsInteractable())
			{
				TweenTo(normalScale);
			}
			else if (isPressed && isHovering)
			{
				TweenTo(pressedScale);
			}
			else if (isHovering || (scaleOnSelect && isSelected))
			{
				TweenTo(highlightScale);
			}
			else
			{
				TweenTo(normalScale);
			}
		}

		private void TweenTo(float targetScale)
		{
			base.transform.DOKill();
			base.transform.DOScale(targetScale, scaleDuration).SetEase(Ease.OutSine);
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			bool num = !isHovering;
			isHovering = true;
			if (num && IsInteractable() && playAudio && !isPressed)
			{
				UIAudio.PlayHoverSfx(base.gameObject);
			}
			UpdateVisualState();
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			isHovering = false;
			UpdateVisualState();
		}

		public void OnPointerDown(PointerEventData eventData)
		{
			if (IsInteractable() && eventData.button == PointerEventData.InputButton.Left)
			{
				isPressed = true;
				_ = playAudio;
				UpdateVisualState();
			}
		}

		public void OnPointerUp(PointerEventData eventData)
		{
			if (eventData.button == PointerEventData.InputButton.Left)
			{
				isPressed = false;
				UpdateVisualState();
			}
		}

		public void OnSelect(BaseEventData eventData)
		{
			isSelected = true;
			if (scaleOnSelect && IsInteractable())
			{
				_ = playAudio;
			}
			UpdateVisualState();
		}

		public void OnDeselect(BaseEventData eventData)
		{
			isSelected = false;
			UpdateVisualState();
		}

		private void OnDisable()
		{
			isHovering = false;
			isPressed = false;
			isSelected = false;
			base.transform.DOKill();
			base.transform.localScale = Vector3.one * normalScale;
		}
	}
}
