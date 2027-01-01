using System;
using System.Globalization;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public sealed class HudDurationItem : MonoBehaviour
{
	[SerializeField]
	private RectTransform visualRoot;

	[SerializeField]
	private Text numberText;

	[SerializeField]
	private Text remainingText;

	[SerializeField]
	private Image remainingFill;

	[Header("滑入与反向滑出")]
	[SerializeField]
	[Min(0f)]
	private float slideDistance = 360f;

	[SerializeField]
	[Min(0f)]
	private float overshoot = 22f;

	[SerializeField]
	[Min(0.01f)]
	private float enterDuration = 0.28f;

	[SerializeField]
	[Min(0.01f)]
	private float settleDuration = 0.14f;

	[SerializeField]
	[Min(0.01f)]
	private float exitPullDuration = 0.12f;

	[SerializeField]
	[Min(0.01f)]
	private float exitDuration = 0.24f;

	[SerializeField]
	[Min(0.01f)]
	private float reflowDuration = 0.18f;

	private RectTransform rowRoot;

	private Vector2 restPosition;

	private bool initialized;

	private Sequence slideTween;

	private Tween rowTween;

	private (HudDurationKind Kind, int ID) displayedKey;

	private bool hasKey;

	private string displayedTitle;

	private int displayedTenths = -1;

	private float targetRow;

	public (HudDurationKind Kind, int ID) Key => displayedKey;

	public bool IsExiting { get; private set; }

	private void InitializeGeometry()
	{
		if (!initialized)
		{
			rowRoot = (RectTransform)base.transform;
			restPosition = visualRoot.anchoredPosition;
			initialized = true;
		}
	}

	public void Refresh(HudDurationEntry entry)
	{
		string text = entry.Title ?? SingletonT<LocalizationMgr>.Instance.GetText("UI_Hud_ExamInspiration");
		if (hasKey)
		{
			(HudDurationKind, int) tuple = displayedKey;
			(HudDurationKind, int) key = entry.Key;
			if (tuple.Item1 == key.Item1 && tuple.Item2 == key.Item2 && !(displayedTitle != text))
			{
				goto IL_009c;
			}
		}
		hasKey = true;
		displayedKey = entry.Key;
		displayedTitle = text;
		numberText.SetLocalizedContent(entry.Title ?? string.Format(text, entry.ID));
		goto IL_009c;
		IL_009c:
		RefreshTime(entry.Remaining, entry.Duration);
	}

	internal void RefreshTime(double timeLeft, double duration)
	{
		bool flag = double.IsPositiveInfinity(timeLeft);
		double num = Math.Max(0.0, timeLeft);
		remainingFill.fillAmount = (flag ? 1f : Mathf.Clamp01((float)(num / Math.Max(0.1, duration))));
		int num2 = (flag ? (-2) : Mathf.CeilToInt((float)(num * 10.0)));
		if (displayedTenths != num2)
		{
			displayedTenths = num2;
			remainingText.text = (flag ? "∞" : (((double)num2 / 10.0).ToString("0.0", CultureInfo.InvariantCulture) + "s"));
		}
	}

	public void Show(float rowY)
	{
		InitializeGeometry();
		bool isExiting = IsExiting;
		StopSlide();
		IsExiting = false;
		base.gameObject.SetActive(value: true);
		SetRow(rowY, isExiting);
		if (!isExiting)
		{
			visualRoot.anchoredPosition = restPosition + Vector2.left * slideDistance;
		}
		slideTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
		slideTween.Append(visualRoot.DOAnchorPosX(restPosition.x + overshoot, enterDuration).SetEase(Ease.OutCubic));
		slideTween.Append(visualRoot.DOAnchorPosX(restPosition.x, settleDuration).SetEase(Ease.InOutSine));
		slideTween.OnComplete(() =>
		{
			slideTween = null;
		});
	}

	public void Hide(Action<HudDurationItem> onHidden)
	{
		if (!IsExiting)
		{
			remainingFill.fillAmount = 0f;
			remainingText.text = "0.0s";
			displayedTenths = 0;
			InitializeGeometry();
			StopSlide();
			IsExiting = true;
			slideTween = DOTween.Sequence().SetUpdate(isIndependentUpdate: true);
			slideTween.Append(visualRoot.DOAnchorPosX(restPosition.x + overshoot, exitPullDuration).SetEase(Ease.OutSine));
			slideTween.Append(visualRoot.DOAnchorPosX(restPosition.x - slideDistance, exitDuration).SetEase(Ease.InCubic));
			slideTween.OnComplete(() =>
			{
				slideTween = null;
				onHidden(this);
			});
		}
	}

	public void SetRow(float rowY, bool animate)
	{
		InitializeGeometry();
		if (animate && Mathf.Approximately(targetRow, rowY))
		{
			return;
		}
		targetRow = rowY;
		rowTween?.Kill();
		rowTween = null;
		if (animate)
		{
			rowTween = rowRoot.DOAnchorPosY(rowY, reflowDuration).SetEase(Ease.OutCubic).SetUpdate(isIndependentUpdate: true)
				.OnComplete(() =>
				{
					rowTween = null;
				});
		}
		else
		{
			rowRoot.anchoredPosition = new Vector2(0f, rowY);
		}
	}

	public void ResetForPool()
	{
		StopTweens();
		IsExiting = false;
		hasKey = false;
		displayedTitle = null;
		displayedTenths = -1;
		if (initialized)
		{
			visualRoot.anchoredPosition = restPosition;
		}
		base.gameObject.SetActive(value: false);
	}

	private void StopSlide()
	{
		slideTween?.Kill();
		slideTween = null;
	}

	private void StopTweens()
	{
		StopSlide();
		rowTween?.Kill();
		rowTween = null;
	}

	private void OnDisable()
	{
		StopTweens();
	}

	private void OnDestroy()
	{
		StopTweens();
	}
}
