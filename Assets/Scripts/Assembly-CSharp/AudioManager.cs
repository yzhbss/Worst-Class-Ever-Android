using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;
using UnityEngine.Serialization;

public class AudioManager : MonoSingletonT<AudioManager>
{
	private class AudioTracker
	{
		public EventInstance Instance;

		public bool HasTarget;

		public GameObject Target;

		public float ExpireTime;

		public AudioEvents EventName;

		public ulong UserUID;

		public bool IsCached;

		public bool RepeatWhenStopped;

		public float ShowtimeGainDb;

		public double? ShowtimeFadeStart;
	}

	[Serializable]
	public class AudioBus
	{
		[SerializeField]
		private string busPath;

		private float volume = 1f;

		private Bus bus;

		public float Volume => volume;

		public AudioBus(string path)
		{
			busPath = path;
		}

		public void Initialize()
		{
			string path = (busPath.StartsWith("bus:/") ? busPath : ("bus:/" + busPath));
			try
			{
				bus = RuntimeManager.GetBus(path);
			}
			catch (Exception ex)
			{
				// 移植补丁：总线缺失不应导致整个音频系统被判定为不可用
				bus = default(FMOD.Studio.Bus);
			}
		}

		public void SetVolume(float newVolume, float mixGain = 1f)
		{
			volume = Mathf.Clamp01(newVolume);
			if (bus.isValid())
			{
				bus.setVolume(volume * MonoSingletonT<AudioManager>.Instance._mainVolum * mixGain);
			}
		}
	}

	[Header("全局音频实例")]
	public EventInstance? currentBGMInstance;

	public EventInstance? currentAmbientInstance;

	public EventInstance menuSnapshotInstance;

	private AudioEvents currentBGMPath;

	private AudioEvents currentAmbientPath;

	[Header("音量控制")]
	public float _mainVolum = 1f;

	private bool mUnavailable;

	[Header("音频总线配置")]
	[SerializeField]
	private AudioBus sfxBus = new AudioBus("SFX");

	[SerializeField]
	private AudioBus musicBus = new AudioBus("BGM");

	private const float ShowtimeDuckDb = -12f;

	private const float ShowtimeDuckSeconds = 0.5f;

	private const float ShowtimeReleaseSeconds = 1f;

	private float musicDuckDb;

	[FormerlySerializedAs("voiceBus")]
	[SerializeField]
	private AudioBus ambientBus = new AudioBus("Ambient");

	[Header("持续音效保护机制")]
	public float maxLoopAudioLifeTime = 3000f;

	private List<AudioTracker> mAllTrackers = new List<AudioTracker>();

	private Dictionary<(AudioEvents, ulong), EventInstance> mCacheAudioInstance = new Dictionary<(AudioEvents, ulong), EventInstance>();

	protected override void OnInit()
	{
		base.OnInit();
		try
		{
			Initialize();
		}
		catch (Exception ex)
		{
			mUnavailable = true;
			mAllTrackers.Clear();
			mCacheAudioInstance.Clear();
		}
		RegisterAction();
	}

	protected override void OnSingletonDestroy()
	{
		base.OnSingletonDestroy();
		if (mUnavailable)
		{
			mAllTrackers.Clear();
			mCacheAudioInstance.Clear();
			return;
		}
		UnregisterAction();
		if (musicDuckDb != 0f)
		{
			musicDuckDb = 0f;
			musicBus.SetVolume(musicBus.Volume);
		}
		StopAndRelease(ref currentBGMInstance, FMOD.Studio.STOP_MODE.IMMEDIATE);
		StopAndRelease(ref currentAmbientInstance, FMOD.Studio.STOP_MODE.IMMEDIATE);
		if (menuSnapshotInstance.isValid())
		{
			menuSnapshotInstance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
			menuSnapshotInstance.release();
		}
		foreach (AudioTracker mAllTracker in mAllTrackers)
		{
			if (mAllTracker.Instance.isValid())
			{
				mAllTracker.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
				mAllTracker.Instance.release();
			}
		}
		mAllTrackers.Clear();
		foreach (KeyValuePair<(AudioEvents, ulong), EventInstance> item in mCacheAudioInstance)
		{
			if (item.Value.isValid())
			{
				item.Value.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
				item.Value.release();
			}
		}
		mCacheAudioInstance.Clear();
	}

	private void Update()
	{
		if (mUnavailable || mAllTrackers.Count == 0)
		{
			return;
		}
		GameObject gameObject = ((!MonoSingletonT<UnitManager>.IsSingletonActive()) ? null : MonoSingletonT<UnitManager>.Instance.localPlayer?.gameObject);
		bool flag = false;
		bool flag2 = false;
		for (int num = mAllTrackers.Count - 1; num >= 0; num--)
		{
			AudioTracker audioTracker = mAllTrackers[num];
			bool flag3 = false;
			if (!audioTracker.Instance.isValid())
			{
				if (audioTracker.IsCached)
				{
					mCacheAudioInstance.Remove((audioTracker.EventName, audioTracker.UserUID));
				}
				mAllTrackers.RemoveAt(num);
				continue;
			}
			double? showtimeFadeStart = audioTracker.ShowtimeFadeStart;
			if (showtimeFadeStart.HasValue)
			{
				double valueOrDefault = showtimeFadeStart.GetValueOrDefault();
				float num2 = (float)((Time.unscaledTimeAsDouble - valueOrDefault) / 1.0);
				if (num2 >= 1f)
				{
					StopTrackedAudio(num);
				}
				else
				{
					audioTracker.Instance.setVolume(DbToGain(audioTracker.ShowtimeGainDb) * (1f - Mathf.SmoothStep(0f, 1f, num2)));
				}
				continue;
			}
			if (audioTracker.HasTarget && (audioTracker.Target == null || !audioTracker.Target.activeInHierarchy))
			{
				flag3 = true;
				UnityEngine.Debug.LogWarning($"[AudioManager] 音效 [{audioTracker.EventName}] 的物体已隐藏或销毁，停止播放。");
			}
			else if (Time.unscaledTime > audioTracker.ExpireTime)
			{
				flag3 = true;
				UnityEngine.Debug.LogWarning($"[AudioManager] 触发时间兜底保护：音效 [{audioTracker.EventName}] 播放超过 ({maxLoopAudioLifeTime}s)，强制切断声音。");
			}
			else
			{
				audioTracker.Instance.getPlaybackState(out var state);
				if (state == PLAYBACK_STATE.STOPPED)
				{
					if (audioTracker.RepeatWhenStopped)
					{
						audioTracker.Instance.setTimelinePosition(0);
						if (audioTracker.Instance.start() == RESULT.OK)
						{
							continue;
						}
						UnityEngine.Debug.LogWarning($"[AudioManager] 音效 [{audioTracker.EventName}] 重播失败，停止播放。");
					}
					audioTracker.Instance.release();
					if (audioTracker.IsCached)
					{
						mCacheAudioInstance.Remove((audioTracker.EventName, audioTracker.UserUID));
					}
					mAllTrackers.RemoveAt(num);
					continue;
				}
				if (audioTracker.EventName == AudioEvents.sfx_guangbocaoX6_sfx)
				{
					flag2 = true;
					if (gameObject != null && audioTracker.Target == gameObject && IsShowtimeAudible(audioTracker, state))
					{
						flag = true;
					}
				}
			}
			if (flag3)
			{
				StopTrackedAudio(num);
			}
		}
		if (AdvanceDuck(ref musicDuckDb, flag, Time.unscaledDeltaTime))
		{
			musicBus.SetVolume(musicBus.Volume, DbToGain(musicDuckDb));
		}
		if (!flag2)
		{
			return;
		}
		foreach (AudioTracker mAllTracker in mAllTrackers)
		{
			if (mAllTracker.EventName == AudioEvents.sfx_guangbocaoX6_sfx && !mAllTracker.ShowtimeFadeStart.HasValue && AdvanceDuck(ref mAllTracker.ShowtimeGainDb, flag && mAllTracker.Target != gameObject, Time.unscaledDeltaTime))
			{
				mAllTracker.Instance.setVolume(DbToGain(mAllTracker.ShowtimeGainDb));
			}
		}
	}

	private bool IsShowtimeAudible(AudioTracker tracker, PLAYBACK_STATE state)
	{
		EventInstance instance = tracker.Instance;
		bool paused = default;
		bool virtualstate = default;
		if ((((((state != PLAYBACK_STATE.STARTING && state != PLAYBACK_STATE.PLAYING && state != PLAYBACK_STATE.SUSTAINING) || tracker.Target == null || !tracker.Target.activeInHierarchy || sfxBus.Volume <= 0f || _mainVolum <= 0f || instance.getPaused(out paused) != RESULT.OK) | paused) || instance.isVirtual(out virtualstate) != RESULT.OK) | virtualstate) || instance.getMinMaxDistance(out var _, out var max) != RESULT.OK)
		{
			return false;
		}
		return StudioListener.DistanceSquaredToNearestListener(tracker.Target.transform.position) < max * max;
	}

	private static bool AdvanceDuck(ref float db, bool duck, float deltaTime)
	{
		float maxDelta = 12f * deltaTime / (duck ? 0.5f : 1f);
		float num = Mathf.MoveTowards(db, duck ? (-12f) : 0f, maxDelta);
		if (num == db)
		{
			return false;
		}
		db = num;
		return true;
	}

	private static float DbToGain(float db)
	{
		return Mathf.Pow(10f, db / 20f);
	}

	internal void ReleaseInterruptedShowtime(GameObject performer)
	{
		if (performer == null)
		{
			return;
		}
		bool flag = MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.Instance.localPlayer?.gameObject == performer;
		for (int num = mAllTrackers.Count - 1; num >= 0; num--)
		{
			AudioTracker audioTracker = mAllTrackers[num];
			if (audioTracker.EventName == AudioEvents.sfx_guangbocaoX6_sfx && !audioTracker.ShowtimeFadeStart.HasValue)
			{
				if (audioTracker.Target == performer)
				{
					StopTrackedAudio(num);
				}
				else if (flag && audioTracker.ShowtimeGainDb != 0f && audioTracker.Instance.isValid())
				{
					audioTracker.ShowtimeGainDb = 0f;
					audioTracker.Instance.setVolume(1f);
				}
			}
		}
		if (flag)
		{
			musicDuckDb = 0f;
			musicBus.SetVolume(musicBus.Volume);
		}
	}

	internal void FadeOutShowtime(EventInstance sound)
	{
		foreach (AudioTracker mAllTracker in mAllTrackers)
		{
			if (mAllTracker.Instance.handle != sound.handle)
			{
				continue;
			}
			if (!mAllTracker.ShowtimeFadeStart.HasValue)
			{
				mAllTracker.ShowtimeFadeStart = Time.unscaledTimeAsDouble;
				if (mAllTracker.Target != null)
				{
					mAllTracker.Target.GetComponent<AudioObject>()?.DetachForFade(sound);
				}
				RuntimeManager.DetachInstanceFromGameObject(sound);
				mAllTracker.HasTarget = false;
				mAllTracker.Target = null;
			}
			return;
		}
		sound.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
	}

	private void StopTrackedAudio(int index)
	{
		AudioTracker audioTracker = mAllTrackers[index];
		if (audioTracker.Instance.isValid())
		{
			audioTracker.Instance.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
			audioTracker.Instance.release();
		}
		if (audioTracker.IsCached)
		{
			mCacheAudioInstance.Remove((audioTracker.EventName, audioTracker.UserUID));
		}
		mAllTrackers.RemoveAt(index);
	}

	private void OnPlayerUnitRemoved(ulong playerUID, bool isStudentPlayer)
	{
		if (playerUID == 0L)
		{
			return;
		}
		for (int num = mAllTrackers.Count - 1; num >= 0; num--)
		{
			if (mAllTrackers[num].UserUID == playerUID)
			{
				StopTrackedAudio(num);
			}
		}
	}

	public void RegisterAction()
	{
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
		MsgCenter.Register<ulong, bool>(2017, OnPlayerUnitRemoved);
	}

	public void UnregisterAction()
	{
		MsgCenter.UnRegister(1001, this);
		MsgCenter.UnRegister(2017, this);
	}

	public void OnSettingChanged(ESettingType settingType, string data)
	{
		if (mUnavailable)
		{
			return;
		}
		if (float.TryParse(data, out var result))
		{
			switch (settingType)
			{
			case ESettingType.MainSound:
				_mainVolum = result;
				RefreshMusicVolume();
				RefreshSFXVolume();
				break;
			case ESettingType.MusicSound:
				SetMusicVolume(result);
				break;
			case ESettingType.EffectSound:
				SetSFXVolume(result);
				break;
			}
		}
	}

	private void Initialize()
	{
		// 移植补丁：Android 上先完成 org.fmod.FMOD.init(Activity)，否则 native System.create 返回 ERR_INTERNAL
		PortFmodJniInit.EnsureInitialized();
		// 移植补丁：强制触发 FMOD 初始化，失败时把原始异常带给上层日志
		try
		{
			FMOD.Studio.System studio = RuntimeManager.StudioSystem;
		}
		catch (Exception ex)
		{
			throw new Exception("FMOD 原生库/系统初始化失败: " + ex.Message, ex);
		}
		if (!RuntimeManager.IsInitialized)
		{
			throw new Exception("FMOD StudioSystem 未初始化");
		}
		if (!RuntimeManager.HaveMasterBanksLoaded)
		{
			TryLoadBanksFromResources();
		}
		sfxBus.Initialize();
		musicBus.Initialize();
		ambientBus.Initialize();
		if (float.TryParse(SingletonT<SettingManager>.Instance.GetSetting(ESettingType.MainSound), out var result))
		{
			_mainVolum = Mathf.Clamp01(result);
		}
		sfxBus.SetVolume(float.TryParse(SingletonT<SettingManager>.Instance.GetSetting(ESettingType.EffectSound), out var result2) ? result2 : sfxBus.Volume);
		SetMusicVolume(float.TryParse(SingletonT<SettingManager>.Instance.GetSetting(ESettingType.MusicSound), out var result3) ? result3 : musicBus.Volume);
		try
		{
			menuSnapshotInstance = RuntimeManager.CreateInstance("snapshot:/PauseMenu");
		}
		catch (Exception ex)
		{
		}
	}

	/// <summary>移植补丁：Android 上若文件路径读取 Bank 失败，则回退到 Resources 里的内置 Bank 副本。</summary>
	private static void TryLoadBanksFromResources()
	{
		try
		{
			TextAsset stringsAsset = Resources.Load<TextAsset>("Master.strings");
			if (stringsAsset != null)
			{
				RuntimeManager.LoadBank(stringsAsset);
			}
		}
		catch (Exception ex)
		{
		}
		try
		{
			TextAsset masterAsset = Resources.Load<TextAsset>("Master");
			if (masterAsset != null)
			{
				RuntimeManager.LoadBank(masterAsset);
			}
		}
		catch (Exception ex)
		{
		}
	}

	public void PlayOneShot(AudioEvents eventName)
	{
		PlayOneShot(eventName, (Action<EventInstance>)null);
	}

	public void PlayOneShot(AudioEvents eventName, Action<EventInstance> setupAction)
	{
		PlayOneShotAtPosition(eventName, Vector3.zero, setupAction);
	}

	public void PlayOneShot(AudioEvents eventName, Vector3 position, PlaySoundRequest request = default(PlaySoundRequest))
	{
		PlayOneShotAtPosition(eventName, position, null, request);
	}

	public void PlayOneShot(AudioEvents eventName, Vector3 position, PlaySoundRequest request, Action<EventInstance> setupAction)
	{
		PlayOneShotAtPosition(eventName, position, setupAction, request);
	}

	public void PlayOneShot(AudioEvents eventName, Vector3 position, Action<EventInstance> setupAction)
	{
		PlayOneShotAtPosition(eventName, position, setupAction);
	}

	public void PlayOneShot(AudioEvents eventName, GameObject targetObject, PlaySoundRequest request = default(PlaySoundRequest))
	{
		PlayOneShot(eventName, targetObject, null, request);
	}

	public void PlayOneShot(AudioEvents eventName, GameObject targetObject, Action<EventInstance> setupAction, PlaySoundRequest request = default(PlaySoundRequest))
	{
		EventInstance eventInstance;
		if (targetObject == null)
		{
			PlayOneShot(eventName, Vector3.zero, setupAction);
			SyncNetworkSound(request);
		}
		else if (!targetObject.activeInHierarchy)
		{
			UnityEngine.Debug.LogWarning("[AudioManager] 试图在非活动对象上播放声音: " + targetObject.name);
		}
		else if (TryCreateEventInstance(eventName, out eventInstance))
		{
			RuntimeManager.AttachInstanceToGameObject(eventInstance, targetObject);
			setupAction?.Invoke(eventInstance);
			eventInstance.start();
			eventInstance.release();
			SyncNetworkSound(request);
		}
	}

	public EventInstance? Play(AudioEvents eventName)
	{
		return PlayAtPosition(eventName, Vector3.zero);
	}

	public EventInstance? PlayGlobal(AudioEvents eventName, PlaySoundRequest request, bool isCache = true)
	{
		if (mUnavailable)
		{
			return null;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UserUID);
		GameObject lifetimeTarget = ((unitByUID?.model != null) ? unitByUID.model.gameObject : null);
		return PlayAtPosition(eventName, Vector3.zero, request, isCache, null, playLocal: true, repeatWhenStopped: true, lifetimeTarget);
	}

	public EventInstance? PlayRepeatingAtPosition(AudioEvents eventName, Vector3 position, PlaySoundRequest request, bool isCache = true)
	{
		if (mUnavailable)
		{
			return null;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UserUID);
		GameObject lifetimeTarget = ((unitByUID?.model != null) ? unitByUID.model.gameObject : null);
		return PlayAtPosition(eventName, position, request, isCache, null, playLocal: true, repeatWhenStopped: true, lifetimeTarget);
	}

	public EventInstance? Play(AudioEvents eventName, Vector3 position, PlaySoundRequest request = default(PlaySoundRequest), bool isCache = false, Action<EventInstance> setupAction = null, bool playLocal = true)
	{
		return PlayAtPosition(eventName, position, request, isCache, setupAction, playLocal);
	}

	public EventInstance? Play(AudioEvents eventName, GameObject targetObject, PlaySoundRequest request = default(PlaySoundRequest), bool isCache = false, Action<EventInstance> setupAction = null)
	{
		if (targetObject == null)
		{
			return Play(eventName, Vector3.zero, request, isCache, setupAction);
		}
		if (!targetObject.activeInHierarchy)
		{
			UnityEngine.Debug.LogWarning("[AudioManager] 试图在非活动对象上播放声音: " + targetObject.name);
			return null;
		}
		EventInstance? result = GetOrCreateAudioObject(targetObject).PostLoop(eventName, setupAction);
		SyncNetworkSound(request);
		if (isCache && result.HasValue)
		{
			if (mCacheAudioInstance.TryGetValue((eventName, request.UserUID), out var value))
			{
				if (value.isValid())
				{
					value.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
					value.release();
				}
				mCacheAudioInstance.Remove((eventName, request.UserUID));
				int num = mAllTrackers.FindIndex((AudioTracker t) => t.IsCached && t.EventName == eventName && t.UserUID == request.UserUID);
				if (num >= 0)
				{
					mAllTrackers.RemoveAt(num);
				}
			}
			mCacheAudioInstance.Add((eventName, request.UserUID), result.Value);
		}
		if (result.HasValue)
		{
			AudioTracker audioTracker = new AudioTracker
			{
				Instance = result.Value,
				HasTarget = true,
				Target = targetObject,
				ExpireTime = Time.unscaledTime + maxLoopAudioLifeTime,
				EventName = eventName,
				UserUID = request.UserUID,
				IsCached = isCache
			};
			if (eventName == AudioEvents.sfx_guangbocaoX6_sfx)
			{
				for (int num2 = mAllTrackers.Count - 1; num2 >= 0; num2--)
				{
					AudioTracker audioTracker2 = mAllTrackers[num2];
					if (audioTracker2.EventName == eventName && !(audioTracker2.Target != targetObject))
					{
						audioTracker.ShowtimeGainDb = audioTracker2.ShowtimeGainDb;
						audioTracker.Instance.setVolume(DbToGain(audioTracker.ShowtimeGainDb));
						break;
					}
				}
			}
			mAllTrackers.Add(audioTracker);
		}
		return result;
	}

	public void PlayBGM(AudioEvents eventName)
	{
		if (currentBGMPath != eventName)
		{
			StopAndRelease(ref currentBGMInstance);
			if (TryCreateEventInstance(eventName, out var eventInstance))
			{
				currentBGMPath = eventName;
				currentBGMInstance = eventInstance;
				eventInstance.start();
			}
			else
			{
				currentBGMPath = AudioEvents.None;
			}
		}
	}

	public void StopBGM(FMOD.Studio.STOP_MODE stopMode = FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
	{
		StopAndRelease(ref currentBGMInstance, stopMode);
		currentBGMPath = AudioEvents.None;
	}

	public void PauseBGM(bool paused = true)
	{
		if (currentBGMInstance.HasValue && currentBGMInstance.Value.isValid())
		{
			currentBGMInstance.Value.setPaused(paused);
		}
	}

	public void PlayAmbient(AudioEvents eventName)
	{
		if (currentAmbientPath != eventName || !currentAmbientInstance.HasValue || !currentAmbientInstance.Value.isValid())
		{
			StopAmbient();
			if (TryCreateEventInstance(eventName, out var eventInstance))
			{
				currentAmbientPath = eventName;
				currentAmbientInstance = eventInstance;
				eventInstance.start();
			}
		}
	}

	public void StopAmbient(FMOD.Studio.STOP_MODE stopMode = FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
	{
		StopAndRelease(ref currentAmbientInstance, stopMode);
		currentAmbientPath = AudioEvents.None;
	}

	public void PauseAmbient(bool paused = true)
	{
		if (currentAmbientInstance.HasValue && currentAmbientInstance.Value.isValid())
		{
			currentAmbientInstance.Value.setPaused(paused);
		}
	}

	public void SetMusicVolume(float volume)
	{
		musicBus.SetVolume(volume, DbToGain(musicDuckDb));
		ambientBus.SetVolume(volume);
	}

	public void SetSFXVolume(float volume)
	{
		sfxBus.SetVolume(volume);
	}

	public void RefreshMusicVolume()
	{
		SetMusicVolume(GetMusicVolume());
	}

	public void RefreshSFXVolume()
	{
		sfxBus.SetVolume(GetSFXVolume());
	}

	public float GetMusicVolume()
	{
		return musicBus.Volume;
	}

	public float GetSFXVolume()
	{
		return sfxBus.Volume;
	}

	public float GetAmbientVolume()
	{
		return ambientBus.Volume;
	}

	public void ActivateMenuSnapshot()
	{
		if (mUnavailable)
		{
			return;
		}
		menuSnapshotInstance.start();
	}

	public void DeactivateMenuSnapshot()
	{
		if (mUnavailable)
		{
			return;
		}
		menuSnapshotInstance.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
	}

	public RESULT SetGlobalParameter(string parameterName, float value)
	{
		if (mUnavailable)
		{
			return RESULT.OK;
		}
		return RuntimeManager.StudioSystem.setParameterByName(parameterName, value);
	}

	public void StopAndRelease(ref EventInstance? eventInstance, FMOD.Studio.STOP_MODE stopMode = FMOD.Studio.STOP_MODE.ALLOWFADEOUT)
	{
		if (eventInstance.HasValue && eventInstance.Value.isValid())
		{
			eventInstance.Value.stop(stopMode);
			eventInstance.Value.release();
			eventInstance = null;
		}
	}

	public void SafeRelease(ref EventInstance? eventInstance)
	{
		if (eventInstance.HasValue && eventInstance.Value.isValid())
		{
			eventInstance.Value.release();
			eventInstance = null;
		}
	}

	private void PlayOneShotAtPosition(AudioEvents eventName, Vector3 position, Action<EventInstance> setupAction, PlaySoundRequest request = default(PlaySoundRequest))
	{
		if (TryCreateEventInstance(eventName, out var eventInstance))
		{
			SyncNetworkSound(request);
			eventInstance.set3DAttributes(position.To3DAttributes());
			setupAction?.Invoke(eventInstance);
			eventInstance.start();
			eventInstance.release();
		}
	}

	private EventInstance? PlayAtPosition(AudioEvents eventName, Vector3 position, PlaySoundRequest request = default(PlaySoundRequest), bool isCache = false, Action<EventInstance> setupAction = null, bool playLocal = true, bool repeatWhenStopped = false, GameObject lifetimeTarget = null)
	{
		if (!playLocal)
		{
			SyncNetworkSound(request);
			return null;
		}
		if (TryCreateEventInstance(eventName, out var eventInstance))
		{
			eventInstance.set3DAttributes(position.To3DAttributes());
			setupAction?.Invoke(eventInstance);
			eventInstance.start();
			SyncNetworkSound(request);
			if (isCache && eventInstance.isValid())
			{
				if (mCacheAudioInstance.TryGetValue((eventName, request.UserUID), out var value))
				{
					if (value.isValid())
					{
						value.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
						value.release();
					}
					mCacheAudioInstance.Remove((eventName, request.UserUID));
					int num = mAllTrackers.FindIndex((AudioTracker t) => t.IsCached && t.EventName == eventName && t.UserUID == request.UserUID);
					if (num >= 0)
					{
						mAllTrackers.RemoveAt(num);
					}
				}
				mCacheAudioInstance.Add((eventName, request.UserUID), eventInstance);
			}
			if (eventInstance.isValid())
			{
				mAllTrackers.Add(new AudioTracker
				{
					Instance = eventInstance,
					HasTarget = (lifetimeTarget != null),
					Target = lifetimeTarget,
					ExpireTime = Time.unscaledTime + maxLoopAudioLifeTime,
					EventName = eventName,
					UserUID = request.UserUID,
					IsCached = isCache,
					RepeatWhenStopped = repeatWhenStopped
				});
			}
			return eventInstance;
		}
		return null;
	}

	private void SyncNetworkSound(PlaySoundRequest request)
	{
		if (request.PlaySoundType == EPlaySoundType.None || request.UserUID == 0L || !AudioEventsMap.TryGetResource(request.AudioName, out var _))
		{
			return;
		}
		if (request.PlaySoundType == EPlaySoundType.UID)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UserUID);
			if (unitByUID?.transform != null)
			{
				request.Position = unitByUID.Position;
			}
		}
		PlaySoundResponse playSoundResponse = new PlaySoundResponse
		{
			PlaySoundType = request.PlaySoundType,
			AudioName = request.AudioName,
			Position = request.Position,
			UserUID = request.UserUID,
			IsTrickVoice = request.IsTrickVoice
		};
		TrickVoiceSenseComponent.NotifySound(playSoundResponse);
		if (MonoSingletonT<NetManager>.Instance.IsClientOnly())
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(request);
		}
		else if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(playSoundResponse);
		}
	}

	public void StopAudio(AudioEvents eventName, ulong userUid = 0uL, bool isSync = false)
	{
		StopAudio(eventName, userUid, FMOD.Studio.STOP_MODE.ALLOWFADEOUT, isSync);
	}

	internal void StopAudio(AudioEvents eventName, ulong userUid, FMOD.Studio.STOP_MODE stopMode, bool isSync = false)
	{
		if (mUnavailable)
		{
			return;
		}
		if (mCacheAudioInstance.TryGetValue((eventName, userUid), out var value))
		{
			if (value.isValid())
			{
				value.stop(stopMode);
				value.release();
			}
			else
			{
				DebugUtil.LogE($"[AudioManager] 停止音效失败，isValid:{value.isValid()}，eventName：{eventName}");
			}
			mCacheAudioInstance.Remove((eventName, userUid));
			int num = mAllTrackers.FindIndex((AudioTracker t) => t.IsCached && t.EventName == eventName && t.UserUID == userUid);
			if (num >= 0)
			{
				mAllTrackers.RemoveAt(num);
			}
		}
		if (isSync)
		{
			PlaySoundRequest request = new PlaySoundRequest
			{
				AudioName = eventName,
				UserUID = userUid,
				PlaySoundType = EPlaySoundType.Stop
			};
			SyncNetworkSound(request);
		}
	}

	internal void StopAudioIfCurrent(AudioEvents eventName, ulong userUID, EventInstance expected)
	{
		if (mCacheAudioInstance.TryGetValue((eventName, userUID), out var value) && value.handle == expected.handle)
		{
			StopAudio(eventName, userUID);
		}
	}

	private AudioObject GetOrCreateAudioObject(GameObject target)
	{
		AudioObject audioObject = target.GetComponent<AudioObject>();
		if (audioObject == null)
		{
			audioObject = target.AddComponent<AudioObject>();
		}
		return audioObject;
	}

	public bool TryCreateEventInstance(AudioEvents eventPath, out EventInstance eventInstance)
	{
		eventInstance = default;
		if (mUnavailable)
		{
			return false;
		}
		if (!AudioEventsMap.TryGetResource(eventPath, out var resource))
		{
			UnityEngine.Debug.LogWarning($"[AudioManager] 未知音频事件 ID: {(uint)eventPath}");
			return false;
		}
		if (!RuntimeManager.IsInitialized)
		{
			return false;
		}
		try
		{
			eventInstance = RuntimeManager.CreateInstance(resource.Guid);
			return eventInstance.isValid();
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogError($"[AudioManager] 创建实例失败: {eventPath}, Error: {ex.Message}");
			return false;
		}
	}
}
