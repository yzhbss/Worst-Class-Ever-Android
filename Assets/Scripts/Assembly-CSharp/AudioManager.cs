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
				UnityEngine.Debug.LogWarning("[Port] 音频总线不可用: " + path + " (" + ex.Message + ")");
			}
		}

		public void SetVolume(float newVolume)
		{
			volume = Mathf.Clamp01(newVolume);
			if (bus.isValid())
			{
				bus.setVolume(volume * MonoSingletonT<AudioManager>.Instance._mainVolum);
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
			UnityEngine.Debug.LogWarning("[Port] 音频初始化失败，已禁用音频输出: " + ex);
			if (ex.InnerException != null) UnityEngine.Debug.LogWarning("[Port] 音频初始化内层异常: " + ex.InnerException);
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
		for (int num = mAllTrackers.Count - 1; num >= 0; num--)
		{
			AudioTracker audioTracker = mAllTrackers[num];
			bool flag = false;
			if (!audioTracker.Instance.isValid())
			{
				if (audioTracker.IsCached)
				{
					mCacheAudioInstance.Remove((audioTracker.EventName, audioTracker.UserUID));
				}
				mAllTrackers.RemoveAt(num);
				continue;
			}
			if (audioTracker.HasTarget && (audioTracker.Target == null || !audioTracker.Target.activeInHierarchy))
			{
				flag = true;
				UnityEngine.Debug.LogWarning($"[AudioManager] 音效 [{audioTracker.EventName}] 的物体已隐藏或销毁，停止播放。");
			}
			else if (Time.unscaledTime > audioTracker.ExpireTime)
			{
				flag = true;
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
			}
			if (flag)
			{
				StopTrackedAudio(num);
			}
		}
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
			UnityEngine.Debug.LogError("[Port] FMOD StudioSystem 初始化异常: " + ex);
			if (ex.InnerException != null) UnityEngine.Debug.LogError("[Port] FMOD 内层异常: " + ex.InnerException);
			throw new Exception("FMOD 原生库/系统初始化失败: " + ex.Message, ex);
		}
		if (!RuntimeManager.IsInitialized)
		{
			throw new Exception("FMOD StudioSystem 未初始化");
		}
		UnityEngine.Debug.Log("[Port] FMOD 初始化成功，masterBank=" + RuntimeManager.HaveMasterBanksLoaded);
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
			UnityEngine.Debug.LogWarning("[Port] 暂停快照不可用: " + ex.Message);
		}
	}

	/// <summary>移植补丁：Android 上若文件路径读取 Bank 失败，则回退到 Resources 里的内置 Bank 副本。</summary>
	private static void TryLoadBanksFromResources()
	{
		UnityEngine.Debug.LogWarning("[Port] Master.bank 未加载，尝试从内置 Resources 加载");
		try
		{
			TextAsset stringsAsset = Resources.Load<TextAsset>("Master.strings");
			if (stringsAsset != null)
			{
				RuntimeManager.LoadBank(stringsAsset);
				UnityEngine.Debug.Log("[Port] 已从 Resources 加载 Master.strings");
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[Port] 从 Resources 加载 Master.strings 失败: " + ex.Message);
		}
		try
		{
			TextAsset masterAsset = Resources.Load<TextAsset>("Master");
			if (masterAsset != null)
			{
				RuntimeManager.LoadBank(masterAsset);
				UnityEngine.Debug.Log("[Port] 已从 Resources 加载 Master");
			}
		}
		catch (Exception ex)
		{
			UnityEngine.Debug.LogWarning("[Port] 从 Resources 加载 Master 失败: " + ex.Message);
		}
		UnityEngine.Debug.Log("[Port] Banks 重试加载完成，masterBank=" + RuntimeManager.HaveMasterBanksLoaded);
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
			mAllTrackers.Add(new AudioTracker
			{
				Instance = result.Value,
				HasTarget = true,
				Target = targetObject,
				ExpireTime = Time.unscaledTime + maxLoopAudioLifeTime,
				EventName = eventName,
				UserUID = request.UserUID,
				IsCached = isCache
			});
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
		musicBus.SetVolume(volume);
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
		if (mUnavailable)
		{
			return;
		}
		if (mCacheAudioInstance.TryGetValue((eventName, userUid), out var value))
		{
			if (value.isValid())
			{
				value.stop(FMOD.Studio.STOP_MODE.ALLOWFADEOUT);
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
