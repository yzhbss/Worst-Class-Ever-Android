using System;
using UnityEngine;

internal sealed class MechanismAvailabilityPulse
{
	internal const float PreviewDuration = 15f;

	private const float Duration = 1.6f;

	private const float ScaleCenter = 1.2f;

	private const float ScaleAmplitude = 0.3f;

	private static MechanismAvailabilityPulse previewTarget;

	private static double previewEndTime;

	private Transform root;

	private Vector3 originalScale;

	private double startedAt;

	private bool playing;

	public bool IsPreviewing
	{
		get
		{
			if (previewTarget == this)
			{
				return Time.unscaledTimeAsDouble < previewEndTime;
			}
			return false;
		}
	}

	public bool IsPlaying => playing;

	public void Preview()
	{
		previewTarget = this;
		previewEndTime = Time.unscaledTimeAsDouble + 15.0;
	}

	public void CancelPreview()
	{
		if (previewTarget == this)
		{
			previewTarget = null;
		}
	}

	public void Bind(Transform target)
	{
		Release();
		root = target;
		if (root != null)
		{
			originalScale = root.localScale;
		}
	}

	public void Update(bool visible)
	{
		if (!visible || root == null)
		{
			Stop();
			return;
		}
		if (!playing)
		{
			startedAt = Time.timeAsDouble;
			playing = true;
		}
		float num = (float)((Time.timeAsDouble - startedAt) % 1.600000023841858) / 1.6f;
		float num2 = 1.2f - 0.3f * Mathf.Cos(num * MathF.PI * 2f);
		root.localScale = originalScale * num2;
	}

	public void Stop()
	{
		if (playing && root != null)
		{
			root.localScale = originalScale;
		}
		playing = false;
	}

	public void Release()
	{
		CancelPreview();
		Stop();
		root = null;
	}
}
