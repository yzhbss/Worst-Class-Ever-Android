using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

internal sealed class CampusCarHorn
{
	private const double ShortInterval = 18.0;

	private static readonly AudioEvents[] Short = LoadGroup("Short");

	private static readonly AudioEvents[] Long = LoadGroup("Long");

	private double previousAge = -1.0;

	private double quietUntil;

	private bool warned;

	private uint warningIndex;

	private AudioEvents cue;

	private EventInstance? playing;

	private ulong source;

	private float gain;

	private float initialVolume;

	private void SetInitialVolume(EventInstance sound)
	{
		sound.setVolume(initialVolume);
	}

	private static AudioEvents[] LoadGroup(string group)
	{
		string text = "event:/sfx/chagang/ChagangCarHorn" + group;
		List<AudioEvents> list = new List<AudioEvents>();
		foreach (KeyValuePair<AudioEvents, AudioEventsMap.EventResource> allEvent in AudioEventsMap.AllEvents)
		{
			string path = allEvent.Value.Path;
			if (path.StartsWith(text, StringComparison.Ordinal) && path.EndsWith("_sfx", StringComparison.Ordinal))
			{
				int num = path.Length - text.Length - "_sfx".Length;
				if (num > 0 && uint.TryParse(path.Substring(text.Length, num), out var _))
				{
					list.Add(allEvent.Key);
				}
			}
		}
		list.Sort();
		return list.ToArray();
	}

	private static AudioEvents Pick(AudioEvents[] group, ulong uid, uint index, uint salt)
	{
		if (group.Length == 0)
		{
			return AudioEvents.None;
		}
		float num = CampusCrosswalkComponent.Variation(uid, index, salt);
		return group[Mathf.Min((int)(num * (float)group.Length), group.Length - 1)];
	}

	internal AudioEvents SelectCue(ulong uid, double age, bool moving, bool approaching, bool occupied, bool allowShort = true)
	{
		double num = previousAge;
		previousAge = age;
		if (!moving || !approaching)
		{
			warned = false;
		}
		if (!moving)
		{
			return AudioEvents.None;
		}
		if ((approaching & occupied) && !warned && Long.Length != 0)
		{
			warned = true;
			quietUntil = age + 3.0;
			return Pick(Long, uid, warningIndex++, 93u);
		}
		if (!allowShort || warned || age < quietUntil || num < 0.0)
		{
			return AudioEvents.None;
		}
		uint num2 = (uint)(age / 18.0);
		double num3 = (double)num2 * 18.0 + 1.5 + 15.0 * (double)CampusCrosswalkComponent.Variation(uid, num2, 91u);
		if (!(num < num3) || !(age >= num3))
		{
			return AudioEvents.None;
		}
		return Pick(Short, uid, num2, 92u);
	}

	internal void Update(ulong uid, double age, Vector3 position, Vector3 velocity, float visibility, bool approaching, bool occupied, bool allowShort)
	{
		AudioEvents audioEvents = SelectCue(uid, age, velocity.sqrMagnitude > 0.01f, approaching, occupied, allowShort);
		if (audioEvents != AudioEvents.None && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			StopSound();
			cue = audioEvents;
			source = uid;
			gain = (warned ? 1f : 0.2f);
			initialVolume = gain * visibility;
			playing = MonoSingletonT<AudioManager>.Instance.Play(cue, position, new PlaySoundRequest
			{
				UserUID = uid
			}, isCache: true, SetInitialVolume);
		}
		if (playing.HasValue)
		{
			EventInstance value = playing.Value;
			if (!value.isValid())
			{
				playing = null;
				return;
			}
			ATTRIBUTES_3D attributes = position.To3DAttributes();
			attributes.velocity = velocity.ToFMODVector();
			value.set3DAttributes(attributes);
			value.setVolume(gain * visibility);
		}
	}

	private void StopSound()
	{
		if (playing.HasValue && MonoSingletonT<AudioManager>.IsSingletonActive())
		{
			MonoSingletonT<AudioManager>.Instance.StopAudioIfCurrent(cue, source, playing.Value);
		}
		playing = null;
	}

	internal void Stop()
	{
		StopSound();
		previousAge = -1.0;
		quietUntil = 0.0;
		warned = false;
	}
}
