using System;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

public class RadioExerciseHudPanel : MonoBehaviour
{
	[SerializeField]
	private GameObject mTrack;

	[SerializeField]
	private RectTransform mTravel;

	[SerializeField]
	private RectTransform mTarget;

	[SerializeField]
	private RectTransform mSubmitGuide;

	[SerializeField]
	private Text mSubmitGuideLabel;

	[SerializeField]
	private RectTransform mCursor;

	[SerializeField]
	private Sprite mItemRewardIcon;

	[SerializeField]
	[Range(0f, 1f)]
	private float mItemRewardPivotY = 0.468f;

	[SerializeField]
	private GameObject mKeyTray;

	[SerializeField]
	private Image[] mKeys;

	[SerializeField]
	private Image[] mArrows;

	[SerializeField]
	private Sprite mReadyKey;

	[SerializeField]
	private Sprite mHitKey;

	[SerializeField]
	private Text mStatus;

	[SerializeField]
	private RawImage mComboResult;

	[SerializeField]
	private Text mComboScore;

	[SerializeField]
	private RectTransform mComboGroup;

	[SerializeField]
	private Text mPersonalScoreGain;

	[SerializeField]
	private RawImage mComboMultiplier;

	[SerializeField]
	private RawImage mComboStill;

	[SerializeField]
	private RawImage mComboFlipbook;

	[SerializeField]
	private RawImage mComboBurst;

	[SerializeField]
	private CanvasGroup mComboOpacity;

	[SerializeField]
	private Texture2D[] mComboTiers;

	[SerializeField]
	private Text mShowtimeTitle;

	[SerializeField]
	private float mKeySpacing = 68f;

	private static readonly float[] ArrowAngles = new float[4] { 0f, 180f, 90f, -90f };

	private static readonly Color32 ReadyArrowColor = new Color32(35, 34, 33, byte.MaxValue);

	private RadioExerciseTimeline mTimeline;

	private int mRevision = -1;

	private int mShownTier;

	private double mShownSubmitTime = double.NegativeInfinity;

	private const int IntroFramesPerTier = 8;

	private const int ResultRows = 5;

	private Sequence[] mKeyAnimations;

	private int mKeyGroup;

	private int mFirstVisible;

	private int? mWrongArrow;

	private Sequence mCursorImpact;

	private Sequence mGuidePress;

	private float mGuideY;

	private Image mCursorGraphic;

	private Vector2 mCursorSize;

	private Vector2 mCursorPivot;

	private bool mGradeVisible;

	private Vector3 mCursorScale;

	private const int BurstColumns = 5;

	private const int BurstRows = 5;

	private const float ComboDuration = 2f;

	private static readonly int ComboMotionState = Shader.PropertyToID("_ComboMotion");

	private Material mComboMotionMaterial;

	private Vector3 mBurstScale;

	private Vector3 mMultiplierScale;

	private Vector2 mComboHomePosition;

	private Sequence mComboAnimation;

	private Sequence mScoreGainAnimation;

	private float mShowtimeTotal;

	private Vector2? mDefaultPosition;

	private void Awake()
	{
		mKeyAnimations = new Sequence[mKeys.Length];
		mCursorGraphic = mCursor.GetComponent<Image>();
		mCursorSize = mCursor.sizeDelta;
		mCursorPivot = mCursor.pivot;
		mGuideY = mSubmitGuide.anchoredPosition.y;
		mCursorScale = mCursor.localScale;
		mComboHomePosition = mComboGroup.anchoredPosition;
		mBurstScale = mComboBurst.rectTransform.localScale;
		mMultiplierScale = mComboMultiplier.rectTransform.localScale;
	}

	private void OnDestroy()
	{
		if (mComboMotionMaterial != null)
		{
			UnityEngine.Object.Destroy(mComboMotionMaterial);
		}
	}

	private void OnEnable()
	{
		MonoSingletonT<ClassroomManager>.Instance.LocalRadioExerciseShowtimeScored += OnShowtimeScoreGain;
		MsgCenter.Register(151, RefreshSubmitBinding);
		MsgCenter.Register(292, RefreshSubmitBinding);
	}

	private void OnDisable()
	{
		MsgCenter.UnRegister(151, this);
		MsgCenter.UnRegister(292, this);
		if (MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			MonoSingletonT<ClassroomManager>.Instance.LocalRadioExerciseShowtimeScored -= OnShowtimeScoreGain;
		}
		mScoreGainAnimation?.Kill();
		mScoreGainAnimation = null;
		mPersonalScoreGain.gameObject.SetActive(value: false);
		BindTimeline(null);
		SetCursorReward(hasItemReward: false);
		ResetKeys();
		mComboAnimation?.Kill();
		mComboAnimation = null;
		mComboGroup.gameObject.SetActive(value: false);
		mRevision = -1;
		mShownTier = -1;
		SetShowtimeVisible(showtime: false);
	}

	private void SetCursorReward(bool hasItemReward)
	{
		mCursorGraphic.overrideSprite = (hasItemReward ? mItemRewardIcon : null);
		mCursor.pivot = (hasItemReward ? new Vector2(mCursorPivot.x, mItemRewardPivotY) : mCursorPivot);
		mCursor.sizeDelta = (hasItemReward ? (Vector2.one * mCursorSize.y) : mCursorSize);
	}

	internal void SetWheelOpen(bool open)
	{
		RectTransform rectTransform = (RectTransform)base.transform;
		Vector2 valueOrDefault = mDefaultPosition.GetValueOrDefault();
		if (!mDefaultPosition.HasValue)
		{
			valueOrDefault = rectTransform.anchoredPosition;
			mDefaultPosition = valueOrDefault;
		}
		rectTransform.anchoredPosition = (open ? new Vector2(mDefaultPosition.Value.x, rectTransform.sizeDelta.y * 0.5f + 8f) : mDefaultPosition.Value);
	}

	private void BindTimeline(RadioExerciseTimeline timeline)
	{
		if (mTimeline != null)
		{
			mTimeline.ArrowPressed -= OnArrowPressed;
			mTimeline.SubmitPressed -= OnSubmitPressed;
		}
		mGuidePress?.Kill();
		mGuidePress = null;
		mSubmitGuide.localScale = Vector3.one;
		mSubmitGuide.anchoredPosition = new Vector2(0f, mGuideY);
		mShownSubmitTime = double.NegativeInfinity;
		mTimeline = timeline;
		mWrongArrow = null;
		ResetCursorImpact();
		if (timeline != null)
		{
			float windowHalfWidth = timeline.WindowHalfWidth;
			mTarget.anchorMin = new Vector2(0.75f - windowHalfWidth, 0.5f);
			mTarget.anchorMax = new Vector2(0.75f + windowHalfWidth, 0.5f);
			RefreshSubmitBinding();
			timeline.ArrowPressed += OnArrowPressed;
			timeline.SubmitPressed += OnSubmitPressed;
		}
	}

	private void RefreshSubmitBinding()
	{
		mSubmitGuideLabel.SetLocalizedContent(MonoSingletonT<InputManager>.Instance.BindingName(eCmdType.Jump));
	}

	public void Hide()
	{
		if (base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(value: false);
		}
		mTimeline = null;
		mRevision = -1;
	}

	public void Refresh()
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		RadioExerciseTimeline radioExerciseTimeline = ((current == null) ? null : MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentRadioExerciseComponent>())?.HudTimeline;
		if (radioExerciseTimeline == null || current.Round == 0)
		{
			Hide();
			return;
		}
		bool showKeyTray = radioExerciseTimeline.ArrowCount > 0 || radioExerciseTimeline.LastGrade != ERadioExerciseGrade.None;
		ShowQuestion(radioExerciseTimeline, RadioExerciseComponent.ClockTime, showKeyTray);
	}

	private void ShowQuestion(RadioExerciseTimeline timeline, double now, bool showKeyTray)
	{
		bool isPreviewing = timeline.IsPreviewing;
		bool isShowtime = timeline.IsShowtime;
		bool isSweeping = timeline.IsSweeping;
		bool flag = timeline.LastGrade != ERadioExerciseGrade.None && now - timeline.LastSubmitTime < 0.55;
		if (!base.gameObject.activeSelf)
		{
			base.gameObject.SetActive(value: true);
		}
		SetShowtimeVisible(isShowtime);
		if (isShowtime)
		{
			AnimateShowtimeTitle(timeline, now);
		}
		if (isSweeping)
		{
			float num = Mathf.Clamp01(timeline.GetCursorPhase(now));
			mCursor.anchoredPosition = new Vector2((num - 0.5f) * mTravel.rect.width, 0f);
			mSubmitGuide.gameObject.SetActive(timeline.CanSubmitOnCurrentSweep(now));
		}
		if (mTimeline == timeline && mRevision == timeline.Revision && mGradeVisible == flag)
		{
			return;
		}
		mGradeVisible = flag;
		SetCursorReward(timeline.HasItemReward);
		bool flag2 = mTimeline != timeline;
		if (flag2)
		{
			BindTimeline(timeline);
			ResetKeys();
		}
		int comboTier = timeline.ComboTier;
		if (flag && timeline.LastSubmitTime != mShownSubmitTime)
		{
			mShownSubmitTime = timeline.LastSubmitTime;
			mShownTier = comboTier;
			ShowCombo(comboTier, timeline.LastGrade);
		}
		else if (flag2 || mShownTier != comboTier)
		{
			mShownTier = comboTier;
			mComboAnimation?.Kill();
			mComboGroup.gameObject.SetActive(value: false);
		}
		mRevision = timeline.Revision;
		if (mComboGroup.gameObject.activeSelf)
		{
			mComboScore.text = ((timeline.ConfirmedActionPoints > 0f) ? $"+{timeline.ConfirmedActionPoints:0.###}" : string.Empty);
		}
		mTrack.SetActive(isSweeping);
		showKeyTray &= !isShowtime;
		mKeyTray.SetActive(showKeyTray);
		if (!showKeyTray)
		{
			return;
		}
		bool flag3 = !flag && !timeline.CanSubmit && !isPreviewing;
		mStatus.gameObject.SetActive(flag3);
		if (flag3)
		{
			mStatus.SetLocalizedContent(SingletonT<LocalizationMgr>.Instance.GetText("Unit_RadioExercise_Wait"));
		}
		if (mKeyGroup != timeline.ArrowGroupBeat)
		{
			ResetKeys();
			mWrongArrow = null;
			mKeyGroup = timeline.ArrowGroupBeat;
		}
		int num2 = Math.Min(mKeys.Length, timeline.ArrowCount);
		int num3 = Mathf.Clamp((mWrongArrow ?? timeline.Progress) - num2 + 1, 0, timeline.ArrowCount - num2);
		if (num3 != mFirstVisible)
		{
			ResetKeys();
		}
		mFirstVisible = num3;
		for (int i = 0; i < mKeys.Length; i++)
		{
			Image image = mKeys[i];
			image.gameObject.SetActive(i < num2);
			if (i < num2)
			{
				int num4 = num3 + i;
				bool flag4 = num4 < timeline.Progress;
				if (mKeyAnimations[i] == null)
				{
					image.rectTransform.anchoredPosition = new Vector2(KeyCenterX(i, num2), 0f);
				}
				image.sprite = (flag4 ? mHitKey : mReadyKey);
				image.canvasRenderer.SetAlpha(isPreviewing ? 0.65f : 1f);
				Image obj = mArrows[i];
				obj.color = (flag4 ? Color.white : ((Color)ReadyArrowColor));
				obj.canvasRenderer.SetAlpha(isPreviewing ? 0.65f : 1f);
				obj.rectTransform.localRotation = Quaternion.Euler(0f, 0f, ArrowAngles[timeline.GetArrow(num4)]);
			}
		}
	}

	private float KeyCenterX(int slot, int visible)
	{
		return ((float)slot - (float)(visible - 1) * 0.5f) * mKeySpacing;
	}

	private void ResetKeys()
	{
		if (mKeyAnimations != null)
		{
			for (int i = 0; i < mKeys.Length; i++)
			{
				mKeyAnimations[i]?.Kill();
				mKeyAnimations[i] = null;
				RectTransform rectTransform = mKeys[i].rectTransform;
				rectTransform.localScale = Vector3.one;
				rectTransform.localRotation = Quaternion.identity;
				rectTransform.anchoredPosition = new Vector2(rectTransform.anchoredPosition.x, 0f);
			}
		}
	}

	private void OnArrowPressed(int index, bool correct)
	{
		mWrongArrow = (correct ? ((int?)null) : new int?(index));
		ShowQuestion(mTimeline, RadioExerciseComponent.ClockTime, showKeyTray: true);
		int slot = Mathf.Clamp(index - mFirstVisible, 0, mKeys.Length - 1);
		RectTransform rectTransform = mKeys[slot].rectTransform;
		mKeyAnimations[slot]?.Kill();
		float num = KeyCenterX(slot, Math.Min(mKeys.Length, mTimeline.ArrowCount));
		rectTransform.anchoredPosition = (correct ? new Vector2(num, -4f) : new Vector2(num - 8f, 0f));
		rectTransform.localScale = (correct ? new Vector3(1.1f, 0.77f, 1f) : Vector3.one);
		rectTransform.localRotation = Quaternion.Euler(0f, 0f, correct ? 0f : (-7f));
		Sequence sequence = (mKeyAnimations[slot] = DOTween.Sequence());
		if (correct)
		{
			sequence.AppendInterval(0.032f).Append(rectTransform.DOScale(new Vector3(0.96f, 1.1f, 1f), 0.065f).SetEase(Ease.OutQuad)).Join(rectTransform.DOAnchorPosY(2f, 0.065f).SetEase(Ease.OutQuad))
				.Append(rectTransform.DOScale(Vector3.one, 0.085f).SetEase(Ease.OutSine))
				.Join(rectTransform.DOAnchorPosY(0f, 0.085f).SetEase(Ease.OutSine));
		}
		else
		{
			sequence.Append(rectTransform.DOAnchorPosX(num + 7f, 0.045f).SetEase(Ease.OutQuad)).Join(rectTransform.DOLocalRotate(new Vector3(0f, 0f, 5f), 0.045f)).Append(rectTransform.DOAnchorPosX(num - 4f, 0.045f).SetEase(Ease.InOutSine))
				.Join(rectTransform.DOLocalRotate(Vector3.zero, 0.09f))
				.Insert(0.09f, rectTransform.DOAnchorPosX(num, 0.065f).SetEase(Ease.OutSine));
		}
		sequence.OnComplete(() =>
		{
			mKeyAnimations[slot] = null;
			if (!correct && mWrongArrow == index)
			{
				mWrongArrow = null;
				mRevision = -1;
			}
		});
	}

	private void ResetCursorImpact()
	{
		mCursorImpact?.Kill();
		mCursorImpact = null;
		mCursor.localScale = mCursorScale;
	}

	private void OnSubmitPressed(double now)
	{
		if (mTimeline.CanSubmitOnCurrentSweep(now))
		{
			mGuidePress?.Kill();
			mSubmitGuide.anchoredPosition = new Vector2(0f, mGuideY - 5f);
			mSubmitGuide.localScale = new Vector3(1.04f, 0.88f, 1f);
			mGuidePress = DOTween.Sequence().AppendInterval(0.05f).Append(mSubmitGuide.DOAnchorPosY(mGuideY, 0.13f).SetEase(Ease.OutBack))
				.Join(mSubmitGuide.DOScale(Vector3.one, 0.13f).SetEase(Ease.OutBack))
				.OnComplete(() =>
				{
					mGuidePress = null;
				});
		}
		if (mTimeline.Progress == mTimeline.ArrowCount)
		{
			ResetCursorImpact();
			mCursor.localScale = Vector3.Scale(mCursorScale, new Vector3(1.5f, 1.22f, 1f));
			mCursorImpact = DOTween.Sequence().AppendInterval(0.025f).Append(mCursor.DOScale(mCursorScale, 0.09f).SetEase(Ease.OutQuad))
				.OnComplete(() =>
				{
					mCursorImpact = null;
				});
		}
	}

	private void SetShowtimeVisible(bool showtime)
	{
		if (mShowtimeTitle.gameObject.activeSelf != showtime)
		{
			mShowtimeTitle.gameObject.SetActive(showtime);
			mShowtimeTotal = 0f;
			if (showtime)
			{
				string text = MonoSingletonT<InputManager>.Instance.BindingName(eCmdType.ThrowItem);
				mShowtimeTitle.SetLocalizedContent("SHOWTIME   <size=28>[" + text + "] " + SingletonT<LocalizationMgr>.Instance.GetText("Drone_Exit") + "</size>");
			}
			mScoreGainAnimation?.Kill();
			mScoreGainAnimation = null;
			RectTransform rectTransform = mPersonalScoreGain.rectTransform;
			rectTransform.anchoredPosition = Vector2.zero;
			rectTransform.localScale = Vector3.one;
			if (showtime)
			{
				mPersonalScoreGain.text = $"+{mShowtimeTotal:F1}";
				Color color = mPersonalScoreGain.color;
				color.a = 1f;
				mPersonalScoreGain.color = color;
			}
			mPersonalScoreGain.gameObject.SetActive(showtime);
		}
	}

	private void AnimateShowtimeTitle(RadioExerciseTimeline timeline, double now)
	{
		float num = (float)(now - timeline.ShowtimeStart);
		float num2 = (float)(now - timeline.ShowtimeMusicStart);
		float num3;
		if (num2 < 0f)
		{
			num3 = ((num < 0.14f) ? Mathf.SmoothStep(0.84f, 1.13f, num / 0.14f) : Mathf.SmoothStep(1.13f, 1f, (num - 0.14f) / 0.19f));
		}
		else
		{
			float num4 = Mathf.Repeat(StudentRadioExercisePoseComponent.ShowtimeSongSeconds(num2) - 0.025f + 0.055f, 15f / 32f);
			float num5 = ((num4 < 0.055f) ? Mathf.SmoothStep(0f, 1f, num4 / 0.055f) : Mathf.SmoothStep(1f, 0f, (num4 - 0.055f) / 0.24f));
			num3 = 1f + 0.13f * num5;
		}
		mShowtimeTitle.rectTransform.localScale = new Vector3(num3, num3, 1f);
	}

	private void OnShowtimeScoreGain(float amount)
	{
		RadioExerciseTimeline radioExerciseTimeline = mTimeline;
		if (radioExerciseTimeline != null && radioExerciseTimeline.IsShowtime)
		{
			SetShowtimeVisible(showtime: true);
			mShowtimeTotal += amount;
			mPersonalScoreGain.text = $"+{mShowtimeTotal:F1}";
			mScoreGainAnimation?.Kill();
			RectTransform rectTransform = mPersonalScoreGain.rectTransform;
			rectTransform.localScale = Vector3.one * 1.14f;
			mScoreGainAnimation = DOTween.Sequence().Append(rectTransform.DOScale(Vector3.one, 0.14f).SetEase(Ease.OutQuad));
		}
	}

	private void ShowCombo(int tier, ERadioExerciseGrade grade)
	{
		mComboAnimation?.Kill();
		mComboGroup.anchoredPosition = mComboHomePosition;
		mComboOpacity.alpha = 1f;
		mComboGroup.gameObject.SetActive(value: true);
		mComboResult.uvRect = GetFrameRect((int)(grade - 1), 1, 5);
		Sequence sequence = (mComboAnimation = DOTween.Sequence());
		if (tier > 0)
		{
			if (mComboMotionMaterial == null)
			{
				mComboMotionMaterial = new Material(mComboStill.material);
				mComboStill.material = mComboMotionMaterial;
				mComboFlipbook.material = mComboMotionMaterial;
			}
			mComboStill.uvRect = GetFrameRect(tier - 1, 3, 2);
			mComboMultiplier.texture = mComboTiers[tier - 1];
			SetComboTime(0f);
			sequence.Append(DOVirtual.Float(0f, 2f, 2f, SetComboTime).SetEase(Ease.Linear));
		}
		else
		{
			RawImage rawImage = mComboStill;
			RawImage rawImage2 = mComboFlipbook;
			RawImage rawImage3 = mComboBurst;
			bool flag = (mComboMultiplier.enabled = false);
			bool flag3 = (rawImage3.enabled = flag);
			bool flag5 = (rawImage2.enabled = flag3);
			rawImage.enabled = flag5;
			mComboResult.enabled = true;
			mComboResult.canvasRenderer.SetAlpha(1f);
			sequence.AppendInterval(0.55f).Append(mComboOpacity.DOFade(0f, 0.2f).SetEase(Ease.OutQuad)).Join(mComboGroup.DOAnchorPosY(mComboHomePosition.y + 9f, 0.2f).SetEase(Ease.OutSine));
		}
		sequence.OnComplete(() =>
		{
			mComboGroup.gameObject.SetActive(value: false);
			mComboAnimation = null;
		});
	}

	private void SetComboTime(float seconds)
	{
		int num = (int)(seconds * 48f);
		mComboFlipbook.enabled = num < 8;
		mComboStill.enabled = !mComboFlipbook.enabled;
		if (mComboFlipbook.enabled)
		{
			mComboFlipbook.uvRect = GetFrameRect((mShownTier - 1) * 8 + num, 6, 7);
		}
		mComboMotionMaterial.SetVector(ComboMotionState, new Vector4(seconds, mShownTier, mComboFlipbook.enabled ? 1f : 0f, 0f));
		RawImage rawImage = mComboResult;
		bool flag = (mComboMultiplier.enabled = num >= 4);
		rawImage.enabled = flag;
		float num2 = Mathf.SmoothStep(0.76f, 1.13f, Mathf.InverseLerp(0.08f, 0.16f, seconds)) - Mathf.SmoothStep(0f, 0.13f, Mathf.InverseLerp(0.16f, 0.27f, seconds));
		mComboMultiplier.rectTransform.localScale = mMultiplierScale * num2;
		float num3 = 1f - Mathf.InverseLerp(1.84f, 1.95f, seconds);
		mComboMultiplier.canvasRenderer.SetAlpha(num3);
		mComboResult.canvasRenderer.SetAlpha(num3);
		mComboScore.canvasRenderer.SetAlpha(mComboResult.enabled ? num3 : 0f);
		mComboOpacity.alpha = 1f - Mathf.InverseLerp(1.94f, 2f, seconds);
		mComboBurst.enabled = seconds >= 0.1f && seconds < 1.12f;
		if (mComboBurst.enabled)
		{
			int a = (int)(7f * Mathf.InverseLerp(0.1f, 0.36f, seconds) + 18f * Mathf.InverseLerp(0.36f, 1.12f, seconds));
			a = Mathf.Min(a, 24);
			mComboBurst.uvRect = GetFrameRect(a, 5, 5);
			float num4 = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.78f, seconds));
			mComboBurst.rectTransform.localScale = Vector3.Scale(mBurstScale, new Vector3(1.3f + num4 * 1.1f, 1.3f + num4 * 0.5f, 1f));
		}
	}

	private static Rect GetFrameRect(int frame, int columns, int rows)
	{
		int num = frame % columns;
		return new Rect(y: (float)(rows - 1 - frame / columns) / (float)rows, x: (float)num / (float)columns, width: 1f / (float)columns, height: 1f / (float)rows);
	}
}
