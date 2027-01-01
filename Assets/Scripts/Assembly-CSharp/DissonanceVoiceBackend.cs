using System;
using System.Collections.Generic;
using Dissonance;
using Dissonance.Audio.Capture;
using Dissonance.Integrations.MirrorIgnorance;
using UnityEngine;

public sealed class DissonanceVoiceBackend : IVoiceBackend, IDisposable, IVoiceActivitySource
{
	private readonly Dictionary<VoicePlayerState, bool> mPreviousPlaybackMutes = new Dictionary<VoicePlayerState, bool>();

	private DissonanceComms mComms;

	private VoiceBroadcastTrigger mBroadcastTrigger;

	private MirrorIgnoranceCommsNetwork mNetwork;

	private bool mSuspended;

	private bool mCommsSuspended;

	private bool mPreviousCommsEnabled;

	private bool mNetworkSuspended;

	private bool mResumeNetworkEnabled;

	private bool mTriggerSuspended;

	private bool mPreviousTriggerEnabled;

	private string mLocalPlayerId = string.Empty;

	private bool mMicrophoneCaptureReady;

	private bool mDisposed;

	private double nextCommsSearch;

	public bool IsAvailable
	{
		get
		{
			if (!mDisposed && !mSuspended)
			{
				return mComms != null;
			}
			return false;
		}
	}

	public string LocalPlayerId
	{
		get
		{
			if (!IsAvailable)
			{
				return string.Empty;
			}
			return mComms.LocalPlayerName ?? string.Empty;
		}
	}

	public string ActiveMicrophoneName
	{
		get
		{
			if (!IsAvailable)
			{
				return string.Empty;
			}
			return mComms.MicrophoneCapture?.Device ?? string.Empty;
		}
	}

	public event Action StateChanged;

	public void CollectVoiceActivity(List<VoiceActivity> activities)
	{
		if (!IsAvailable)
		{
			return;
		}
		foreach (VoicePlayerState player in mComms.Players)
		{
			float inputAmplitude = player.InputAmplitude;
			if (player.IsSpeaking && !(inputAmplitude < 0.002f) && (!player.IsLocalPlayer || !mComms.IsMuted))
			{
				activities.Add(new VoiceActivity(player.Name, Mathf.Clamp01(Mathf.Sqrt(inputAmplitude))));
			}
		}
	}

	public void Update()
	{
		if (mDisposed)
		{
			return;
		}
		DissonanceComms dissonanceComms = DissonanceComms.RegisteredInstance;
		if (dissonanceComms == null && Time.unscaledTimeAsDouble >= nextCommsSearch)
		{
			nextCommsSearch = Time.unscaledTimeAsDouble + 0.5;
			dissonanceComms = DissonanceComms.GetSingleton();
		}
		bool flag = (object)dissonanceComms != mComms;
		if (flag)
		{
			ReleaseComms();
			mComms = dissonanceComms;
			if (mComms != null)
			{
				BasicMicrophoneCapture.AllowShortGapRecovery = CanRecoverShortGap;
				mComms.OnPlayerJoinedSession += OnPlayerJoinedSession;
			}
		}
		if (mComms != null)
		{
			if (mBroadcastTrigger == null)
			{
				VoiceBroadcastTrigger component = mComms.GetComponent<VoiceBroadcastTrigger>();
				if ((object)component != mBroadcastTrigger)
				{
					mBroadcastTrigger = component;
					mTriggerSuspended = false;
					flag = true;
				}
			}
			if (mNetwork == null)
			{
				MirrorIgnoranceCommsNetwork component2 = mComms.GetComponent<MirrorIgnoranceCommsNetwork>();
				if ((object)component2 != mNetwork)
				{
					mNetwork = component2;
					mNetworkSuspended = false;
					flag = true;
				}
			}
			if (mSuspended)
			{
				SuspendComponents();
				return;
			}
			flag |= RestoreComponents();
			string text = mComms.LocalPlayerName ?? string.Empty;
			if (mLocalPlayerId != text)
			{
				mLocalPlayerId = text;
				flag = true;
			}
			if (!mMicrophoneCaptureReady && mComms.MicrophoneCapture != null)
			{
				mMicrophoneCaptureReady = true;
				flag = true;
			}
		}
		if (flag && !mSuspended)
		{
			StateChanged?.Invoke();
		}
	}

	public void SetSuspended(bool suspended)
	{
		if (mDisposed)
		{
			return;
		}
		bool num = mSuspended != suspended;
		if (num)
		{
			nextCommsSearch = 0.0;
			mSuspended = suspended;
			if (suspended)
			{
				RestoreRoomMutes();
				if (mBroadcastTrigger != null)
				{
					mBroadcastTrigger.isPushing = false;
				}
			}
		}
		Update();
		if (num)
		{
			DebugUtil.LogI(suspended ? "[Voice][Dissonance] 已暂停语音组件；YouMeTalk 接管语音，Dissonance 网络和采集保持停用。" : "[Voice][Dissonance] 已解除暂停，恢复组件原有启用状态；语音网络状态见后续日志。");
		}
	}

	public void GetMicrophoneDevices(List<string> devices)
	{
		if (!mDisposed && !mSuspended && devices != null)
		{
			if (IsAvailable)
			{
				mComms.GetMicrophoneDevices(devices);
			}
			else
			{
				devices.AddRange(Microphone.devices);
			}
		}
	}

	public void SetMicrophone(string deviceName)
	{
		if (IsAvailable)
		{
			mComms.MicrophoneName = deviceName;
		}
	}

	public void SetMicrophoneGain(float gain)
	{
		if (IsAvailable)
		{
			mComms.MicrophoneGain = gain;
		}
	}

	public void SetPlaybackVolume(float volume)
	{
		if (IsAvailable)
		{
			mComms.RemoteVoiceVolume = volume;
		}
	}

	public void SetActivationMode(EVoiceActivationMode mode)
	{
		if (IsAvailable && !(mBroadcastTrigger == null) && mBroadcastTrigger.isActiveAndEnabled)
		{
			mBroadcastTrigger.isPushing = false;
			mBroadcastTrigger.Mode = ((mode != EVoiceActivationMode.PushToTalk) ? CommActivationMode.VoiceActivation : CommActivationMode.PushToTalk);
		}
	}

	public void SetPushToTalk(bool pressed)
	{
		if (IsAvailable && mBroadcastTrigger != null && mBroadcastTrigger.isActiveAndEnabled)
		{
			mBroadcastTrigger.isPushing = pressed && mBroadcastTrigger.Mode == CommActivationMode.PushToTalk;
		}
	}

	public void ResetMicrophoneCapture()
	{
		if (IsAvailable)
		{
			mComms.ResetMicrophoneCapture();
		}
	}

	public void ApplyRoomMutes(IReadOnlyCollection<string> voiceIds)
	{
		RestoreRoomMutes();
		if (!IsAvailable || voiceIds == null)
		{
			return;
		}
		foreach (string voiceId in voiceIds)
		{
			if (!string.IsNullOrEmpty(voiceId) && !(voiceId == mComms.LocalPlayerName))
			{
				VoicePlayerState voicePlayerState = mComms.FindPlayer(voiceId);
				if (voicePlayerState != null && !mPreviousPlaybackMutes.ContainsKey(voicePlayerState))
				{
					mPreviousPlaybackMutes.Add(voicePlayerState, voicePlayerState.IsLocallyMuted);
					voicePlayerState.IsLocallyMuted = true;
				}
			}
		}
	}

	public void ClearRoomMutes()
	{
		RestoreRoomMutes();
	}

	public void Dispose()
	{
		if (!mDisposed)
		{
			mDisposed = true;
			ReleaseComms();
			StateChanged = null;
		}
	}

	private void OnPlayerJoinedSession(VoicePlayerState player)
	{
		if (!mDisposed && !mSuspended)
		{
			StateChanged?.Invoke();
		}
	}

	private void SuspendComponents()
	{
		if (mNetwork != null)
		{
			if (!mNetworkSuspended)
			{
				mResumeNetworkEnabled = mNetwork.enabled;
				mNetworkSuspended = true;
			}
			if (mNetwork.enabled)
			{
				mResumeNetworkEnabled = true;
				mNetwork.enabled = false;
			}
		}
		if (mBroadcastTrigger != null)
		{
			if (!mTriggerSuspended)
			{
				mPreviousTriggerEnabled = mBroadcastTrigger.enabled;
				mTriggerSuspended = true;
			}
			mBroadcastTrigger.isPushing = false;
			if (mBroadcastTrigger.enabled)
			{
				mBroadcastTrigger.enabled = false;
			}
		}
		if (mComms != null)
		{
			if (!mCommsSuspended)
			{
				mPreviousCommsEnabled = mComms.enabled;
				mCommsSuspended = true;
			}
			if (mComms.enabled)
			{
				mComms.enabled = false;
			}
		}
	}

	private bool RestoreComponents()
	{
		bool result = mCommsSuspended || mNetworkSuspended || mTriggerSuspended;
		if (mCommsSuspended && mComms != null)
		{
			mComms.enabled = mPreviousCommsEnabled;
		}
		if (mTriggerSuspended && mBroadcastTrigger != null)
		{
			mBroadcastTrigger.isPushing = false;
			mBroadcastTrigger.enabled = mPreviousTriggerEnabled;
		}
		if (mNetworkSuspended && mNetwork != null)
		{
			mResumeNetworkEnabled |= mNetwork.enabled;
			mNetwork.enabled = mResumeNetworkEnabled;
		}
		mCommsSuspended = false;
		mTriggerSuspended = false;
		mNetworkSuspended = false;
		return result;
	}

	private void RestoreRoomMutes()
	{
		foreach (KeyValuePair<VoicePlayerState, bool> mPreviousPlaybackMute in mPreviousPlaybackMutes)
		{
			if (mPreviousPlaybackMute.Key.IsConnected)
			{
				mPreviousPlaybackMute.Key.IsLocallyMuted = mPreviousPlaybackMute.Value;
			}
		}
		mPreviousPlaybackMutes.Clear();
	}

	private static bool CanRecoverShortGap()
	{
		if (CampusGateLayoutComponent.ActiveLayout != null && MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
			return curState == EClassroomState.Prepare || curState == EClassroomState.Classing;
		}
		return false;
	}

	private void ReleaseComms()
	{
		if ((object)mComms != null)
		{
			BasicMicrophoneCapture.AllowShortGapRecovery = null;
			mComms.OnPlayerJoinedSession -= OnPlayerJoinedSession;
		}
		RestoreRoomMutes();
		if (mBroadcastTrigger != null)
		{
			mBroadcastTrigger.isPushing = false;
		}
		mBroadcastTrigger = null;
		mNetwork = null;
		mComms = null;
		mCommsSuspended = false;
		mTriggerSuspended = false;
		mNetworkSuspended = false;
		mLocalPlayerId = string.Empty;
		mMicrophoneCaptureReady = false;
	}
}
