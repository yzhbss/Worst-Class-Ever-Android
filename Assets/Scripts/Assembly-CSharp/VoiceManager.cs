using System.Collections.Generic;
using UnityEngine;

public sealed class VoiceManager : MonoSingletonT<VoiceManager>
{
	private IVoiceBackend mBackend;

	private IVoiceBackend sampledBackend;

	private int sampledVoiceFrame = -1;

	private readonly List<VoiceActivity> backendActivity = new List<VoiceActivity>();

	private DissonanceVoiceBackend mDissonanceBackend;

	private bool mResumeDissonancePending;

	private YouMeTalkVoiceSession mYouMeTalkSession;

	private YouMeTalkVoiceBackend mYouMeTalkBackend;

	[SerializeField]
	[Tooltip("可覆写游密应用配置；留空时读取 Resources/YouMeTalkVoiceSettings，缺失时停止语音接入。")]
	private YouMeTalkVoiceSettings mYouMeTalkSettings;

	private readonly HashSet<string> mRoomMutedVoiceIds = new HashSet<string>();

	private string mMicrophoneName;

	private bool mHasMicrophone;

	private float mMicrophoneGain;

	private bool mHasMicrophoneGain;

	private float mPlaybackVolume;

	private bool mHasPlaybackVolume;

	private EVoiceActivationMode mActivationMode;

	private bool mHasActivationMode;

	private bool mPushToTalkPressed;

	public const float MaximumMicrophoneGainDb = 12f;

	public const string SystemDefaultMicrophone = "__system_default__";

	public static bool UsesIndependentVoice => UsesYouMeTalk;

	public static bool UsesYouMeTalk { get; private set; }

	public bool SupportsMicrophoneSelection
	{
		get
		{
			if (UsesYouMeTalk)
			{
				return mYouMeTalkBackend?.SupportsMicrophoneSelection ?? YouMeTalkWindowsAudio.IsSupported;
			}
			return true;
		}
	}

	public bool SupportsVoiceActivation
	{
		get
		{
			if (UsesYouMeTalk)
			{
				return mYouMeTalkBackend?.SupportsVoiceActivation ?? YouMeTalkWindowsAudio.IsSupported;
			}
			return true;
		}
	}

	public bool IsUsingDefaultMicrophone
	{
		get
		{
			if (UsesYouMeTalk)
			{
				return mYouMeTalkBackend?.IsUsingDefaultMicrophone ?? false;
			}
			return false;
		}
	}

	public bool UsesPushToTalk
	{
		get
		{
			if (mHasActivationMode)
			{
				return mActivationMode == EVoiceActivationMode.PushToTalk;
			}
			return true;
		}
	}

	public bool IsPushToTalkPressed
	{
		get
		{
			if (UsesPushToTalk)
			{
				return mPushToTalkPressed;
			}
			return false;
		}
	}

	internal string RequestedMicrophoneName => mMicrophoneName;

	public string LocalPlayerId
	{
		get
		{
			mDissonanceBackend?.Update();
			if (!UsesYouMeTalk)
			{
				return mBackend?.LocalPlayerId;
			}
			return mYouMeTalkSession?.LocalPlayerId ?? string.Empty;
		}
	}

	public string ActiveMicrophoneName
	{
		get
		{
			mBackend?.Update();
			return mBackend?.ActiveMicrophoneName;
		}
	}

	public void CollectVoiceActivity(List<VoiceActivity> activities)
	{
		activities.Clear();
		if (sampledVoiceFrame != Time.frameCount || sampledBackend != mBackend)
		{
			backendActivity.Clear();
			(mBackend as IVoiceActivitySource)?.CollectVoiceActivity(backendActivity);
			sampledBackend = mBackend;
			sampledVoiceFrame = Time.frameCount;
		}
		activities.AddRange(backendActivity);
		string text = ((!UsesYouMeTalk) ? mBackend?.LocalPlayerId : mYouMeTalkSession?.LocalPlayerId);
		float level = 0f;
		for (int num = activities.Count - 1; num >= 0; num--)
		{
			VoiceActivity voiceActivity = activities[num];
			if (!string.IsNullOrEmpty(text) && !(voiceActivity.VoiceId != text))
			{
				level = voiceActivity.Level;
				if (UsesPushToTalk)
				{
					activities.RemoveAt(num);
				}
				else
				{
					activities[num] = new VoiceActivity(voiceActivity.VoiceId, voiceActivity.Level, isLocal: true);
				}
			}
		}
		if (IsPushToTalkPressed)
		{
			activities.Add(new VoiceActivity(text, level, isLocal: true));
		}
	}

	protected override void Awake()
	{
		base.Awake();
		UsesYouMeTalk = false;
		mDissonanceBackend = new DissonanceVoiceBackend();
		mBackend = mDissonanceBackend;
		mDissonanceBackend.StateChanged += OnBackendStateChanged;
		mDissonanceBackend.Update();
	}

	public void PrepareSession(ENetworkType networkType, string roomId, string userId)
	{
		bool flag = networkType == ENetworkType.UOS;
		if (flag && UsesYouMeTalk && mYouMeTalkSession != null && !mYouMeTalkSession.IsDisposed && mYouMeTalkSession.RoomId == roomId && mYouMeTalkSession.LocalPlayerId == userId)
		{
			return;
		}
		LeaveRoom();
		UsesYouMeTalk = flag;
		mBackend = (flag ? null : mDissonanceBackend);
		mResumeDissonancePending = !flag && !YouMeTalkRuntimeBridge.CanStartOtherVoiceCapture;
		mDissonanceBackend.SetSuspended(flag || mResumeDissonancePending);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI(string.Format("[Voice] 当前语音后端：{0}；网络：{1}。后端已选择，连接状态见后续日志。", flag ? "YouMeTalk" : "Dissonance", networkType));
		}
		if (flag)
		{
			if (string.IsNullOrEmpty(roomId) || string.IsNullOrEmpty(userId))
			{
				Debug.LogError("[Voice][YouMeTalk] 语音会话缺少房间或用户身份，本次不加入语音频道。");
				return;
			}
			YouMeTalkVoiceSettings youMeTalkVoiceSettings = ((mYouMeTalkSettings != null) ? mYouMeTalkSettings : Resources.Load<YouMeTalkVoiceSettings>("YouMeTalkVoiceSettings"));
			if (youMeTalkVoiceSettings == null)
			{
				Debug.LogError("[Voice][YouMeTalk] 未找到应用配置，请提供 Resources/YouMeTalkVoiceSettings 或配置覆写；本次语音不会启动。");
			}
			mYouMeTalkSession = new YouMeTalkVoiceSession(roomId, userId, youMeTalkVoiceSettings);
			mYouMeTalkBackend = new YouMeTalkVoiceBackend(mYouMeTalkSession);
			mBackend = mYouMeTalkBackend;
			mYouMeTalkBackend.StateChanged += OnBackendStateChanged;
		}
		OnBackendStateChanged();
	}

	public void EnterRoom()
	{
		mYouMeTalkSession?.Start();
	}

	public void LeaveRoom()
	{
		if (mYouMeTalkBackend != null)
		{
			mYouMeTalkBackend.StateChanged -= OnBackendStateChanged;
			sampledBackend = null;
			sampledVoiceFrame = -1;
			backendActivity.Clear();
			mYouMeTalkBackend.Dispose();
			if (mBackend == mYouMeTalkBackend)
			{
				mBackend = null;
			}
			mYouMeTalkBackend = null;
		}
		YouMeTalkVoiceSession youMeTalkVoiceSession = mYouMeTalkSession;
		mYouMeTalkSession = null;
		youMeTalkVoiceSession?.Dispose();
		mPushToTalkPressed = false;
		mBackend?.SetPushToTalk(pressed: false);
		ClearRoomMutes();
	}

	protected override void OnUpdate(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		YouMeTalkRuntimeBridge.Update();
		if (mResumeDissonancePending && YouMeTalkRuntimeBridge.CanStartOtherVoiceCapture)
		{
			mResumeDissonancePending = false;
			mDissonanceBackend?.SetSuspended(suspended: false);
		}
		mDissonanceBackend?.Update();
		mYouMeTalkSession?.Update();
		mYouMeTalkBackend?.Update();
	}

	public void GetMicrophoneDevices(List<string> devices)
	{
		devices.Clear();
		mBackend?.Update();
		mBackend?.GetMicrophoneDevices(devices);
		if (mBackend == null)
		{
			devices.AddRange(Microphone.devices);
		}
	}

	public void SetMicrophone(string deviceName)
	{
		if (deviceName == "__system_default__")
		{
			deviceName = null;
		}
		mMicrophoneName = deviceName;
		mHasMicrophone = true;
		mBackend?.SetMicrophone(deviceName);
	}

	public void SetMicrophoneGain(float gain)
	{
		mMicrophoneGain = gain;
		mHasMicrophoneGain = true;
		mBackend?.SetMicrophoneGain(gain);
	}

	public void SetPlaybackVolume(float volume)
	{
		mPlaybackVolume = volume;
		mHasPlaybackVolume = true;
		mBackend?.SetPlaybackVolume(volume);
	}

	public void SetActivationMode(EVoiceActivationMode mode)
	{
		mActivationMode = mode;
		mHasActivationMode = true;
		mPushToTalkPressed = false;
		mBackend?.SetActivationMode(mode);
		mBackend?.SetPushToTalk(pressed: false);
	}

	public void SetPushToTalk(bool pressed)
	{
		bool flag = pressed && (!mHasActivationMode || mActivationMode == EVoiceActivationMode.PushToTalk);
		if (mPushToTalkPressed != flag)
		{
			mPushToTalkPressed = flag;
			mBackend?.SetPushToTalk(flag);
		}
	}

	public void ResetMicrophoneCapture()
	{
		mBackend?.Update();
		mBackend?.ResetMicrophoneCapture();
	}

	public void ApplyRoomMutes(IReadOnlyCollection<string> voiceIds)
	{
		mRoomMutedVoiceIds.Clear();
		foreach (string voiceId in voiceIds)
		{
			if (!string.IsNullOrEmpty(voiceId))
			{
				mRoomMutedVoiceIds.Add(voiceId);
			}
		}
		mBackend?.ApplyRoomMutes(mRoomMutedVoiceIds);
	}

	public void ClearRoomMutes()
	{
		mRoomMutedVoiceIds.Clear();
		mBackend?.ClearRoomMutes();
	}

	private void OnBackendStateChanged()
	{
		if (mBackend != null)
		{
			if (mHasMicrophone)
			{
				mBackend.SetMicrophone(mMicrophoneName);
			}
			if (mHasMicrophoneGain)
			{
				mBackend.SetMicrophoneGain(mMicrophoneGain);
			}
			if (mHasPlaybackVolume)
			{
				mBackend.SetPlaybackVolume(mPlaybackVolume);
			}
			if (mHasActivationMode)
			{
				mBackend.SetActivationMode(mActivationMode);
			}
			mBackend.ApplyRoomMutes(mRoomMutedVoiceIds);
			mBackend.SetPushToTalk(mPushToTalkPressed);
		}
	}

	protected override void OnSingletonDestroy()
	{
		ReleaseBackend();
		base.OnSingletonDestroy();
	}

	private void OnDestroy()
	{
		ReleaseBackend();
	}

	private void ReleaseBackend()
	{
		LeaveRoom();
		if (mDissonanceBackend != null)
		{
			mDissonanceBackend.StateChanged -= OnBackendStateChanged;
			sampledBackend = null;
			sampledVoiceFrame = -1;
			backendActivity.Clear();
			mDissonanceBackend.Dispose();
			mDissonanceBackend = null;
			mResumeDissonancePending = false;
			mBackend = null;
			UsesYouMeTalk = false;
			mRoomMutedVoiceIds.Clear();
		}
	}
}
