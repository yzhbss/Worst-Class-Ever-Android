using System;
using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class AudioObject : MonoBehaviour
{
	private List<EventInstance> activeLoopEvents = new List<EventInstance>();

	public EventInstance? PostLoop(AudioEvents eventName, Action<EventInstance> setupAction = null)
	{
		if (!MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(eventName, out var eventInstance))
		{
			return null;
		}
		RuntimeManager.AttachInstanceToGameObject(eventInstance, base.gameObject);
		setupAction?.Invoke(eventInstance);
		eventInstance.start();
		activeLoopEvents.Add(eventInstance);
		return eventInstance;
	}

	private void Update()
	{
		if (activeLoopEvents.Count == 0)
		{
			return;
		}
		for (int num = activeLoopEvents.Count - 1; num >= 0; num--)
		{
			EventInstance eventInstance = activeLoopEvents[num];
			if (!eventInstance.isValid())
			{
				activeLoopEvents.RemoveAt(num);
			}
			else
			{
				eventInstance.getPlaybackState(out var state);
				if (state == PLAYBACK_STATE.STOPPED)
				{
					eventInstance.release();
					activeLoopEvents.RemoveAt(num);
				}
			}
		}
	}

	internal void DetachForFade(EventInstance instance)
	{
		activeLoopEvents.Remove(instance);
	}

	public void StopAll(FMOD.Studio.STOP_MODE stopMode = FMOD.Studio.STOP_MODE.IMMEDIATE)
	{
		foreach (EventInstance activeLoopEvent in activeLoopEvents)
		{
			if (activeLoopEvent.isValid())
			{
				activeLoopEvent.stop(stopMode);
				activeLoopEvent.release();
			}
		}
		activeLoopEvents.Clear();
	}

	private void OnDisable()
	{
		StopAll();
	}

	private void OnDestroy()
	{
		StopAll();
	}
}
