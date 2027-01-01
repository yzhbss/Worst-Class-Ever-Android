using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class UICommonPopupView : UIWindow
{
	public ImageEx bg;

	public Text contentTxt;

	public Text confirmTxt;

	public Text cancelTxt;

	[SerializeField]
	private Vector2Int largeContentFontSizeRange = new Vector2Int(32, 40);

	[SerializeField]
	private ScrollRect contentScroll;

	public Button confirmBtn;

	public Button cancelBtn;

	private Action cancelAction;

	private bool cancelOnBack = true;

	private bool requireChoice;

	private Vector2Int defaultContentFontSizeRange;

	private TextAnchor defaultContentAlignment;

	private bool defaultContentBestFit;

	private bool defaultContentRichText;

	private Sequence openSequence;

	private int openVersion;

	private bool opening;

	[Header("Animation Settings")]
	public float animDuration = 0.4f;

	[Tooltip("现在这个代表元素之间的启动时间差，不用等待上一个播完")]
	public float animInterval = 0.1f;

	public Ease animEase = Ease.OutBack;

	public event Action Closed;

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.CommonPopup;
		base.m_CanvasOrder = ECanvasOrderType.PopUp;
		defaultContentFontSizeRange = new Vector2Int(contentTxt.resizeTextMinSize, contentTxt.resizeTextMaxSize);
		defaultContentAlignment = contentTxt.alignment;
		defaultContentBestFit = contentTxt.resizeTextForBestFit;
		defaultContentRichText = contentTxt.supportRichText;
	}

	protected override void OnActive()
	{
		int version = ++openVersion;
		KillAnim();
		opening = true;
		EventSystem.current?.SetSelectedGameObject(null);
		canvasGroup.alpha = 0f;
		canvasGroup.interactable = false;
		base.OnActive();
		PlayOpenAnimAsync(version).Forget();
		RegisterAction();
	}

	private void OnDisable()
	{
		Action action = Closed;
		Closed = null;
		action?.Invoke();
	}

	protected override void OnPassive()
	{
		openVersion++;
		opening = false;
		base.OnPassive();
		KillAnim();
		UnregisterAction();
		cancelAction = null;
		requireChoice = false;
		SetContentFontSizeRange(defaultContentFontSizeRange);
		ResetContentScroll();
	}

	public void RegisterAction()
	{
		MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
	}

	public void UnregisterAction()
	{
		MsgCenter.UnRegister(100, this);
	}

	protected override void OnRecycle()
	{
		base.OnRecycle();
	}

	public void SetInfo(string content, string confirm, string cancel, Action confirmAction, Action cancelAction, bool cancelOnBack = true, bool useLargeContent = false, bool requireChoice = false)
	{
		this.requireChoice = requireChoice;
		SetContentFontSizeRange(useLargeContent ? largeContentFontSizeRange : defaultContentFontSizeRange);
		SetContent(content);
		SetBtnAction(confirm, cancel, confirmAction, cancelAction, cancelOnBack);
	}

	private void SetContentFontSizeRange(Vector2Int range)
	{
		contentTxt.resizeTextMinSize = range.x;
		contentTxt.resizeTextMaxSize = range.y;
	}

	public void SetContent(string content)
	{
		ResetContentScroll();
		SetRawText(contentTxt, content);
	}

	public void EnableScrollableContent()
	{
		contentTxt.supportRichText = false;
		if (!(contentScroll == null))
		{
			contentTxt.resizeTextForBestFit = false;
			contentTxt.alignment = TextAnchor.UpperLeft;
			contentTxt.raycastTarget = true;
			RectTransform viewport = contentScroll.viewport;
			contentScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, Mathf.Max(viewport.rect.height, Mathf.Ceil(contentTxt.preferredHeight) + 2f));
			contentScroll.enabled = true;
			contentScroll.verticalNormalizedPosition = 1f;
		}
	}

	private void ResetContentScroll()
	{
		contentTxt.supportRichText = defaultContentRichText;
		if (!(contentScroll == null))
		{
			contentScroll.StopMovement();
			contentScroll.enabled = false;
			contentScroll.content.anchoredPosition = Vector2.zero;
			contentScroll.content.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, contentScroll.viewport.rect.height);
			contentTxt.raycastTarget = false;
			contentTxt.alignment = defaultContentAlignment;
			contentTxt.resizeTextForBestFit = defaultContentBestFit;
		}
	}

	private static void SetRawText(Text target, string value)
	{
		if (target is TextEx textEx)
		{
			textEx.SetKey(string.Empty);
		}
		target.SetLocalizedContent(value);
	}

	public void SetBtnAction(string confirm, string cancel, Action confirmAction, Action cancelAction, bool cancelOnBack = true)
	{
		confirmBtn.gameObject.SetActive(!string.IsNullOrEmpty(confirm));
		cancelBtn.gameObject.SetActive(!string.IsNullOrEmpty(cancel));
		confirmBtn.onClick.RemoveAllListeners();
		cancelBtn.onClick.RemoveAllListeners();
		SetRawText(confirmTxt, confirm);
		SetRawText(cancelTxt, cancel);
		this.cancelAction = cancelAction;
		this.cancelOnBack = cancelOnBack;
		confirmBtn.onClick.AddListener(() =>
		{
			InvokeAndClose(confirmAction);
		});
		cancelBtn.onClick.AddListener(() =>
		{
			InvokeAndClose(cancelAction);
		});
	}

	public override void UIBack()
	{
		if (!requireChoice)
		{
			InvokeAndClose(cancelOnBack ? cancelAction : null);
		}
	}

	private void InvokeAndClose(Action action)
	{
		int num = openVersion;
		action?.Invoke();
		if (num == openVersion && base.isActiveAndEnabled)
		{
			CloseWindow();
		}
	}

	private async UniTaskVoid PlayOpenAnimAsync(int version)
	{
		if (await UniTask.NextFrame(PlayerLoopTiming.Update, this.GetCancellationTokenOnDestroy()).SuppressCancellationThrow() || this == null || version != openVersion || !base.isActiveAndEnabled)
		{
			return;
		}
		KillAnim();
		if (bg != null)
		{
			bg.transform.localScale = Vector3.zero;
		}
		if (confirmBtn != null)
		{
			confirmBtn.transform.localScale = Vector3.zero;
		}
		if (cancelBtn != null)
		{
			cancelBtn.transform.localScale = Vector3.zero;
		}
		if (confirmBtn != null)
		{
			confirmBtn.interactable = false;
		}
		if (cancelBtn != null)
		{
			cancelBtn.interactable = false;
		}
		Sequence sequence = (openSequence = DOTween.Sequence());
		sequence.SetUpdate(isIndependentUpdate: true);
		sequence.SetLink(base.gameObject, LinkBehaviour.KillOnDisable);
		canvasGroup.alpha = 1f;
		if (bg != null)
		{
			sequence.Insert(0f, bg.transform.DOScale(1f, animDuration).SetEase(animEase));
		}
		if (confirmBtn != null)
		{
			sequence.Insert(animInterval, confirmBtn.transform.DOScale(1f, animDuration).SetEase(animEase));
		}
		if (cancelBtn != null)
		{
			sequence.Insert(animInterval * 2f, cancelBtn.transform.DOScale(1f, animDuration).SetEase(animEase));
		}
		sequence.OnComplete(() =>
		{
			if (version == openVersion && base.isActiveAndEnabled)
			{
				openSequence = null;
				opening = false;
				canvasGroup.interactable = true;
				if (confirmBtn != null)
				{
					confirmBtn.interactable = true;
				}
				if (cancelBtn != null)
				{
					cancelBtn.interactable = true;
				}
				TrySetDefaultSelect();
			}
		});
	}

	private void KillAnim()
	{
		openSequence?.Kill();
		openSequence = null;
		if (bg != null)
		{
			bg.transform.DOKill();
		}
		if (confirmBtn != null)
		{
			confirmBtn.transform.DOKill();
		}
		if (cancelBtn != null)
		{
			cancelBtn.transform.DOKill();
		}
		if (bg != null)
		{
			bg.transform.localScale = Vector3.one;
		}
		if (confirmBtn != null)
		{
			confirmBtn.transform.localScale = Vector3.one;
			confirmBtn.interactable = true;
		}
		if (cancelBtn != null)
		{
			cancelBtn.transform.localScale = Vector3.one;
			cancelBtn.interactable = true;
		}
	}

	protected override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (!opening && canvasGroup.interactable)
		{
			contentScroll.ScrollWithGamepad(this);
		}
	}

	public void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (!requireChoice && !opening && clickType == eClickType.Click && !(SingletonT<UIManager>.Instance.GetTopInputWindow() != this) && cmdType == eCmdType.UIFastConfirm && confirmBtn != null && confirmBtn.isActiveAndEnabled && confirmBtn.IsInteractable())
		{
			confirmBtn.onClick.Invoke();
		}
	}
}
