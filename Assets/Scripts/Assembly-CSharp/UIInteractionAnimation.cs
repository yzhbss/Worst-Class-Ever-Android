using DG.Tweening;
using Rewired;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DisallowMultipleComponent]
[AddComponentMenu("UI/Effects/UI Interaction Animation")]
public class UIInteractionAnimation : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
	[SerializeField]
	private float highlightScale = 1.15f;

	[SerializeField]
	private float pressedScale = 0.85f;

	[SerializeField]
	private float normalScale = 1f;

	[SerializeField]
	private float scaleDuration = 0.1f;

	[SerializeField]
	private bool scaleOnGamepadFocus;

	private Selectable m_Selectable;

	private bool m_Hovering;

	private bool m_Pressed;

	private float m_TargetScale;

	private void Awake()
	{
		m_Selectable = GetComponent<Selectable>();
	}

	private void OnEnable()
	{
		m_TargetScale = normalScale;
		base.transform.localScale = Vector3.one * normalScale;
	}

	private void OnDisable()
	{
		m_Hovering = false;
		m_Pressed = false;
		base.transform.DOKill();
		base.transform.localScale = Vector3.one * normalScale;
	}

	private bool IsInteractable()
	{
		if (!(m_Selectable == null))
		{
			return m_Selectable.IsInteractable();
		}
		return true;
	}

	private void LateUpdate()
	{
		if ((m_Hovering || m_Pressed) && !IsInteractable())
		{
			m_Hovering = (m_Pressed = false);
			TweenTo(normalScale);
		}
		if (scaleOnGamepadFocus)
		{
			UpdateVisualState();
		}
	}

	private void TweenTo(float target)
	{
		if (!scaleOnGamepadFocus || target != m_TargetScale)
		{
			m_TargetScale = target;
			base.transform.DOKill();
			base.transform.DOScale(target, scaleDuration).SetEase(Ease.OutSine);
		}
	}

	private void UpdateVisualState()
	{
		if (scaleOnGamepadFocus && InputManager.currentControllerType == ControllerType.Joystick)
		{
			bool flag = EventSystem.current?.currentSelectedGameObject == base.gameObject && IsInteractable();
			TweenTo(flag ? highlightScale : normalScale);
		}
		else if (!IsInteractable())
		{
			TweenTo(normalScale);
		}
		else if (m_Pressed && m_Hovering)
		{
			TweenTo(pressedScale);
		}
		else if (m_Hovering)
		{
			TweenTo(highlightScale);
		}
		else
		{
			TweenTo(normalScale);
		}
	}

	public void OnPointerEnter(PointerEventData eventData)
	{
		bool num = !m_Hovering;
		m_Hovering = true;
		if (num && IsInteractable())
		{
			UIAudio.PlayHoverSfx(base.gameObject);
		}
		UpdateVisualState();
	}

	public void OnPointerExit(PointerEventData eventData)
	{
		m_Hovering = false;
		UpdateVisualState();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			m_Pressed = true;
			UpdateVisualState();
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left)
		{
			m_Pressed = false;
			UpdateVisualState();
		}
	}
}
