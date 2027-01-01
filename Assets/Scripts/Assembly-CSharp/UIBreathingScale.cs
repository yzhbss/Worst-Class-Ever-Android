using DG.Tweening;
using UnityEngine;

[DefaultExecutionOrder(-10000)]
[DisallowMultipleComponent]
[RequireComponent(typeof(RectTransform))]
[AddComponentMenu("UI/Effects/UI Breathing Scale")]
public class UIBreathingScale : MonoBehaviour
{
	[Header("呼吸缩放（运行时修改立即生效）")]
	[Tooltip("最小缩放倍率，相对于按钮自身缩放")]
	[SerializeField]
	[Min(0.01f)]
	private float minScale = 1f;

	[Tooltip("最大缩放倍率，相对于按钮自身缩放")]
	[SerializeField]
	[Min(0.01f)]
	private float maxScale = 1.06f;

	[Tooltip("放大或缩小单程时长（秒），完整呼吸为两倍时长")]
	[SerializeField]
	[Min(0.01f)]
	private float duration = 0.9f;

	[Tooltip("每次完整呼吸后停留在最小倍率的时间（秒），0 表示连续呼吸")]
	[SerializeField]
	[Min(0f)]
	private float interval;

	[SerializeField]
	private Ease ease = Ease.InOutSine;

	[Tooltip("暂停游戏时仍然播放")]
	[SerializeField]
	private bool ignoreTimeScale = true;

	private Sequence sequence;

	private float phase;

	private bool settingsDirty;

	private bool scaleApplied;

	private Vector3 baseScale;

	private Vector3 appliedScale;

	private void OnEnable()
	{
		RebuildTween();
	}

	private void OnValidate()
	{
		settingsDirty = true;
	}

	private void Update()
	{
		RemoveBreathingScale();
		if (settingsDirty)
		{
			RebuildTween();
		}
	}

	private void LateUpdate()
	{
		baseScale = base.transform.localScale;
		float a = Mathf.Max(0.01f, minScale);
		float b = Mathf.Max(a, maxScale);
		float num = Mathf.LerpUnclamped(a, b, phase);
		appliedScale = baseScale * num;
		base.transform.localScale = appliedScale;
		scaleApplied = true;
	}

	private void RebuildTween()
	{
		settingsDirty = false;
		sequence?.Kill();
		phase = 0f;
		float num = Mathf.Max(0.01f, duration);
		sequence = DOTween.Sequence();
		sequence.SetUpdate(ignoreTimeScale);
		sequence.SetLink(base.gameObject, LinkBehaviour.KillOnDestroy);
		sequence.Append(DOTween.To(() => phase, (float value) =>
		{
			phase = value;
		}, 1f, num).SetEase(ease));
		sequence.Append(DOTween.To(() => phase, (float value) =>
		{
			phase = value;
		}, 0f, num).SetEase(ease));
		if (interval > 0f)
		{
			sequence.AppendInterval(interval);
		}
		sequence.SetLoops(-1, LoopType.Restart);
	}

	private void RemoveBreathingScale()
	{
		if (scaleApplied)
		{
			if ((base.transform.localScale - appliedScale).sqrMagnitude < 1E-08f)
			{
				base.transform.localScale = baseScale;
			}
			scaleApplied = false;
		}
	}

	private void OnDisable()
	{
		sequence?.Kill();
		sequence = null;
		RemoveBreathingScale();
	}
}
