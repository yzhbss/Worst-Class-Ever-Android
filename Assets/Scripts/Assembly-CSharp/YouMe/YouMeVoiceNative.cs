using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	internal class YouMeVoiceNative
	{
		private const string LibName = "youme_voice_engine";

		[DllImport("youme_voice_engine")]
		public static extern int youme_init(string strAPPKey, string strAPPSecret, int serverRegionId, string strExtServerRegionName);

		[DllImport("youme_voice_engine")]
		public static extern int youme_unInit();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setOutputToSpeaker(bool bOutputToSpeaker);

		[DllImport("youme_voice_engine")]
		public static extern void youme_setSpeakerMute(bool bOn);

		[DllImport("youme_voice_engine")]
		public static extern bool youme_getSpeakerMute();

		[DllImport("youme_voice_engine")]
		public static extern bool youme_getMicrophoneMute();

		[DllImport("youme_voice_engine")]
		public static extern void youme_setMicrophoneMute(bool mute);

		[DllImport("youme_voice_engine")]
		public static extern void youme_setAutoSendStatus(bool bAutoSend);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getVolume();

		[DllImport("youme_voice_engine")]
		public static extern void youme_setVolume(uint uiVolume);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getMicVolume();

		[DllImport("youme_voice_engine")]
		public static extern void youme_setMicVolume(uint uiVolume);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setUserVolume(string strUserID, uint uiVolume);

		[DllImport("youme_voice_engine")]
		public static extern bool youme_getUseMobileNetworkEnabled();

		[DllImport("youme_voice_engine")]
		public static extern void youme_setUseMobileNetworkEnabled(bool bEnabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_joinChannel(string strUserID, string strChannelID, int userRole, bool bSingleMode, bool bCheckRoomExist);

		[DllImport("youme_voice_engine")]
		public static extern int youme_joinAIChannel(string strUserID, string strChannelID, string strAIName, string strAILanguage, int nAIEngineID, bool bSingleMode);

		[DllImport("youme_voice_engine")]
		public static extern int youme_joinRangeAudioChannel(string strUserID, string strChannelID, int userRole, bool bCheckRoomExist, float length, float width, float height, float radius);

		[DllImport("youme_voice_engine")]
		public static extern int youme_updateRangeAudioPosition(string strChannelID, float x, float y, float z, float radius);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setAIChatMicVolumeGain(uint uiGain);

		[DllImport("youme_voice_engine")]
		public static extern uint youme_getAIChatMicVolumeGain();

		[DllImport("youme_voice_engine")]
		public static extern int youme_speakToChannel(string strChannelID);

		[DllImport("youme_voice_engine")]
		public static extern int youme_blockChannels(string strChannels);

		[DllImport("youme_voice_engine")]
		public static extern int youme_leaveChannel(string strChannelID);

		[DllImport("youme_voice_engine")]
		public static extern int youme_leaveChannelAll();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setPcmCallbackEnable(NativeUnityPcmCallbackDelegate unityPcmCallback, int flag, bool boutputtoSpeaker, int outputSampleRate, int outputChannel);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setOtherMicMute(string userID, bool mute);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setOtherSpeakerMute(string userID, bool mute);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setListenOtherVoice(string userID, bool isOn);

		[DllImport("youme_voice_engine")]
		public static extern void youme_setServerRegion(int regionId, string strExtRegionId, bool bAppend);

		[DllImport("youme_voice_engine")]
		public static extern int youme_playBackgroundMusic(string pFilePath, bool bRepeat);

		[DllImport("youme_voice_engine")]
		public static extern int youme_pauseBackgroundMusic();

		[DllImport("youme_voice_engine")]
		public static extern int youme_resumeBackgroundMusic();

		[DllImport("youme_voice_engine")]
		public static extern int youme_stopBackgroundMusic();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setBackgroundMusicVolume(int volume);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getBackgroundMusicVolume();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setHeadsetMonitorOn(bool micEnabled, bool bgmEnabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setReverbEnabled(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setAudioEffectType(uint effectType);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setVadCallbackEnabled(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setSpeakerRecordOn(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern bool youme_isSpeakerRecording();

		[DllImport("youme_voice_engine")]
		public static extern bool youme_isInAnyChannel();

		[DllImport("youme_voice_engine")]
		public static extern bool youme_isInited();

		[DllImport("youme_voice_engine")]
		public static extern int youme_cleanSpeakerRecordCache();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setMicLevelCallback(int maxLevel);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setFarendVoiceLevelCallback(int maxLevel, int maxMixedMicLevel);

		[DllImport("youme_voice_engine")]
		public static extern int youme_pauseChannel();

		[DllImport("youme_voice_engine")]
		public static extern int youme_resumeChannel();

		[DllImport("youme_voice_engine")]
		public static extern float youme_getSoundtouchPitchSemiTones();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setSoundtouchPitchSemiTones(float fPitchSemiTones);

		[DllImport("youme_voice_engine")]
		public static extern void youme_setRecordingTimeMs(uint timeMs);

		[DllImport("youme_voice_engine")]
		public static extern void youme_setPlayingTimeMs(uint timeMs);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getSDKVersion();

		[DllImport("youme_voice_engine")]
		public static extern int youme_requestRestApi(string strCommand, string strQueryBody, ref int requestID);

		[DllImport("youme_voice_engine")]
		public static extern int youme_detectNetworkQuality(int nDetectTime, int nOverTime, int nInterval, int nPackSize);

		[DllImport("youme_voice_engine")]
		public static extern int youme_stopDetectNetworkQuality();

		[DllImport("youme_voice_engine")]
		public static extern int youme_getChannelUserList(string strChannelID, int maxCount, bool notifyMemChange);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setToken(string strToken);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setTokenV3(string strToken, uint timestamp);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setReleaseMicWhenMute(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setExitCommModeWhenHeadsetPlugin(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setGrabMicOption(string pChannelID, int mode, int maxAllowCount, int maxTalkTime, uint voteTime);

		[DllImport("youme_voice_engine")]
		public static extern int youme_startGrabMicAction(string pChannelID, string pContent);

		[DllImport("youme_voice_engine")]
		public static extern int youme_stopGrabMicAction(string pChannelID, string pContent);

		[DllImport("youme_voice_engine")]
		public static extern int youme_requestGrabMic(string pChannelID, int score, bool isAutoOpenMic, string pContent);

		[DllImport("youme_voice_engine")]
		public static extern int youme_releaseGrabMic(string pChannelID);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setInviteMicOption(string pChannelID, int waitTimeout, int maxTalkTime);

		[DllImport("youme_voice_engine")]
		public static extern int youme_requestInviteMic(string pChannelID, string pUserID, string pContent);

		[DllImport("youme_voice_engine")]
		public static extern int youme_responseInviteMic(string pUserID, bool isAccept, string pContent);

		[DllImport("youme_voice_engine")]
		public static extern int youme_stopInviteMic();

		[DllImport("youme_voice_engine")]
		public static extern int youme_sendMessage(string pChannelID, string pContent, ref int requestID);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setWhiteUserList(string pChannelID, string pWhiteUserList);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setUserRole(int userRole);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getUserRole();

		[DllImport("youme_voice_engine")]
		public static extern int youme_kickOtherFromChannel(string pUserID, string pChannelID, int lastTime);

		[DllImport("youme_voice_engine")]
		public static extern bool youme_releaseMicSync();

		[DllImport("youme_voice_engine")]
		public static extern bool youme_resumeMicSync();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setMagicVoiceEnable(bool enabled);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setMagicVoiceInfo(string effectInfo);

		[DllImport("youme_voice_engine")]
		public static extern int youme_clearMagicVoiceInfo();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setMagicVoiceAdjust(double dFS, double dSemitones);

		[DllImport("youme_voice_engine")]
		public static extern bool youme_getMagicVoiceEffectEnabled();

		[DllImport("youme_voice_engine")]
		public static extern int youme_setReportInfo(int nTimeSec, string language);

		[DllImport("youme_voice_engine")]
		public static extern int youme_reportUserAudio(string reportUserID, string roomID, string customData);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setAIAgentStatusCallback(NativeUnityAIAgentStatusCallbackDelegate cb);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setAIAgentResultCallback(NativeUnityAIAgentResultCallbackDelegate cb);

		[DllImport("youme_voice_engine")]
		public static extern int youme_interruptAIAgent(string aiChannel, string aiName);

		[DllImport("youme_voice_engine")]
		public static extern int youme_setEventCallbackPriority(int evt, int priority);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getEventCallbackPriority(int evt);

		[DllImport("youme_voice_engine")]
		public static extern int youme_getEvents(IntPtr buffer, int maxCount);

		[DllImport("youme_voice_engine")]
		public static extern void youme_enableAvStatisticNewCallback(bool enable);

		[DllImport("youme_voice_engine")]
		public static extern int youme_uploadLog(string userID, int timeout, NativeUnityUploadLogProgressCallbackDelegate cbProgress, int msCdProgress);

		[DllImport("youme_voice_engine")]
		public static extern int youme_abortUploadLog();
	}
}
