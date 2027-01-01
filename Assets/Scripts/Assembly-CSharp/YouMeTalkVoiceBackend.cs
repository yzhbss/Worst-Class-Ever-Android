using System;
using System.Collections.Generic;
using UnityEngine;
using YouMe;

public sealed class YouMeTalkVoiceBackend : IVoiceBackend, IDisposable, IVoiceActivitySource
{
	private const int mVoiceLevelSteps = 10;

	private const double mVoiceLevelTimeoutSeconds = 0.5;

	private readonly YouMeTalkVoiceSession mSession;

	private readonly HashSet<string> mMutedIds = new HashSet<string>(StringComparer.Ordinal);

	private readonly HashSet<string> mMembers = new HashSet<string>(StringComparer.Ordinal);

	private readonly Dictionary<string, uint> mAppliedUserVolumes = new Dictionary<string, uint>(StringComparer.Ordinal);

	private readonly Dictionary<string, (float Level, double At)> mRemoteVoiceLevels = new Dictionary<string, (float, double)>(StringComparer.Ordinal);

	private EVoiceActivationMode mActivationMode;

	private uint mRecordingVolume = 100u;

	private uint mPlaybackVolume = 100u;

	private bool mPushToTalkPressed;

	private bool mConfigured;

	private bool mMembersReady;

	private double mMembersDeadline;

	private bool mDisposed;

	private bool? mRequestedMicrophoneMute;

	private bool mMicrophoneConfirmedOn;

	private (float Level, double At) mLocalVoiceLevel;

	private readonly List<YouMeTalkWindowsAudio.Device> mDevices = new List<YouMeTalkWindowsAudio.Device>();

	private string mRequestedMicrophoneName = string.Empty;

	private string mActiveMicrophoneName = string.Empty;

	private string mAppliedDeviceId;

	private string mDeviceWarning;

	private bool mDevicesDirty = true;

	private bool mMicrophoneRefreshRequested;

	private bool mDeviceApiUnavailable;

	private string mDefaultDeviceInterfaceId;

	private double mNextDefaultDeviceCheck;

	public bool IsAvailable
	{
		get
		{
			if (!mDisposed && mConfigured)
			{
				return mSession.IsJoined;
			}
			return false;
		}
	}

	public string LocalPlayerId
	{
		get
		{
			if (!mDisposed)
			{
				return mSession.LocalPlayerId;
			}
			return string.Empty;
		}
	}

	public string ActiveMicrophoneName
	{
		get
		{
			if (!mDisposed)
			{
				return mActiveMicrophoneName;
			}
			return string.Empty;
		}
	}

	public bool IsUsingDefaultMicrophone
	{
		get
		{
			if (!mDisposed && mAppliedDeviceId != null)
			{
				if (!string.IsNullOrEmpty(mRequestedMicrophoneName))
				{
					return mAppliedDeviceId == string.Empty;
				}
				return true;
			}
			return false;
		}
	}

	public bool SupportsMicrophoneSelection
	{
		get
		{
			if (YouMeTalkWindowsAudio.IsSupported)
			{
				return !mDeviceApiUnavailable;
			}
			return false;
		}
	}

	public bool SupportsVoiceActivation => YouMeTalkWindowsAudio.IsSupported;

	public bool IsListeningReady
	{
		get
		{
			if (IsAvailable)
			{
				return mMembersReady;
			}
			return false;
		}
	}

	public bool IsTransmitRequested
	{
		get
		{
			if (IsAvailable)
			{
				return mRequestedMicrophoneMute == false;
			}
			return false;
		}
	}

	public bool IsTransmitting
	{
		get
		{
			if (IsTransmitRequested)
			{
				return mMicrophoneConfirmedOn;
			}
			return false;
		}
	}

	public string CapabilityWarning
	{
		get
		{
			if (mSession.State != EYouMeTalkSessionState.Failed)
			{
				return mDeviceWarning;
			}
			return mSession.FailureReason;
		}
	}

	public event Action StateChanged;

	public YouMeTalkVoiceBackend(YouMeTalkVoiceSession session)
	{
		mSession = session ?? throw new ArgumentNullException("session");
		mSession.StateChanged += OnSessionStateChanged;
		mSession.AudioEvent += OnAudioEvent;
		mSession.MembersChanged += OnMembersChanged;
	}

	public void Update()
	{
		if (mDisposed || !mSession.IsJoined)
		{
			return;
		}
		try
		{
			if (!mConfigured)
			{
				ConfigureAudio();
			}
			if (mMicrophoneRefreshRequested)
			{
				mMicrophoneRefreshRequested = false;
				ApplyMicrophone(force: true);
			}
			RefreshSystemDefaultMicrophone();
			if (!mMembersReady && mMembersDeadline > 0.0 && mSession.CurrentTime >= mMembersDeadline)
			{
				mSession.RequestStop("YouMeTalk 初始成员列表等待超时，已停止当前语音。");
			}
			else
			{
				ApplyTransmitGate();
			}
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	public void GetMicrophoneDevices(List<string> devices)
	{
		if (mDisposed || devices == null)
		{
			return;
		}
		if (mSession.Engine == null)
		{
			devices.AddRange(Microphone.devices);
			return;
		}
		try
		{
			mDevicesDirty = true;
			RefreshDevices();
			foreach (YouMeTalkWindowsAudio.Device mDevice in mDevices)
			{
				if (!string.IsNullOrEmpty(mDevice.Name) && !devices.Contains(mDevice.Name))
				{
					devices.Add(mDevice.Name);
				}
			}
		}
		catch (Exception exception)
		{
			ReportDeviceFailure(exception);
		}
	}

	public void SetMicrophone(string deviceName)
	{
		string b = deviceName ?? string.Empty;
		if (mDisposed || string.Equals(mRequestedMicrophoneName, b, StringComparison.Ordinal))
		{
			return;
		}
		mRequestedMicrophoneName = b;
		mDefaultDeviceInterfaceId = null;
		mNextDefaultDeviceCheck = 0.0;
		if (!IsAvailable)
		{
			return;
		}
		try
		{
			ApplyMicrophone(force: true);
			ApplyTransmitGate();
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	public void SetMicrophoneGain(float gain)
	{
		if (gain > 0f && !float.IsInfinity(gain))
		{
			gain = Mathf.Max(gain, Mathf.Pow(10f, -0.6f));
		}
		uint maximum = (uint)Mathf.RoundToInt(Mathf.Pow(10f, 0.6f) * 100f);
		uint num = ToVolume(gain, maximum);
		if (mDisposed || num == mRecordingVolume)
		{
			return;
		}
		mRecordingVolume = num;
		if (!IsAvailable)
		{
			return;
		}
		try
		{
			mSession.Engine.SetMicVolume(num);
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	public void SetPlaybackVolume(float volume)
	{
		uint num = ToVolume(volume, 100u);
		if (mDisposed || num == mPlaybackVolume)
		{
			return;
		}
		mPlaybackVolume = num;
		if (!IsAvailable)
		{
			return;
		}
		try
		{
			mSession.Engine.SetVolume(num);
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	public void SetActivationMode(EVoiceActivationMode mode)
	{
		if (!mDisposed)
		{
			if (mActivationMode != mode)
			{
				mActivationMode = mode;
				mPushToTalkPressed = false;
			}
			TryApplyTransmitGate();
		}
	}

	public void SetPushToTalk(bool pressed)
	{
		if (!mDisposed)
		{
			mPushToTalkPressed = pressed && mActivationMode == EVoiceActivationMode.PushToTalk;
			TryApplyTransmitGate();
		}
	}

	public void ResetMicrophoneCapture()
	{
		if (!IsAvailable)
		{
			mDevicesDirty = true;
			return;
		}
		try
		{
			RestartMicrophoneCapture();
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	private void RestartMicrophoneCapture()
	{
		ApplyMicrophone(force: true);
		YouMeVoiceAPI engine = mSession.Engine;
		engine.SetMicrophoneMute(mute: true);
		mRequestedMicrophoneMute = true;
		mMicrophoneConfirmedOn = false;
		mLocalVoiceLevel = default;
		if (!engine.ReleaseMicSync() || !engine.ResumeMicSync())
		{
			mDefaultDeviceInterfaceId = null;
			throw new InvalidOperationException("游密麦克风采集重置失败。");
		}
		engine.SetMicrophoneMute(mute: true);
		ApplyTransmitGate();
	}

	private void RefreshSystemDefaultMicrophone()
	{
		if (!IsAvailable || !SupportsMicrophoneSelection || !string.IsNullOrEmpty(mRequestedMicrophoneName) || mSession.CurrentTime < mNextDefaultDeviceCheck)
		{
			return;
		}
		mNextDefaultDeviceCheck = mSession.CurrentTime + 1.0;
		try
		{
			if (!YouMeTalkWindowsAudio.TryGetSystemDefaultDevice(out var device, out var interfaceId) || string.IsNullOrEmpty(device.Id))
			{
				mDefaultDeviceInterfaceId = null;
			}
			else if (!string.Equals(interfaceId, mDefaultDeviceInterfaceId, StringComparison.Ordinal) || !string.Equals(device.Id, mAppliedDeviceId, StringComparison.Ordinal))
			{
				RestartMicrophoneCapture();
			}
		}
		catch (Exception exception)
		{
			mDefaultDeviceInterfaceId = null;
			ReportDeviceFailure(exception);
		}
	}

	public void ApplyRoomMutes(IReadOnlyCollection<string> voiceIds)
	{
		if (mDisposed)
		{
			return;
		}
		mMutedIds.Clear();
		if (voiceIds != null)
		{
			foreach (string voiceId in voiceIds)
			{
				if (!string.IsNullOrEmpty(voiceId))
				{
					mMutedIds.Add(voiceId);
				}
			}
		}
		if (!IsAvailable)
		{
			return;
		}
		try
		{
			ApplyMemberVolumes();
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	public void ClearRoomMutes()
	{
		ApplyRoomMutes(null);
	}

	public void CollectVoiceActivity(List<VoiceActivity> activities)
	{
		if (!IsAvailable || activities == null)
		{
			return;
		}
		double currentTime = mSession.CurrentTime;
		float num = ((currentTime - mLocalVoiceLevel.At <= 0.5) ? mLocalVoiceLevel.Level : 0f);
		if (IsTransmitting && num > 0f)
		{
			activities.Add(new VoiceActivity(LocalPlayerId, num, isLocal: true));
		}
		foreach (var (voiceId, tuple2) in mRemoteVoiceLevels)
		{
			if (currentTime - tuple2.Item2 <= 0.5)
			{
				activities.Add(new VoiceActivity(voiceId, tuple2.Item1));
			}
		}
	}

	public void Dispose()
	{
		if (mDisposed)
		{
			return;
		}
		mDisposed = true;
		mSession.StateChanged -= OnSessionStateChanged;
		mSession.AudioEvent -= OnAudioEvent;
		mSession.MembersChanged -= OnMembersChanged;
		try
		{
			if (mSession.IsJoined && mSession.Engine != null)
			{
				mSession.Engine.SetMicrophoneMute(mute: true);
				mSession.Engine.SetSpeakerMute(bMute: true);
			}
		}
		catch (Exception exception)
		{
			mSession.RequestStop("YouMeTalk 关闭音频失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
		ClearConnectionState();
		mMutedIds.Clear();
		StateChanged = null;
	}

	private void ConfigureAudio()
	{
		YouMeVoiceAPI engine = mSession.Engine;
		engine.SetMicrophoneMute(mute: true);
		mRequestedMicrophoneMute = true;
		mMicrophoneConfirmedOn = false;
		engine.SetSpeakerMute(bMute: true);
		engine.SetMicVolume(mRecordingVolume);
		engine.SetVolume(mPlaybackVolume);
		ApplyMicrophone(force: false);
		YouMeErrorCode youMeErrorCode = engine.SetMicLevelCallback(10);
		YouMeErrorCode youMeErrorCode2 = engine.SetFarendVoiceLevelCallback(10, 10);
		if (youMeErrorCode != YouMeErrorCode.YOUME_SUCCESS || youMeErrorCode2 != YouMeErrorCode.YOUME_SUCCESS)
		{
			Debug.LogWarning($"[Voice][YouMeTalk] 音量回调设置失败，本机={(int)youMeErrorCode}，远端={(int)youMeErrorCode2}。");
		}
		YouMeTalkVoiceSession.CheckResult(engine.GetChannelUserList(mSession.RoomId, 128, notifyMemChange: true), "查询频道成员");
		mMembersDeadline = mSession.CurrentTime + 15.0;
		mConfigured = true;
		if (mMembersReady)
		{
			ApplyMemberVolumes();
			engine.SetSpeakerMute(bMute: false);
			mMembersDeadline = 0.0;
		}
		StateChanged?.Invoke();
	}

	private void ApplyTransmitGate()
	{
		if (!IsAvailable)
		{
			return;
		}
		bool flag = false;
		if (mActivationMode == EVoiceActivationMode.PushToTalk)
		{
			flag = mPushToTalkPressed;
		}
		else if (mActivationMode == EVoiceActivationMode.VoiceActivation)
		{
			flag = true;
		}
		bool flag2 = !flag;
		if (mRequestedMicrophoneMute != flag2)
		{
			mSession.Engine.SetMicrophoneMute(flag2);
			mRequestedMicrophoneMute = flag2;
			if (flag2)
			{
				mMicrophoneConfirmedOn = false;
				mLocalVoiceLevel = default;
			}
		}
	}

	private void TryApplyTransmitGate()
	{
		try
		{
			ApplyTransmitGate();
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	private void RefreshDevices()
	{
		if (mDevicesDirty && SupportsMicrophoneSelection)
		{
			YouMeTalkWindowsAudio.GetDevices(mDevices);
			mDevicesDirty = false;
		}
	}

	private void ApplyMicrophone(bool force)
	{
		if (!SupportsMicrophoneSelection)
		{
			mActiveMicrophoneName = string.Empty;
			return;
		}
		if (force)
		{
			mDevicesDirty = true;
		}
		mLocalVoiceLevel = default;
		mSession.Engine.SetMicrophoneMute(mute: true);
		mRequestedMicrophoneMute = true;
		mMicrophoneConfirmedOn = false;
		try
		{
			RefreshDevices();
			string text = null;
			string name = mRequestedMicrophoneName;
			string interfaceId = null;
			YouMeTalkWindowsAudio.Device device;
			if (!string.IsNullOrEmpty(mRequestedMicrophoneName))
			{
				foreach (YouMeTalkWindowsAudio.Device mDevice in mDevices)
				{
					if (string.Equals(mDevice.Name, mRequestedMicrophoneName, StringComparison.Ordinal))
					{
						text = mDevice.Id;
						break;
					}
				}
			}
			else if (YouMeTalkWindowsAudio.TryGetSystemDefaultDevice(out device, out interfaceId))
			{
				text = device.Id;
				name = device.Name;
			}
			if (text == null)
			{
				if (force || mAppliedDeviceId != string.Empty)
				{
					YouMeTalkWindowsAudio.ResetToDefault();
				}
				mAppliedDeviceId = string.Empty;
				mDefaultDeviceInterfaceId = interfaceId;
				mActiveMicrophoneName = string.Empty;
				if (!string.IsNullOrEmpty(mRequestedMicrophoneName))
				{
					SetDeviceWarning("保存的麦克风不可用，已恢复 SDK 自动选择；可以在设置中重新选择或刷新。");
				}
				else
				{
					mDeviceWarning = null;
				}
				return;
			}
			if (force || !string.Equals(mAppliedDeviceId, text, StringComparison.Ordinal))
			{
				YouMeTalkWindowsAudio.SelectDevice(text);
			}
			if (!YouMeTalkWindowsAudio.TryGetCurrentDevice(out var uid) || !string.Equals(uid, text, StringComparison.Ordinal))
			{
				throw new InvalidOperationException("SDK 未确认选择的麦克风。");
			}
			mAppliedDeviceId = text;
			mDefaultDeviceInterfaceId = interfaceId;
			mActiveMicrophoneName = name;
			mDeviceWarning = null;
		}
		catch (Exception exception)
		{
			ReportDeviceFailure(exception);
			YouMeTalkWindowsAudio.ResetToDefault();
			mAppliedDeviceId = string.Empty;
			mDefaultDeviceInterfaceId = null;
			mActiveMicrophoneName = string.Empty;
		}
	}

	private void ReportDeviceFailure(Exception exception)
	{
		if (exception is DllNotFoundException || exception is EntryPointNotFoundException || exception is BadImageFormatException || exception is PlatformNotSupportedException)
		{
			mDeviceApiUnavailable = true;
		}
		SetDeviceWarning("麦克风选择或枚举失败：" + YouMeTalkVoiceSession.DescribeException(exception));
	}

	private void SetDeviceWarning(string warning)
	{
		if (!string.Equals(mDeviceWarning, warning, StringComparison.Ordinal))
		{
			mDeviceWarning = warning;
			Debug.LogWarning("[Voice][YouMeTalk] " + warning);
		}
	}

	private void ApplyMemberVolumes()
	{
		foreach (string mMember in mMembers)
		{
			uint num = ((!mMutedIds.Contains(mMember)) ? 100u : 0u);
			if (!mAppliedUserVolumes.TryGetValue(mMember, out var value) || value != num)
			{
				YouMeTalkVoiceSession.CheckResult(mSession.Engine.SetUserVolume(mMember, num), "设置成员播放音量");
				mAppliedUserVolumes[mMember] = num;
			}
		}
	}

	private void OnMembersChanged(string json, bool isUpdate)
	{
		if (mDisposed || !mSession.IsJoined)
		{
			return;
		}
		try
		{
			JsonData jsonData = JsonMapper.ToObject(json)["memchange"];
			if (jsonData == null || !jsonData.IsArray)
			{
				throw new InvalidOperationException();
			}
			for (int i = 0; i < jsonData.Count; i++)
			{
				string text = (string)jsonData[i]["userid"];
				bool flag = (bool)jsonData[i]["isJoin"];
				if (!string.IsNullOrEmpty(text) && !string.Equals(text, LocalPlayerId, StringComparison.Ordinal))
				{
					if (flag)
					{
						mMembers.Add(text);
						continue;
					}
					mMembers.Remove(text);
					mAppliedUserVolumes.Remove(text);
					mRemoteVoiceLevels.Remove(text);
				}
			}
			if (!isUpdate)
			{
				mMembersReady = true;
				mMembersDeadline = 0.0;
			}
			if (mConfigured)
			{
				ApplyMemberVolumes();
				if (mMembersReady)
				{
					mSession.Engine.SetSpeakerMute(bMute: false);
				}
			}
			StateChanged?.Invoke();
		}
		catch (Exception exception)
		{
			FailAudio(exception);
		}
	}

	private void OnAudioEvent(YouMeEvent eventType, YouMeErrorCode error, string parameter)
	{
		if (!IsAvailable)
		{
			return;
		}
		switch (eventType)
		{
		case YouMeEvent.YOUME_EVENT_MY_MIC_LEVEL:
			if (IsTransmitRequested)
			{
				mLocalVoiceLevel = (Level: Mathf.Clamp01((float)error / 10f), At: mSession.CurrentTime);
			}
			return;
		case YouMeEvent.YOUME_EVENT_FAREND_VOICE_LEVEL:
			if (!string.IsNullOrEmpty(parameter) && mMembers.Contains(parameter))
			{
				if (error > YouMeErrorCode.YOUME_SUCCESS)
				{
					mRemoteVoiceLevels[parameter] = (Mathf.Clamp01((float)error / 10f), mSession.CurrentTime);
				}
				else
				{
					mRemoteVoiceLevels.Remove(parameter);
				}
			}
			return;
		}
		if (error != YouMeErrorCode.YOUME_SUCCESS)
		{
			return;
		}
		switch (eventType)
		{
		case YouMeEvent.YOUME_EVENT_AUDIO_INPUT_DEVICE_CONNECT:
		case YouMeEvent.YOUME_EVENT_AUDIO_INPUT_DEVICE_DISCONNECT:
			mDevicesDirty = true;
			mMicrophoneRefreshRequested = true;
			mLocalVoiceLevel = default;
			break;
		case YouMeEvent.YOUME_EVENT_MIC_CTR_ON:
		case YouMeEvent.YOUME_EVENT_LOCAL_MIC_ON:
			mMicrophoneConfirmedOn = true;
			if (mRequestedMicrophoneMute != false)
			{
				mRequestedMicrophoneMute = null;
				TryApplyTransmitGate();
			}
			break;
		case YouMeEvent.YOUME_EVENT_MIC_CTR_OFF:
		case YouMeEvent.YOUME_EVENT_LOCAL_MIC_OFF:
			mMicrophoneConfirmedOn = false;
			mLocalVoiceLevel = default;
			break;
		case YouMeEvent.YOUME_EVENT_OTHERS_MIC_OFF:
		case YouMeEvent.YOUME_EVENT_OTHERS_VOICE_OFF:
			if (parameter != null)
			{
				mRemoteVoiceLevels.Remove(parameter);
			}
			break;
		}
	}

	private void OnSessionStateChanged()
	{
		ClearConnectionState();
		StateChanged?.Invoke();
	}

	private void ClearConnectionState()
	{
		mConfigured = false;
		mDevicesDirty = true;
		mMicrophoneRefreshRequested = false;
		mAppliedDeviceId = null;
		mDefaultDeviceInterfaceId = null;
		mNextDefaultDeviceCheck = 0.0;
		mActiveMicrophoneName = string.Empty;
		mMembersReady = false;
		mMembersDeadline = 0.0;
		mRequestedMicrophoneMute = null;
		mMicrophoneConfirmedOn = false;
		mLocalVoiceLevel = default;
		mMembers.Clear();
		mAppliedUserVolumes.Clear();
		mRemoteVoiceLevels.Clear();
	}

	private void FailAudio(Exception exception)
	{
		ClearConnectionState();
		mSession.RequestStop("YouMeTalk 音频配置失败：" + YouMeTalkVoiceSession.DescribeException(exception));
	}

	private static uint ToVolume(float value, uint maximum)
	{
		if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0f)
		{
			return 0u;
		}
		return (uint)Mathf.RoundToInt(Mathf.Min(value, (float)maximum / 100f) * 100f);
	}
}
