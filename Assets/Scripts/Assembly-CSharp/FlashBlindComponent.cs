using System;
using System.Collections.Generic;
using Cinemachine;
using DG.Tweening;
using FMOD.Studio;
using Mirror;
using UnityEngine;

public class FlashBlindComponent : UnitComponent
{
	public const int FlashEffectId = 100005;

	private const float NearDistance = 2f;

	private const float DistanceFalloffScale = 5f;

	private const float ScreenEdgeFeather = 0.02f;

	private const float FullStrengthRecovery = 0.35f;

	private const float CoveredOffscreenRecovery = 0.5f;

	private const float CoveredOnscreenRecovery = 0.65f;

	private const float MinimumVisibleDuration = 0.05f;

	private const float StrongFlashThreshold = 0.8f;

	private const float FlashHearFadeDuration = 0.15f;

	private static readonly int OccluderMask = LayerMask.GetMask("Door", "Wall");

	private readonly List<(float remaining, float recovery, int startFrame)> screenFlashes = new List<(float, float, int)>();

	private float sourceCueRemaining;

	private int sourceCueStartFrame;

	private EventInstance? flashHearSound;

	private Tween flashHearFade;

	public bool Visible => screenFlashes.Count > 0;

	internal static float SourceCueDuration => Mathf.Clamp(ConfigManager.PlayerEffectSetting.flashbangScreenCueDuration, 0.03f, 0.3f);

	public bool SourceCueVisible => sourceCueRemaining > 0f;

	public Vector2 SourceCueViewport { get; private set; }

	public float FadeAmount
	{
		get
		{
			float num = 0f;
			foreach (var screenFlash in screenFlashes)
			{
				if (screenFlash.remaining >= screenFlash.recovery)
				{
					return 1f;
				}
				num = Mathf.Max(num, GetFadeAmount(screenFlash.remaining, screenFlash.recovery));
			}
			return num;
		}
	}

	internal static (float hold, float recovery) CalculateScreenTiming(float distance, Vector3 viewport, bool occluded, float fullStrengthHold)
	{
		float f = Mathf.Max(0f, distance - 2f) / 5f;
		float num = Mathf.Pow(0.5f, Mathf.Pow(f, 1.3f));
		float num2 = 0f;
		if (viewport.z > 0f)
		{
			float value = Mathf.Max(Mathf.Abs(2f * viewport.x - 1f), Mathf.Abs(2f * viewport.y - 1f));
			num2 = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 1.02f, value));
		}
		if (occluded)
		{
			float num3 = Mathf.Lerp(0.5f, 0.65f, num2);
			return (hold: 0f, recovery: num3 * num);
		}
		float item = fullStrengthHold * num2;
		float item2 = Mathf.Lerp(num, 0.35f, num2);
		return (hold: item, recovery: item2);
	}

	public static float GetFadeAmount(float remaining, float duration)
	{
		if (duration <= 0f || remaining <= 0f)
		{
			return 0f;
		}
		float num = 1f - Mathf.Clamp01(remaining / duration);
		AnimationCurve animationCurve = ConfigManager.PlayerSetting?.flashbangFadeCurve;
		if (animationCurve == null || animationCurve.length == 0)
		{
			return 1f - num;
		}
		return Mathf.Clamp01(animationCurve.Evaluate(num));
	}

	public void BeginExplosionFlash(Vector3 position, Camera camera, float fullStrengthHold, ulong achievementToken)
	{
		if (!base.owner.isLocalPlayer || !base.owner.isPlayer || base.owner.IsDead || (!base.owner.IsTeacher && !base.owner.IsStudent) || fullStrengthHold <= 0f)
		{
			return;
		}
		Vector3 vector = camera.transform.position;
		bool isControllingRemoteDevice = base.owner.IsControllingRemoteDevice;
		Vector3 viewport;
		if (isControllingRemoteDevice)
		{
			CinemachineVirtualCamera cinemachineVirtualCamera = base.owner.GetComponent<CameraComponent>()?.VirtualCamera;
			if ((object)cinemachineVirtualCamera != null)
			{
				CameraState state = cinemachineVirtualCamera.State;
				vector = state.FinalPosition;
				Vector3 vector2 = Quaternion.Inverse(state.FinalOrientation) * (position - vector);
				float z = Mathf.Min(vector2.z - state.Lens.NearClipPlane, state.Lens.FarClipPlane - vector2.z);
				viewport = new Vector3(0.5f, 0.5f, z);
				if (viewport.z > 0f)
				{
					float num = vector2.z * Mathf.Tan(0.5f * state.Lens.FieldOfView * (MathF.PI / 180f));
					viewport.x += vector2.x / (2f * num * state.Lens.Aspect);
					viewport.y += vector2.y / (2f * num);
				}
				goto IL_019c;
			}
		}
		viewport = camera.WorldToViewportPoint(position);
		viewport.z = Mathf.Min(viewport.z - camera.nearClipPlane, camera.farClipPlane - viewport.z);
		goto IL_019c;
		IL_019c:
		bool flag = Physics.Linecast(vector, position, OccluderMask, QueryTriggerInteraction.Ignore);
		(float, float) tuple = CalculateScreenTiming(Vector3.Distance(vector, position), viewport, flag, fullStrengthHold);
		float num2 = tuple.Item1 + tuple.Item2;
		if (num2 < 0.05f)
		{
			return;
		}
		if (!Visible && !isControllingRemoteDevice && !flag && viewport.z > 0f && viewport.x >= 0f && viewport.x <= 1f && viewport.y >= 0f && viewport.y <= 1f)
		{
			SourceCueViewport = new Vector2(viewport.x, viewport.y);
			sourceCueRemaining = SourceCueDuration;
			sourceCueStartFrame = Time.frameCount;
		}
		screenFlashes.Add((num2, tuple.Item2, Time.frameCount));
		if (!SourceCueVisible)
		{
			PlayFlashHear();
		}
		if (tuple.Item1 >= fullStrengthHold * 0.8f)
		{
			MonoSingletonT<SteamAchievementManager>.Instance.ReportLocalTeacherBlinded(achievementToken);
		}
		if (NetRuntime.IsConnected)
		{
			double num3 = NetRuntime.SessionTime + (double)sourceCueRemaining;
			SpawnFxEffectRequest_C2S spawnFxEffectRequest_C2S = new SpawnFxEffectRequest_C2S
			{
				EffectId = 100005,
				FromUID = base.owner.UID,
				Power = 1f,
				Offset = Vector3.zero,
				PartType = EUnitPartType.FaceEffect,
				duration = num2,
				flashTiming = new FlashFaceTiming
				{
					startAt = num3,
					endAt = num3 + (double)num2,
					recovery = tuple.Item2
				}
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSpawnFxEffectRequest(NetworkServer.localConnection, spawnFxEffectRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(spawnFxEffectRequest_C2S);
			}
		}
	}

	public override void OnUpdate(float dt)
	{
		bool sourceCueVisible = SourceCueVisible;
		if (sourceCueVisible)
		{
			if (sourceCueStartFrame == Time.frameCount)
			{
				return;
			}
			float num = Mathf.Min(dt, sourceCueRemaining);
			sourceCueRemaining -= num;
			if (sourceCueRemaining > 0.0001f)
			{
				return;
			}
			sourceCueRemaining = 0f;
			dt -= num;
		}
		bool flag = false;
		for (int num2 = screenFlashes.Count - 1; num2 >= 0; num2--)
		{
			(float, float, int) value = screenFlashes[num2];
			if (value.Item3 != Time.frameCount)
			{
				value.Item1 -= dt;
			}
			if (value.Item1 <= 0f)
			{
				screenFlashes.RemoveAt(num2);
			}
			else
			{
				screenFlashes[num2] = value;
				flag |= value.Item1 >= value.Item2;
			}
		}
		if (sourceCueVisible && Visible)
		{
			PlayFlashHear();
		}
		if (!flag)
		{
			FadeOutFlashHear();
		}
	}

	private void PlayFlashHear()
	{
		flashHearFade?.Kill();
		EventInstance? eventInstance = flashHearSound;
		if (!eventInstance.HasValue || !eventInstance.GetValueOrDefault().isValid())
		{
			flashHearSound = MonoSingletonT<AudioManager>.Instance.Play(AudioEvents.sfx_FlashHear_sfx);
		}
	}

	private void FadeOutFlashHear()
	{
		if (flashHearFade != null)
		{
			return;
		}
		EventInstance? eventInstance = flashHearSound;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			if (valueOrDefault.isValid())
			{
				StartFlashHearFade(valueOrDefault);
			}
		}
	}

	private void StartFlashHearFade(EventInstance sound)
	{
		sound.getVolume(out var volume);
		flashHearFade = DOVirtual.Float(volume, 0f, 0.15f, (float value) =>
		{
			if (sound.isValid())
			{
				sound.setVolume(value);
			}
		}).SetEase(Ease.Linear).SetUpdate(isIndependentUpdate: true)
			.SetAutoKill(autoKillOnCompletion: true)
			.OnKill(() =>
			{
				if (MonoSingletonT<AudioManager>.IsSingletonActive())
				{
					MonoSingletonT<AudioManager>.Instance.StopAndRelease(ref flashHearSound, STOP_MODE.IMMEDIATE);
				}
				flashHearSound = null;
				flashHearFade = null;
			});
	}

	public override void OnResetData()
	{
		base.OnResetData();
		OnPassive();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		ClearFlashes();
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		ClearFlashes();
	}

	private void ClearFlashes()
	{
		screenFlashes.Clear();
		sourceCueRemaining = 0f;
		FadeOutFlashHear();
	}
}
