using UnityEngine;

namespace YouMe
{
	public class YouMeVoiceAPI : YouMeVoiceAPICore
	{
		private static YouMeVoiceAPI mInstance;

		public YouMeErrorCode SetEventCallbackPriority(YouMeEvent evt, YouMeMessagePriority priority)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setEventCallbackPriority((int)evt, (int)priority);
		}

		public YouMeMessagePriority GetEventCallbackPriority(YouMeEvent evt)
		{
			return (YouMeMessagePriority)YouMeVoiceNative.youme_getEventCallbackPriority((int)evt);
		}

		public void SetOnceCallbackMaxEvents(int maxCount)
		{
			mEventOnceEventMaxCount = maxCount;
		}

		public void SetCallback(string strObjName)
		{
			YouMeVoiceAPICore.mEventCallbackActions.callbackObjName = strObjName;
		}

		public YouMeErrorCode SetInternalPermissionRequest(bool enabled)
		{
			_withInternalPermissionRequest = enabled;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode Init(string strAppKey, string strAPPSecret, YOUME_RTC_SERVER_REGION serverRegionId, string strExtServerRegionName)
		{
			YouMeVoiceAPICore.mEventCallbackActions?.ClearRequestRestApiCallbacks();
			if (GameObject.Find("youme_update_once") == null)
			{
				GameObject gameObject = new GameObject("youme_update_once");
				Object.DontDestroyOnLoad(gameObject);
				gameObject.hideFlags = HideFlags.HideInHierarchy;
				gameObject.AddComponent<YoumeCallbackObject>();
			}
			return (YouMeErrorCode)YouMeVoiceNative.youme_init(strAppKey, strAPPSecret, (int)serverRegionId, strExtServerRegionName);
		}

		public bool IsInited()
		{
			return YouMeVoiceNative.youme_isInited();
		}

		public bool IsInAnyChannel()
		{
			return YouMeVoiceNative.youme_isInAnyChannel();
		}

		public YouMeErrorCode UnInit()
		{
			YouMeVoiceAPICore.mEventCallbackActions?.ClearRequestRestApiCallbacks();
			FreeEventBuffer();
			return (YouMeErrorCode)YouMeVoiceNative.youme_unInit();
		}

		public void SetServerRegion(YOUME_RTC_SERVER_REGION regionId, string strExtRegionName)
		{
			YouMeVoiceNative.youme_setServerRegion((int)regionId, strExtRegionName, bAppend: false);
		}

		public void SetServerRegion(string[] regionNames)
		{
			if (regionNames != null && regionNames.Length != 0)
			{
				YouMeVoiceNative.youme_setServerRegion(10000, regionNames[0], bAppend: false);
			}
			for (int i = 1; i < regionNames.Length; i++)
			{
				YouMeVoiceNative.youme_setServerRegion(10000, regionNames[i], bAppend: true);
			}
		}

		public YouMeErrorCode SetOutputToSpeaker(bool bOutputToSpeaker)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setOutputToSpeaker(bOutputToSpeaker);
		}

		public void SetSpeakerMute(bool bMute)
		{
			YouMeVoiceNative.youme_setSpeakerMute(bMute);
		}

		public bool GetSpeakerMute()
		{
			return YouMeVoiceNative.youme_getSpeakerMute();
		}

		public void SetMicrophoneMute(bool mute)
		{
			YouMeVoiceNative.youme_setMicrophoneMute(mute);
		}

		public bool GetMicrophoneMute()
		{
			return YouMeVoiceNative.youme_getMicrophoneMute();
		}

		public void SetAutoSendStatus(bool bAutoSend)
		{
			YouMeVoiceNative.youme_setAutoSendStatus(bAutoSend);
		}

		public void SetVolume(uint uiVolume)
		{
			YouMeVoiceNative.youme_setVolume(uiVolume);
		}

		public int GetVolume()
		{
			return YouMeVoiceNative.youme_getVolume();
		}

		public void SetMicVolume(uint uiVolume)
		{
			YouMeVoiceNative.youme_setMicVolume(uiVolume);
		}

		public YouMeErrorCode SetUserVolume(string strUserID, uint uiVolume)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setUserVolume(strUserID, uiVolume);
		}

		public int GetMicVolume()
		{
			return YouMeVoiceNative.youme_getMicVolume();
		}

		public void SetUseMobileNetworkEnabled(bool bEnabled)
		{
			YouMeVoiceNative.youme_setUseMobileNetworkEnabled(bEnabled);
		}

		public bool GetUseMobileNetworkEnabled()
		{
			return YouMeVoiceNative.youme_getUseMobileNetworkEnabled();
		}

		public YouMeErrorCode JoinChannel(string strUserID, string strChannelID, YouMeUserRole userRole, bool bSingleMode = false, bool bCheckRoomExist = false)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_joinChannel(strUserID, strChannelID, (int)userRole, bSingleMode, bCheckRoomExist);
		}

		public YouMeErrorCode JoinAIChannel(string strUserID, string strChannelID, string strAIName, string strAILanguage, int nAIEngineID, bool bSingleMode)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_joinAIChannel(strUserID, strChannelID, strAIName, strAILanguage, nAIEngineID, bSingleMode);
		}

		public YouMeErrorCode JoinRangeAudioChannel(string strUserID, string strChannelID, YouMeUserRole userRole, bool bCheckRoomExist, float length, float width, float height, float radius)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_joinRangeAudioChannel(strUserID, strChannelID, (int)userRole, bCheckRoomExist, length, width, height, radius);
		}

		public YouMeErrorCode UpdateRangeAudioPosition(string strChannelID, float x, float y, float z, float radius)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_updateRangeAudioPosition(strChannelID, x, y, z, radius);
		}

		public YouMeErrorCode SpeakToChannel(string strChannelID)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_speakToChannel(strChannelID);
		}

		public YouMeErrorCode BlockChannels(string strChannelList)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_blockChannels(strChannelList);
		}

		public YouMeErrorCode LeaveChannel(string strChannelID)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_leaveChannel(strChannelID);
		}

		public YouMeErrorCode LeaveChannelAll()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_leaveChannelAll();
		}

		public YouMeErrorCode SetPcmCallbackEnable(UnityPcmDataCallbackDelegate callback, int flag)
		{
			YouMeVoiceAPICore.mEventCallbackActions.pcmCallback = callback;
			bool boutputtoSpeaker = false;
			int outputSampleRate = 16000;
			int outputChannel = 1;
			if (callback == null)
			{
				return (YouMeErrorCode)YouMeVoiceNative.youme_setPcmCallbackEnable(null, flag, boutputtoSpeaker, outputSampleRate, outputChannel);
			}
			return (YouMeErrorCode)YouMeVoiceNative.youme_setPcmCallbackEnable(YouMeVoiceAPICore.UnityPcmCallBackFunc, flag, boutputtoSpeaker, outputSampleRate, outputChannel);
		}

		public YouMeErrorCode SetOtherMicMute(string userID, bool mute)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setOtherMicMute(userID, mute);
		}

		public YouMeErrorCode SetOtherSpeakerMute(string userID, bool mute)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setOtherSpeakerMute(userID, mute);
		}

		public YouMeErrorCode SetListenOtherVoice(string userID, bool isOn)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setListenOtherVoice(userID, isOn);
		}

		public YouMeErrorCode PlayBackgroundMusic(string strFilePath, bool bRepeat)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_playBackgroundMusic(strFilePath, bRepeat);
		}

		public YouMeErrorCode PauseBackgroundMusic()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_pauseBackgroundMusic();
		}

		public YouMeErrorCode ResumeBackgroundMusic()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_resumeBackgroundMusic();
		}

		public YouMeErrorCode StopBackgroundMusic()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_stopBackgroundMusic();
		}

		public YouMeErrorCode SetBackgroundMusicVolume(int volume)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setBackgroundMusicVolume(volume);
		}

		public int GetBackgroundMusicVolume()
		{
			return YouMeVoiceNative.youme_getBackgroundMusicVolume();
		}

		public YouMeErrorCode SetHeadsetMonitorOn(bool micEnabled, bool bgmEnabled = true)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setHeadsetMonitorOn(micEnabled, bgmEnabled);
		}

		public YouMeErrorCode SetReverbEnabled(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setReverbEnabled(enabled);
		}

		public YouMeErrorCode SetAudioEffectType(YouMeAudioEffectType effectType)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setAudioEffectType((uint)effectType);
		}

		public YouMeErrorCode SetVadCallbackEnabled(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setVadCallbackEnabled(enabled);
		}

		public YouMeErrorCode SetSpeakerRecordOn(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setSpeakerRecordOn(enabled);
		}

		public bool IsSpeakerRecording()
		{
			return YouMeVoiceNative.youme_isSpeakerRecording();
		}

		public YouMeErrorCode CleanSpeakerRecordCache()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_cleanSpeakerRecordCache();
		}

		public YouMeErrorCode SetMicLevelCallback(int maxMicLevel)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setMicLevelCallback(maxMicLevel);
		}

		public YouMeErrorCode SetFarendVoiceLevelCallback(int maxMicLevel, int maxMixedMicLevel)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setFarendVoiceLevelCallback(maxMicLevel, maxMixedMicLevel);
		}

		public YouMeErrorCode PauseChannel()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_pauseChannel();
		}

		public YouMeErrorCode ResumeChannel()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_resumeChannel();
		}

		public float GetSoundtouchPitchSemiTones()
		{
			return YouMeVoiceNative.youme_getSoundtouchPitchSemiTones();
		}

		public YouMeErrorCode SetSoundtouchPitchSemiTones(float fPitchSemiTones)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setSoundtouchPitchSemiTones(fPitchSemiTones);
		}

		public void SetRecordingTimeMs(uint timeMs)
		{
			YouMeVoiceNative.youme_setRecordingTimeMs(timeMs);
		}

		public void SetPlayingTimeMs(uint timeMs)
		{
			YouMeVoiceNative.youme_setPlayingTimeMs(timeMs);
		}

		public int GetSDKVersion()
		{
			return YouMeVoiceNative.youme_getSDKVersion();
		}

		public YouMeErrorCode RequestRestApi(string command, string queryBody, ref int requestID)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_requestRestApi(command, queryBody, ref requestID);
		}

		public YouMeErrorCode RequestRestApi(string command, string queryBody, UnityOnRequestRestAPICallbackDelegate callback)
		{
			int requestID = -1;
			YouMeErrorCode youMeErrorCode = (YouMeErrorCode)YouMeVoiceNative.youme_requestRestApi(command, queryBody, ref requestID);
			if (youMeErrorCode == YouMeErrorCode.YOUME_SUCCESS && callback != null && YouMeVoiceAPICore.mEventCallbackActions != null)
			{
				YouMeVoiceAPICore.mEventCallbackActions.SetRequestRestApiCallback(requestID, callback);
			}
			return youMeErrorCode;
		}

		public YouMeErrorCode DetectNetworkQuality(int nDetectTime, int nOverTime, int nInterval, int nPackSize)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_detectNetworkQuality(nDetectTime, nOverTime, nInterval, nPackSize);
		}

		public YouMeErrorCode StopDetectNetworkQuality()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_stopDetectNetworkQuality();
		}

		public YouMeErrorCode GetChannelUserList(string channelID, int maxCount, bool notifyMemChange)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_getChannelUserList(channelID, maxCount, notifyMemChange);
		}

		public void SetToken(string strToken)
		{
			YouMeVoiceNative.youme_setToken(strToken);
		}

		public void SetTokenV3(string strToken, uint timestamp)
		{
			YouMeVoiceNative.youme_setTokenV3(strToken, timestamp);
		}

		public YouMeErrorCode SetReleaseMicWhenMute(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setReleaseMicWhenMute(enabled);
		}

		public YouMeErrorCode SetExitCommModeWhenHeadsetPlugin(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setExitCommModeWhenHeadsetPlugin(enabled);
		}

		public YouMeErrorCode SetGrabMicOption(string pChannelID, int mode, int maxAllowCount, int maxTalkTime, uint voteTime)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setGrabMicOption(pChannelID, mode, maxAllowCount, maxTalkTime, voteTime);
		}

		public YouMeErrorCode StartGrabMicAction(string pChannelID, string pContent)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_startGrabMicAction(pChannelID, pContent);
		}

		public YouMeErrorCode StopGrabMicAction(string pChannelID, string pContent)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_stopGrabMicAction(pChannelID, pContent);
		}

		public YouMeErrorCode RequestGrabMic(string pChannelID, int score, bool isAutoOpenMic, string pContent)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_requestGrabMic(pChannelID, score, isAutoOpenMic, pContent);
		}

		public YouMeErrorCode ReleaseGrabMic(string pChannelID)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_releaseGrabMic(pChannelID);
		}

		public YouMeErrorCode SetInviteMicOption(string pChannelID, int waitTimeout, int maxTalkTime)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setInviteMicOption(pChannelID, waitTimeout, maxTalkTime);
		}

		public YouMeErrorCode RequestInviteMic(string pChannelID, string pUserID, string pContent)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_requestInviteMic(pChannelID, pUserID, pContent);
		}

		public YouMeErrorCode ResponseInviteMic(string pUserID, bool isAccept, string pContent)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_responseInviteMic(pUserID, isAccept, pContent);
		}

		public YouMeErrorCode StopInviteMic()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_stopInviteMic();
		}

		public YouMeErrorCode SendMessage(string channelID, string content, ref int requestID)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_sendMessage(channelID, content, ref requestID);
		}

		public YouMeErrorCode SetWhiteUserList(string channelID, string whiteUserList)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setWhiteUserList(channelID, whiteUserList);
		}

		public YouMeErrorCode SetUserRole(YouMeUserRole userRole)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setUserRole((int)userRole);
		}

		public YouMeUserRole GetUserRole()
		{
			return (YouMeUserRole)YouMeVoiceNative.youme_getUserRole();
		}

		public YouMeErrorCode KickOtherFromChannel(string userID, string channelID, int lastTime)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_kickOtherFromChannel(userID, channelID, lastTime);
		}

		public bool ReleaseMicSync()
		{
			return YouMeVoiceNative.youme_releaseMicSync();
		}

		public bool ResumeMicSync()
		{
			return YouMeVoiceNative.youme_resumeMicSync();
		}

		public YouMeErrorCode SetMagicVoiceEnable(bool enabled)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setMagicVoiceEnable(enabled);
		}

		public YouMeErrorCode SetMagicVoiceInfo(string effectInfo)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setMagicVoiceInfo(effectInfo);
		}

		public YouMeErrorCode ClearMagicVoiceInfo()
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_clearMagicVoiceInfo();
		}

		public YouMeErrorCode SetMagicVoiceAdjust(double dFS, double dSemitones)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setMagicVoiceAdjust(dFS, dSemitones);
		}

		public bool GetMagicVoiceEffectEnabled()
		{
			return YouMeVoiceNative.youme_getMagicVoiceEffectEnabled();
		}

		public YouMeErrorCode SetReportInfo(int nTimeSec, string language)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setReportInfo(nTimeSec, language);
		}

		public YouMeErrorCode ReportUserAudio(string reportUserID, string roomID, string customData)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_reportUserAudio(reportUserID, roomID, customData);
		}

		public YouMeErrorCode SetAIAgentCallback(UnityAIAgentStatusCallbackDelegate cbStatusNotify, UnityAIAgentResultCallbackDelegate cbResultNotify)
		{
			YouMeVoiceAPICore.mEventCallbackActions.AIAgentStatusCallback = cbStatusNotify;
			YouMeVoiceAPICore.mEventCallbackActions.AIAgentResultCallback = cbResultNotify;
			YouMeErrorCode youMeErrorCode = (YouMeErrorCode)YouMeVoiceNative.youme_setAIAgentStatusCallback(YouMeVoiceAPICore.UnityAIAgentStatusCallbackFunc);
			if (youMeErrorCode == YouMeErrorCode.YOUME_SUCCESS)
			{
				youMeErrorCode = (YouMeErrorCode)YouMeVoiceNative.youme_setAIAgentResultCallback(YouMeVoiceAPICore.UnityAIAgentResultCallbackFunc);
			}
			return youMeErrorCode;
		}

		public YouMeErrorCode SetOnEventCallback(UnityOnEventCallbackDelegate callback)
		{
			YouMeVoiceAPICore.mEventCallbackActions.onEventCallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode SetOnRequestRestAPICallback(UnityOnRequestRestAPICallbackDelegate callback)
		{
			YouMeVoiceAPICore.mEventCallbackActions.onRequestRestAPICallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode SetOnDetectNetworkCompleteCallback(UnityOnDetectNetworkCompleteCallbackDelegate callback)
		{
			YouMeVoiceAPICore.mEventCallbackActions.onDetectNetWorkCompleteCallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode SetOnAVStatisticNewCallback(UnityOnAVStatisticNewCallbackDelegate callback)
		{
			YouMeVoiceNative.youme_enableAvStatisticNewCallback(callback != null);
			YouMeVoiceAPICore.mEventCallbackActions.onAVStatisticNewCallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode SetOnMemberChangeCallback(UnityOnMemberChangeCallbackDelegate callback)
		{
			YouMeVoiceAPICore.mEventCallbackActions.onMemberChangeCallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public YouMeErrorCode SetOnBroadCastCallback(UnityOnBroadCastCallbackDelegate callback)
		{
			YouMeVoiceAPICore.mEventCallbackActions.onBroadcastCallback = callback;
			return YouMeErrorCode.YOUME_SUCCESS;
		}

		public static void AddEventListener(YouMeEvent eventType, UnityOnEventCallbackDelegate callback)
		{
			if (callback != null && YouMeVoiceAPICore.mEventCallbackActions != null)
			{
				YouMeVoiceAPICore.mEventCallbackActions.AddEventListener(eventType, callback);
			}
		}

		public static void RemoveEventListener(YouMeEvent eventType, UnityOnEventCallbackDelegate callback)
		{
			if (callback != null && YouMeVoiceAPICore.mEventCallbackActions != null)
			{
				YouMeVoiceAPICore.mEventCallbackActions.RemoveEventListener(eventType, callback);
			}
		}

		public YouMeErrorCode InterruptAIAgent(string aiChannel, string aiName)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_interruptAIAgent(aiChannel, aiName);
		}

		public YouMeErrorCode SetAIChatMicVolumeGain(uint uiGain)
		{
			return (YouMeErrorCode)YouMeVoiceNative.youme_setAIChatMicVolumeGain(uiGain);
		}

		public uint GetAIChatMicVolumeGain()
		{
			return YouMeVoiceNative.youme_getAIChatMicVolumeGain();
		}

		public YouMeErrorCode UploadLog(string userID, int timeout, UnityUploadLogProgressCallbackDelegate cbProgress, int msCdProgress)
		{
			YouMeVoiceAPICore.mEventCallbackActions.uploadLogProgressCallback = cbProgress;
			return (YouMeErrorCode)YouMeVoiceNative.youme_uploadLog(userID, timeout, YouMeVoiceAPICore.UnityUploadLogProgressCallbackFunc, msCdProgress);
		}

		public YouMeErrorCode AbortUploadLog()
		{
			YouMeVoiceAPICore.mEventCallbackActions.uploadLogProgressCallback = null;
			return (YouMeErrorCode)YouMeVoiceNative.youme_abortUploadLog();
		}

		public static YouMeVoiceAPI GetInstance()
		{
			if (mInstance == null)
			{
				mInstance = new YouMeVoiceAPI();
			}
			return mInstance;
		}
	}
}
