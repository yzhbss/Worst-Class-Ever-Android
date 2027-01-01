using System;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("UI/Effects/UI Appear Animation")]
public class UIAppearAnimation : MonoBehaviour
{
	[Serializable]
	public class UIAppearStep
	{
		public RectTransform target;

		[Tooltip("相对目标当前 anchoredPosition 的偏移，{0,0} 表示不位移")]
		public Vector2 moveFrom = Vector2.zero;

		[Tooltip("起始缩放倍数，1 表示不缩放；例如 0.75 表示从 75% 弹出")]
		public float scaleFrom = 1f;

		[Tooltip("相对本次进入动画开始的延迟，用于做逐个错开的节奏")]
		public float delay;

		[Tooltip("是否同时淡入（目标上没有 CanvasGroup 会自动添加）")]
		public bool fade = true;

		[Tooltip("缩放时使用轻微回弹（OutBack），适合 logo 这类重点元素")]
		public bool bounce;

		[Tooltip("0 表示使用组件上的 duration")]
		public float duration;
	}

	[Header("Fade")]
	[Tooltip("整体淡入目标；留空时使用自身上的 CanvasGroup")]
	[SerializeField]
	private CanvasGroup fadeTarget;

	[Tooltip("fadeTarget 为空时，是否自动在自身查找 / 添加 CanvasGroup")]
	[SerializeField]
	private bool autoFadeSelf = true;

	[SerializeField]
	private float fadeFrom;

	[Header("Scale")]
	[Tooltip("需要缩放弹出的内容节点，不要包含全屏背景图")]
	[SerializeField]
	private RectTransform[] scaleTargets;

	[SerializeField]
	private float scaleFrom = 0.95f;

	[Header("Move")]
	[SerializeField]
	private RectTransform moveTarget;

	[SerializeField]
	private Vector2 moveFrom = Vector2.zero;

	[Header("Stagger Steps")]
	[Tooltip("逐个错开的动画步骤，delay 是相对本次进入动画开始的时间")]
	[SerializeField]
	private UIAppearStep[] steps;

	[Header("Timing")]
	[SerializeField]
	private float duration = 0.22f;

	[SerializeField]
	private float delay;

	[SerializeField]
	private bool playOnEnable = true;

	[Tooltip("UI 动画默认不受 Time.timeScale 影响")]
	[SerializeField]
	private bool ignoreTimeScale = true;

	private Vector3[] m_OriginScales;

	private Vector2 m_OriginMove;

	private Vector2[] m_StepPositions;

	private Vector3[] m_StepScales;

	private CanvasGroup[] m_StepGroups;

	private bool m_OriginCached;

	private Sequence m_Sequence;

	private int m_PlayToken;

	private bool m_WaitingForCover;

	internal bool IsAppearing
	{
		get
		{
			if (!m_WaitingForCover)
			{
				if (m_Sequence != null)
				{
					return m_Sequence.IsActive();
				}
				return false;
			}
			return true;
		}
	}

	public float Duration => duration;

	public void ReplayWithDuration(float newDuration)
	{
		if (float.IsNaN(newDuration) || float.IsInfinity(newDuration) || newDuration <= 0f)
		{
			throw new ArgumentOutOfRangeException("newDuration", "动画时长必须是大于零的有限数值。");
		}
		duration = newDuration;
		Play();
	}

	private void Awake()
	{
		CacheOrigin();
	}

	private void OnEnable()
	{
		if (playOnEnable)
		{
			if (IsCoverVisible())
			{
				StageFromState();
				m_WaitingForCover = true;
				WaitCoverThenPlayAsync(++m_PlayToken).Forget();
			}
			else
			{
				Play();
			}
		}
	}

	private void OnDisable()
	{
		m_WaitingForCover = false;
		m_PlayToken++;
		KillTween();
		RestoreImmediate();
	}

	public void Play()
	{
		m_PlayToken++;
		if (base.isActiveAndEnabled)
		{
			PlayInternal();
		}
	}

	private async UniTaskVoid WaitCoverThenPlayAsync(int token)
	{
		while (token == m_PlayToken && this != null && base.isActiveAndEnabled && IsCoverVisible())
		{
			await UniTask.Yield();
		}
		if (token == m_PlayToken && !(this == null) && base.isActiveAndEnabled)
		{
			PlayInternal();
		}
	}

	private static bool IsCoverVisible()
	{
		GameRoot inst = GameRoot.Inst;
		if (inst != null)
		{
			return inst.IsLoadingUIVisible;
		}
		return false;
	}

	private void StageFromState()
	{
		CacheOrigin();
		KillTween();
		CanvasGroup canvasGroup = ResolveFadeGroup(create: true);
		if (canvasGroup != null)
		{
			canvasGroup.alpha = fadeFrom;
		}
		ApplyFromState();
	}

	private void PlayInternal()
	{
		m_WaitingForCover = false;
		StageFromState();
		BuildSequence(ResolveFadeGroup(create: true));
	}

	private void BuildSequence(CanvasGroup group)
	{
		m_Sequence = DOTween.Sequence();
		m_Sequence.SetUpdate(ignoreTimeScale);
		m_Sequence.SetLink(base.gameObject, LinkBehaviour.KillOnDestroy);
		if (delay > 0f)
		{
			m_Sequence.SetDelay(delay);
		}
		if (group != null)
		{
			m_Sequence.Join(group.DOFade(1f, duration).SetEase(Ease.OutQuad));
		}
		if (scaleTargets != null)
		{
			for (int i = 0; i < scaleTargets.Length; i++)
			{
				RectTransform rectTransform = scaleTargets[i];
				if (!(rectTransform == null))
				{
					m_Sequence.Join(rectTransform.DOScale(GetOriginScale(i), duration).SetEase(Ease.OutCubic));
				}
			}
		}
		if (moveTarget != null && moveFrom != Vector2.zero)
		{
			m_Sequence.Join(moveTarget.DOAnchorPos(m_OriginMove, duration).SetEase(Ease.OutCubic));
		}
		if (steps == null)
		{
			return;
		}
		for (int j = 0; j < steps.Length; j++)
		{
			UIAppearStep uIAppearStep = steps[j];
			if (uIAppearStep != null && !(uIAppearStep.target == null))
			{
				float num = ((uIAppearStep.duration > 0f) ? uIAppearStep.duration : duration);
				RectTransform target = uIAppearStep.target;
				if (uIAppearStep.moveFrom != Vector2.zero)
				{
					m_Sequence.Insert(uIAppearStep.delay, target.DOAnchorPos(m_StepPositions[j], num).SetEase(Ease.OutCubic));
				}
				if (!Mathf.Approximately(uIAppearStep.scaleFrom, 1f))
				{
					m_Sequence.Insert(uIAppearStep.delay, target.DOScale(m_StepScales[j], num).SetEase(uIAppearStep.bounce ? Ease.OutBack : Ease.OutCubic));
				}
				if (m_StepGroups[j] != null)
				{
					m_Sequence.Insert(uIAppearStep.delay, m_StepGroups[j].DOFade(1f, num).SetEase(Ease.OutQuad));
				}
			}
		}
	}

	private void CacheOrigin()
	{
		if (m_OriginCached)
		{
			return;
		}
		if (scaleTargets != null)
		{
			if (m_OriginScales == null || m_OriginScales.Length != scaleTargets.Length)
			{
				m_OriginScales = new Vector3[scaleTargets.Length];
			}
			for (int i = 0; i < scaleTargets.Length; i++)
			{
				if (scaleTargets[i] != null)
				{
					m_OriginScales[i] = scaleTargets[i].localScale;
				}
			}
		}
		if (moveTarget != null)
		{
			m_OriginMove = moveTarget.anchoredPosition;
		}
		if (steps != null)
		{
			if (m_StepPositions == null || m_StepPositions.Length != steps.Length)
			{
				m_StepPositions = new Vector2[steps.Length];
				m_StepScales = new Vector3[steps.Length];
				m_StepGroups = new CanvasGroup[steps.Length];
			}
			for (int j = 0; j < steps.Length; j++)
			{
				UIAppearStep uIAppearStep = steps[j];
				if (uIAppearStep == null || uIAppearStep.target == null)
				{
					m_StepGroups[j] = null;
					continue;
				}
				m_StepPositions[j] = uIAppearStep.target.anchoredPosition;
				m_StepScales[j] = uIAppearStep.target.localScale;
				m_StepGroups[j] = null;
				if (uIAppearStep.fade)
				{
					CanvasGroup canvasGroup = uIAppearStep.target.GetComponent<CanvasGroup>();
					if (canvasGroup == null)
					{
						canvasGroup = uIAppearStep.target.gameObject.AddComponent<CanvasGroup>();
					}
					m_StepGroups[j] = canvasGroup;
				}
			}
		}
		m_OriginCached = true;
	}

	private Vector3 GetOriginScale(int index)
	{
		if (m_OriginScales != null && index >= 0 && index < m_OriginScales.Length)
		{
			return m_OriginScales[index];
		}
		return Vector3.one;
	}

	private void ApplyFromState()
	{
		if (scaleTargets != null)
		{
			for (int i = 0; i < scaleTargets.Length; i++)
			{
				if (!(scaleTargets[i] == null))
				{
					scaleTargets[i].localScale = GetOriginScale(i) * scaleFrom;
				}
			}
		}
		if (moveTarget != null && moveFrom != Vector2.zero)
		{
			moveTarget.anchoredPosition = m_OriginMove + moveFrom;
		}
		if (steps == null || m_StepPositions == null)
		{
			return;
		}
		for (int j = 0; j < steps.Length && j < m_StepPositions.Length; j++)
		{
			UIAppearStep uIAppearStep = steps[j];
			if (uIAppearStep != null && !(uIAppearStep.target == null))
			{
				if (uIAppearStep.moveFrom != Vector2.zero)
				{
					uIAppearStep.target.anchoredPosition = m_StepPositions[j] + uIAppearStep.moveFrom;
				}
				if (!Mathf.Approximately(uIAppearStep.scaleFrom, 1f))
				{
					uIAppearStep.target.localScale = m_StepScales[j] * uIAppearStep.scaleFrom;
				}
				if (m_StepGroups != null && m_StepGroups[j] != null)
				{
					m_StepGroups[j].alpha = fadeFrom;
				}
			}
		}
	}

	private void RestoreImmediate()
	{
		if (m_OriginCached && scaleTargets != null)
		{
			for (int i = 0; i < scaleTargets.Length; i++)
			{
				if (!(scaleTargets[i] == null))
				{
					scaleTargets[i].localScale = GetOriginScale(i);
				}
			}
		}
		if (m_OriginCached && moveTarget != null)
		{
			moveTarget.anchoredPosition = m_OriginMove;
		}
		if (m_OriginCached && steps != null && m_StepPositions != null)
		{
			for (int j = 0; j < steps.Length && j < m_StepPositions.Length; j++)
			{
				UIAppearStep uIAppearStep = steps[j];
				if (uIAppearStep != null && !(uIAppearStep.target == null))
				{
					uIAppearStep.target.anchoredPosition = m_StepPositions[j];
					uIAppearStep.target.localScale = m_StepScales[j];
					if (m_StepGroups != null && m_StepGroups[j] != null)
					{
						m_StepGroups[j].alpha = 1f;
					}
				}
			}
		}
		CanvasGroup canvasGroup = ResolveFadeGroup(create: false);
		if (canvasGroup != null)
		{
			canvasGroup.alpha = 1f;
		}
	}

	private CanvasGroup ResolveFadeGroup(bool create)
	{
		if (fadeTarget != null)
		{
			return fadeTarget;
		}
		if (!autoFadeSelf)
		{
			return null;
		}
		CanvasGroup canvasGroup = GetComponent<CanvasGroup>();
		if ((canvasGroup == null) & create)
		{
			canvasGroup = base.gameObject.AddComponent<CanvasGroup>();
		}
		return canvasGroup;
	}

	private void KillTween()
	{
		if (m_Sequence != null)
		{
			m_Sequence.Kill();
			m_Sequence = null;
		}
	}
}
