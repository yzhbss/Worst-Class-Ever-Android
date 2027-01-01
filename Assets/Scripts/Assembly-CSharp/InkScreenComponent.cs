using UnityEngine;

public class InkScreenComponent : UnitComponent
{
	private const string BalloonOverlayTexture = "InkScreenOverlayBall";

	private float remaining;

	private float duration;

	private float? fadeOutDuration;

	public bool Visible => remaining > 0f;

	public float Elapsed => duration - remaining;

	public int HitVersion { get; private set; }

	public string TextureResource { get; private set; }

	public float Opacity
	{
		get
		{
			if (!Visible || duration <= 0f)
			{
				return 0f;
			}
			if (fadeOutDuration.HasValue)
			{
				float value = fadeOutDuration.Value;
				if (!(value > 0f))
				{
					return 1f;
				}
				return Mathf.Clamp01(remaining / value);
			}
			float num = Mathf.Clamp01(Elapsed / duration);
			AnimationCurve inkFadeCurve = ConfigManager.PlayerSetting.inkFadeCurve;
			if (inkFadeCurve != null && inkFadeCurve.length != 0)
			{
				return Mathf.Clamp01(inkFadeCurve.Evaluate(num));
			}
			return 1f - num;
		}
	}

	public void ApplyBalloonHit(float seconds)
	{
		ApplyInk(seconds, "InkScreenOverlayBall", ConfigManager.PlayerEffectSetting.balloonScreenFadeStartRatio);
	}

	public void ApplyInk(float seconds, string textureResource = null, float? fadeStartRatio = null)
	{
		if (base.owner.isLocalPlayer && base.owner.isPlayer && (base.owner.IsStudent || base.owner.IsTeacher) && (!fadeStartRatio.HasValue || !fadeOutDuration.HasValue || !(TextureResource == textureResource) || !(remaining >= seconds)))
		{
			duration = Mathf.Max(0f, seconds);
			remaining = duration;
			fadeOutDuration = (fadeStartRatio.HasValue ? new float?(duration * (1f - Mathf.Clamp01(fadeStartRatio.Value))) : ((float?)null));
			TextureResource = textureResource;
			HitVersion++;
		}
	}

	public override void OnUpdate(float dt)
	{
		remaining = Mathf.Max(0f, remaining - dt);
	}

	public void ClearBalloonHit()
	{
		if (TextureResource == "InkScreenOverlayBall")
		{
			ClearOverlay();
		}
	}

	public override void OnPassive()
	{
		ClearOverlay();
	}

	private void ClearOverlay()
	{
		remaining = 0f;
		duration = 0f;
		fadeOutDuration = null;
		HitVersion = 0;
		TextureResource = null;
	}
}
