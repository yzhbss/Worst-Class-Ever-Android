using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

internal sealed class CampusAudioLoop
{
	private static readonly List<CampusAudioLoop> broadcasts = new List<CampusAudioLoop>(2);

	private static bool holdingBroadcasts;

	private static float broadcastGain = 1f;

	private readonly AudioEvents cue;

	private Vector3 broadcastPosition;

	private Vector3 listenerOffset;

	private float fadeStartGain;

	private EventInstance? instance;

	private ulong source;

	private float gain;

	private float retryAt;

	private float nextBroadcastCheck;

	private bool IsBroadcast
	{
		get
		{
			AudioEvents audioEvents = cue;
			return audioEvents == AudioEvents.sfx_ChagangContrabandNotice_sfx || audioEvents == AudioEvents.sfx_ChagangCrosswalk_sfx;
		}
	}

	internal bool NeedsBroadcastUpdate
	{
		get
		{
			if (!holdingBroadcasts)
			{
				if (gain == broadcastGain)
				{
					return Time.unscaledTime >= nextBroadcastCheck;
				}
				return true;
			}
			return false;
		}
	}

	internal CampusAudioLoop(AudioEvents cue)
	{
		this.cue = cue;
	}

	internal static bool AtCampus(Unit player)
	{
		if (player != null)
		{
			return (player.LastArrivedFloor ?? (MonoSingletonT<ClassroomManager>.IsSingletonActive() ? MonoSingletonT<ClassroomManager>.Instance.currentFloor : 0)) == 15;
		}
		return false;
	}

	internal void Play(ulong uid, Vector3 position, Vector3 velocity = default(Vector3), float volume = 1f, bool updatePose = true)
	{
		bool flag = updatePose;
		if (IsBroadcast)
		{
			if (holdingBroadcasts)
			{
				return;
			}
			volume *= broadcastGain;
			flag = broadcastPosition != position;
			nextBroadcastCheck = Time.unscaledTime + 0.5f;
		}
		EventInstance? eventInstance = instance;
		EventInstance eventInstance2;
		if (eventInstance.HasValue)
		{
			eventInstance2 = eventInstance.GetValueOrDefault();
			if (eventInstance2.isValid())
			{
				goto IL_0112;
			}
		}
		if (Time.unscaledTime < retryAt || !MonoSingletonT<AudioManager>.IsSingletonActive() || !RuntimeManager.IsInitialized)
		{
			return;
		}
		retryAt = Time.unscaledTime + 1f;
		source = uid;
		gain = volume;
		PlaySoundRequest request = new PlaySoundRequest
		{
			UserUID = uid
		};
		instance = MonoSingletonT<AudioManager>.Instance.Play(cue, position, request, isCache: true, SetInitialVolume);
		if (!instance.HasValue)
		{
			return;
		}
		eventInstance2 = instance.Value;
		flag = true;
		if (IsBroadcast && !broadcasts.Contains(this))
		{
			broadcasts.Add(this);
		}
		goto IL_0112;
		IL_0112:
		if (gain != volume)
		{
			gain = volume;
			eventInstance2.setVolume(volume);
		}
		if (flag && cue != AudioEvents.sfx_ChagangAmbience_sfx)
		{
			if (IsBroadcast)
			{
				broadcastPosition = position;
			}
			ATTRIBUTES_3D attributes = position.To3DAttributes();
			attributes.velocity = velocity.ToFMODVector();
			eventInstance2.set3DAttributes(attributes);
		}
	}

	private void SetInitialVolume(EventInstance sound)
	{
		sound.setVolume(gain);
	}

	internal static void BeginDelivery()
	{
		holdingBroadcasts = true;
		Camera main = Camera.main;
		foreach (CampusAudioLoop broadcast in broadcasts)
		{
			broadcast.fadeStartGain = broadcast.gain;
			if (main != null)
			{
				broadcast.listenerOffset = main.transform.InverseTransformPoint(broadcast.broadcastPosition);
			}
		}
	}

	internal static void FadeOutBroadcasts(float progress)
	{
		if (broadcasts.Count == 0)
		{
			return;
		}
		Camera main = Camera.main;
		for (int num = broadcasts.Count - 1; num >= 0; num--)
		{
			CampusAudioLoop campusAudioLoop = broadcasts[num];
			EventInstance? eventInstance = campusAudioLoop.instance;
			if (eventInstance.HasValue)
			{
				EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
				if (valueOrDefault.isValid())
				{
					campusAudioLoop.gain = campusAudioLoop.fadeStartGain * Mathf.SmoothStep(1f, 0f, progress);
					valueOrDefault.setVolume(campusAudioLoop.gain);
					if (progress >= 1f)
					{
						campusAudioLoop.Stop();
					}
					else if (main != null)
					{
						campusAudioLoop.broadcastPosition = main.transform.TransformPoint(campusAudioLoop.listenerOffset);
						valueOrDefault.set3DAttributes(campusAudioLoop.broadcastPosition.To3DAttributes());
					}
					continue;
				}
			}
			campusAudioLoop.Stop();
		}
	}

	internal static void ResumeBroadcasts(float progress)
	{
		holdingBroadcasts = false;
		broadcastGain = Mathf.SmoothStep(0f, 1f, progress);
	}

	internal void Stop()
	{
		nextBroadcastCheck = 0f;
		if (instance.HasValue || retryAt != 0f)
		{
			if (IsBroadcast)
			{
				broadcasts.Remove(this);
			}
			if (instance.HasValue && MonoSingletonT<AudioManager>.IsSingletonActive())
			{
				MonoSingletonT<AudioManager>.Instance.StopAudioIfCurrent(cue, source, instance.Value);
			}
			instance = null;
			retryAt = 0f;
		}
	}
}
