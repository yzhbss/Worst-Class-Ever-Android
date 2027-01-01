using System;
using System.Collections.Generic;
using UnityEngine;
using YouMe;

internal static class YouMeTalkRuntimeBridge
{
	private enum ERuntimeState
	{
		Uninitialized = 0,
		Initializing = 1,
		Ready = 2,
		Joining = 3,
		Joined = 4,
		Reconnecting = 5,
		Leaving = 6,
		Faulted = 7,
		Stopped = 8
	}

	private readonly struct PendingEvent
	{
		public YouMeTalkVoiceSession Owner { get; }

		public YouMeEvent EventType { get; }

		public YouMeErrorCode Error { get; }

		public string Channel { get; }

		public string Parameter { get; }

		public bool IsMembers { get; }

		public bool IsUpdate { get; }

		public PendingEvent(YouMeTalkVoiceSession owner, YouMeEvent eventType, YouMeErrorCode error, string channel, string parameter, bool isMembers, bool isUpdate)
		{
			Owner = owner;
			EventType = eventType;
			Error = error;
			Channel = channel;
			Parameter = parameter;
			IsMembers = isMembers;
			IsUpdate = isUpdate;
		}
	}

	private static YouMeVoiceAPI mApi;

	private static ERuntimeState mState;

	private static YouMeTalkVoiceSession mCurrentSession;

	private static YouMeTalkVoiceSession mPendingSession;

	private static YouMeTalkRuntimePump mPump;

	private static Func<double> mClock;

	private static double mDeadline;

	private static float mTimeoutSeconds;

	private static bool mInitAttempted;

	private static bool mOwnsEngine;

	private static bool mEchoCancellationAutomatic;

	private static bool mUpdating;

	private static bool mQueueOverflow;

	private static string mFailureReason;

	private static bool mCaptureMayBeOwned;

	private static string mAppKey;

	private static string mAppSecret;

	private static YOUME_RTC_SERVER_REGION mRegion;

	private static string mExtendedRegion;

	private const int mMaximumPendingEvents = 256;

	private static readonly Queue<PendingEvent> mEvents = new Queue<PendingEvent>(32);

	internal static bool CanStartOtherVoiceCapture => !mCaptureMayBeOwned;

	internal static void SetEchoCancellationAutomatic(bool automatic)
	{
		mEchoCancellationAutomatic = automatic;
		if (mState == ERuntimeState.Ready || mState == ERuntimeState.Joined)
		{
			ApplyEchoCancellation("设置变更");
		}
	}

	internal static void Attach(YouMeTalkVoiceSession session)
	{
		if (mState == ERuntimeState.Faulted || mState == ERuntimeState.Stopped)
		{
			session.Fail(mFailureReason ?? "YouMeTalk 运行时已停止，不能再创建频道。");
			return;
		}
		if ((mCurrentSession != null && !mCurrentSession.IsDisposed) || (mPendingSession != null && !mPendingSession.IsDisposed))
		{
			session.Fail("已有 YouMeTalk 会话正在使用或等待频道。");
			return;
		}
		if (mState != ERuntimeState.Uninitialized && !MatchesConfiguration(session.Settings))
		{
			session.Fail("YouMeTalk 应用配置与本进程已初始化的配置不同，需要重启应用。");
			return;
		}
		mPendingSession = session;
		session.SetState(EYouMeTalkSessionState.Initializing);
		if (session.IsDisposed)
		{
			return;
		}
		try
		{
			if (mState == ERuntimeState.Uninitialized)
			{
				Initialize(session);
			}
			Update();
		}
		catch (Exception exception)
		{
			Fault("YouMeTalk 初始化失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
	}

	internal static void Release(YouMeTalkVoiceSession session)
	{
		if (mPendingSession == session)
		{
			mPendingSession = null;
		}
		if (mCurrentSession != session || mState == ERuntimeState.Leaving || mState == ERuntimeState.Faulted || mState == ERuntimeState.Stopped)
		{
			return;
		}
		try
		{
			BeginLeave();
		}
		catch (Exception exception)
		{
			Fault("YouMeTalk 退出频道失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
	}

	internal static YouMeVoiceAPI GetEngine(YouMeTalkVoiceSession session)
	{
		if (mCurrentSession != session || (mState != ERuntimeState.Joining && mState != ERuntimeState.Joined && mState != ERuntimeState.Reconnecting))
		{
			return null;
		}
		return mApi;
	}

	internal static void Update()
	{
		if (mUpdating || mState == ERuntimeState.Uninitialized || mState == ERuntimeState.Stopped)
		{
			return;
		}
		if (mState == ERuntimeState.Faulted)
		{
			ConfirmFaultedCaptureExit();
			return;
		}
		mUpdating = true;
		try
		{
			if (mQueueOverflow)
			{
				Fault("YouMeTalk 待处理事件超出上限，已停止频道交接。");
				return;
			}
			if (mCurrentSession != null && mCurrentSession.HasPendingFailure && !mCurrentSession.IsDisposed)
			{
				mCurrentSession.Fail(mCurrentSession.FailureReason);
			}
			while (mEvents.Count > 0 && mState != ERuntimeState.Faulted && mState != ERuntimeState.Stopped)
			{
				ProcessEvent(mEvents.Dequeue());
			}
			if (mDeadline > 0.0 && mClock() >= mDeadline)
			{
				Fault("YouMeTalk 初始化、加入、重连或退出频道超时；当前进程不再复用引擎。");
			}
			else if (mState == ERuntimeState.Ready && mPendingSession != null)
			{
				BeginJoin();
			}
		}
		catch (Exception exception)
		{
			Fault("YouMeTalk 频道处理失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
		finally
		{
			mUpdating = false;
		}
	}

	internal static void Shutdown()
	{
		if (mState == ERuntimeState.Stopped)
		{
			return;
		}
		mState = ERuntimeState.Stopped;
		mDeadline = 0.0;
		Application.quitting -= Shutdown;
		YouMeTalkVoiceSession youMeTalkVoiceSession = mCurrentSession;
		YouMeTalkVoiceSession youMeTalkVoiceSession2 = mPendingSession;
		mCurrentSession = null;
		mPendingSession = null;
		youMeTalkVoiceSession?.Dispose();
		youMeTalkVoiceSession2?.Dispose();
		try
		{
			if (mOwnsEngine)
			{
				mApi.SetOnEventCallback(null);
				mApi.SetOnMemberChangeCallback(null);
				mApi.SetCallback(null);
				if (mInitAttempted)
				{
					YouMeTalkVoiceSession.CheckResult(mApi.UnInit(), "应用退出时释放引擎");
					mCaptureMayBeOwned = false;
				}
			}
		}
		catch (Exception exception)
		{
			Debug.LogWarning("YouMeTalk 应用退出清理失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
		finally
		{
			mOwnsEngine = false;
			mApi = null;
			mEvents.Clear();
			lock (YouMeVoiceAPICore.mEventActions)
			{
				YouMeVoiceAPICore.mEventActions.Clear();
			}
			if (mPump != null)
			{
				UnityEngine.Object.Destroy(mPump.gameObject);
				mPump = null;
			}
		}
	}

	private static void Initialize(YouMeTalkVoiceSession session)
	{
		YouMeTalkVoiceSettings settings = session.Settings;
		mApi = YouMeVoiceAPI.GetInstance();
		if (mApi.IsInited())
		{
			throw new InvalidOperationException("YouMeTalk 引擎已由其他调用方初始化。");
		}
		mOwnsEngine = true;
		mClock = session.Clock;
		mTimeoutSeconds = settings.ConnectionTimeoutSeconds;
		mAppKey = settings.AppKey;
		mAppSecret = settings.AppSecret;
		mRegion = settings.ServerRegion;
		mExtendedRegion = settings.ExtendedServerRegion;
		mApi.SetCallback(null);
		YouMeTalkVoiceSession.CheckResult(mApi.SetOnEventCallback(OnSdkEvent), "注册频道回调");
		YouMeTalkVoiceSession.CheckResult(mApi.SetOnMemberChangeCallback(OnSdkMembers), "注册成员回调");
		Application.quitting += Shutdown;
		GameObject gameObject = new GameObject("YouMeTalk Runtime");
		UnityEngine.Object.DontDestroyOnLoad(gameObject);
		gameObject.hideFlags = HideFlags.HideInHierarchy;
		mPump = gameObject.AddComponent<YouMeTalkRuntimePump>();
		mState = ERuntimeState.Initializing;
		mDeadline = mClock() + (double)mTimeoutSeconds;
		mInitAttempted = true;
		YouMeTalkVoiceSession.CheckResult(mApi.Init(mAppKey, mAppSecret, mRegion, mExtendedRegion), "初始化引擎");
	}

	private static void BeginJoin()
	{
		YouMeTalkVoiceSession youMeTalkVoiceSession = mPendingSession;
		mPendingSession = null;
		if (!youMeTalkVoiceSession.IsDisposed)
		{
			if (mApi.IsInAnyChannel())
			{
				youMeTalkVoiceSession.Fail("YouMeTalk 仍存在未退出频道，已停止频道交接。");
				Fault("YouMeTalk 原生频道状态与退出确认不一致。");
				return;
			}
			mCurrentSession = youMeTalkVoiceSession;
			mTimeoutSeconds = youMeTalkVoiceSession.Settings.ConnectionTimeoutSeconds;
			mState = ERuntimeState.Joining;
			mCaptureMayBeOwned = true;
			mDeadline = mClock() + (double)mTimeoutSeconds;
			YouMeTalkVoiceSession.CheckResult(mApi.JoinChannel(youMeTalkVoiceSession.LocalPlayerId, youMeTalkVoiceSession.RoomId, YouMeUserRole.YOUME_USER_TALKER_FREE, bSingleMode: true), "加入频道");
			youMeTalkVoiceSession.SetState(EYouMeTalkSessionState.Joining);
		}
	}

	private static void BeginLeave()
	{
		bool num = mState == ERuntimeState.Joined || mState == ERuntimeState.Reconnecting;
		mState = ERuntimeState.Leaving;
		mDeadline = mClock() + (double)mTimeoutSeconds;
		if (num)
		{
			try
			{
				mApi.SetMicrophoneMute(mute: true);
				mApi.SetSpeakerMute(bMute: true);
			}
			catch (Exception exception)
			{
				Debug.LogWarning("YouMeTalk 退房前静音失败，继续退出频道：" + YouMeTalkVoiceSession.DescribeException(exception));
			}
			try
			{
				mApi.ReleaseMicSync();
			}
			catch (Exception exception2)
			{
				Debug.LogWarning("YouMeTalk 退房前释放采集失败，继续等待退房确认：" + YouMeTalkVoiceSession.DescribeException(exception2));
			}
		}
		YouMeTalkVoiceSession.CheckResult(mApi.LeaveChannelAll(), "退出所有频道");
	}

	private static void OnSdkEvent(YouMeEvent eventType, YouMeErrorCode error, string channel, string parameter)
	{
		Enqueue(new PendingEvent(mCurrentSession, eventType, error, channel, parameter, isMembers: false, isUpdate: false));
	}

	private static void OnSdkMembers(string channel, string members, bool isUpdate)
	{
		Enqueue(new PendingEvent(mCurrentSession, YouMeEvent.YOUME_EVENT_INIT_OK, YouMeErrorCode.YOUME_SUCCESS, channel, members, isMembers: true, isUpdate));
	}

	private static void Enqueue(PendingEvent pending)
	{
		if (mState != ERuntimeState.Stopped && (mState != ERuntimeState.Faulted || (!pending.IsMembers && pending.EventType == YouMeEvent.YOUME_EVENT_LEAVED_ALL && mCaptureMayBeOwned)))
		{
			if (mEvents.Count >= 256)
			{
				mQueueOverflow = true;
			}
			else
			{
				mEvents.Enqueue(pending);
			}
		}
	}

	private static void ConfirmFaultedCaptureExit()
	{
		while (mEvents.Count > 0)
		{
			PendingEvent pendingEvent = mEvents.Dequeue();
			if (pendingEvent.EventType != YouMeEvent.YOUME_EVENT_LEAVED_ALL || pendingEvent.Error != YouMeErrorCode.YOUME_SUCCESS)
			{
				continue;
			}
			try
			{
				if (mOwnsEngine && mApi != null && !mApi.IsInAnyChannel())
				{
					mCaptureMayBeOwned = false;
				}
			}
			catch (Exception)
			{
			}
		}
	}

	private static void ProcessEvent(PendingEvent pending)
	{
		if (!pending.IsMembers && mState == ERuntimeState.Initializing)
		{
			if (pending.EventType == YouMeEvent.YOUME_EVENT_INIT_OK)
			{
				YouMeTalkVoiceSession.CheckResult(pending.Error, "初始化回调");
				ApplyCaptureDefaults("初始化后");
				KeepMicrophoneOpenWhenMuted();
				mState = ERuntimeState.Ready;
				mDeadline = 0.0;
			}
			else if (pending.EventType == YouMeEvent.YOUME_EVENT_INIT_FAILED)
			{
				Fault("YouMeTalk 初始化失败，错误码=" + (int)pending.Error);
			}
		}
		else
		{
			if (pending.Owner != mCurrentSession || mCurrentSession == null)
			{
				return;
			}
			if (!pending.IsMembers && pending.EventType == YouMeEvent.YOUME_EVENT_LEAVED_ALL)
			{
				if (mState == ERuntimeState.Leaving)
				{
					YouMeTalkVoiceSession.CheckResult(pending.Error, "退出频道回调");
					if (mApi.IsInAnyChannel())
					{
						Fault("YouMeTalk 退出回调后仍在频道，已停止频道交接。");
						return;
					}
					mCurrentSession = null;
					mCaptureMayBeOwned = false;
					mState = ERuntimeState.Ready;
					mDeadline = 0.0;
				}
				else
				{
					mCurrentSession.Fail("YouMeTalk 频道意外退出。");
				}
			}
			else
			{
				if (mCurrentSession.IsDisposed || mState == ERuntimeState.Leaving)
				{
					return;
				}
				bool flag = string.Equals(pending.Channel, mCurrentSession.RoomId, StringComparison.Ordinal);
				if (pending.IsMembers)
				{
					if (flag && mState == ERuntimeState.Joined)
					{
						mCurrentSession.DeliverMembers(pending.Parameter, pending.IsUpdate);
					}
					return;
				}
				bool flag2 = IsGlobalEvent(pending.EventType) && string.IsNullOrEmpty(pending.Channel);
				if (!flag && !flag2)
				{
					return;
				}
				switch (pending.EventType)
				{
				case YouMeEvent.YOUME_EVENT_JOIN_OK:
				case YouMeEvent.YOUME_EVENT_RECONNECTED:
					if (mState == ERuntimeState.Joining || mState == ERuntimeState.Reconnecting)
					{
						YouMeTalkVoiceSession.CheckResult(pending.Error, "频道就绪回调");
						mApi.SetMicrophoneMute(mute: true);
						mApi.SetSpeakerMute(bMute: true);
						if (pending.EventType == YouMeEvent.YOUME_EVENT_JOIN_OK && mState == ERuntimeState.Joining)
						{
							ApplyCaptureDefaults("进频道后");
						}
						else
						{
							ApplyEchoCancellation("重连后");
						}
						mState = ERuntimeState.Joined;
						mDeadline = 0.0;
						mCurrentSession.SetState(EYouMeTalkSessionState.Joined);
					}
					break;
				case YouMeEvent.YOUME_EVENT_RECONNECTING:
					if (mState == ERuntimeState.Joined)
					{
						mApi.SetMicrophoneMute(mute: true);
						mApi.SetSpeakerMute(bMute: true);
						mState = ERuntimeState.Reconnecting;
						mDeadline = mClock() + (double)mTimeoutSeconds;
						mCurrentSession.SetState(EYouMeTalkSessionState.Reconnecting);
					}
					break;
				case YouMeEvent.YOUME_EVENT_JOIN_FAILED:
				case YouMeEvent.YOUME_EVENT_LEAVED_ONE:
				case YouMeEvent.YOUME_EVENT_KICK_NOTIFY:
				case YouMeEvent.YOUME_EVENT_AUDIO_START_FAIL:
					mCurrentSession.Fail("YouMeTalk 频道失败，事件=" + (int)pending.EventType + "，错误码=" + (int)pending.Error);
					break;
				case YouMeEvent.YOUME_EVENT_REC_PERMISSION_STATUS:
					if (pending.Error != YouMeErrorCode.YOUME_SUCCESS)
					{
						mCurrentSession.Fail("YouMeTalk 录音权限不可用，错误码=" + (int)pending.Error);
					}
					break;
				default:
					if (mState == ERuntimeState.Joined)
					{
						mCurrentSession.DeliverAudioEvent(pending.EventType, pending.Error, pending.Parameter);
					}
					break;
				}
			}
		}
	}

	private static bool IsGlobalEvent(YouMeEvent eventType)
	{
		if (eventType != YouMeEvent.YOUME_EVENT_RECONNECTING && eventType != YouMeEvent.YOUME_EVENT_RECONNECTED && eventType != YouMeEvent.YOUME_EVENT_LOCAL_MIC_ON && eventType != YouMeEvent.YOUME_EVENT_LOCAL_MIC_OFF && eventType != YouMeEvent.YOUME_EVENT_MIC_CTR_ON && eventType != YouMeEvent.YOUME_EVENT_MIC_CTR_OFF && eventType != YouMeEvent.YOUME_EVENT_MY_MIC_LEVEL && eventType != YouMeEvent.YOUME_EVENT_FAREND_VOICE_LEVEL && eventType != YouMeEvent.YOUME_EVENT_REC_PERMISSION_STATUS && eventType != YouMeEvent.YOUME_EVENT_AUDIO_START_FAIL && eventType != YouMeEvent.YOUME_EVENT_AUDIO_INPUT_DEVICE_CONNECT)
		{
			return eventType == YouMeEvent.YOUME_EVENT_AUDIO_INPUT_DEVICE_DISCONNECT;
		}
		return true;
	}

	private static void ApplyCaptureDefaults(string stage)
	{
		if (!YouMeTalkWindowsAudio.IsSupported)
		{
			return;
		}
		ApplyEchoCancellation(stage);
		try
		{
			YouMeTalkWindowsAudio.DisableAutomaticGain();
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[Voice][YouMeTalk] " + stage + "关闭自动增益成功。");
			}
		}
		catch (Exception exception)
		{
			Debug.LogWarning("[Voice][YouMeTalk] " + stage + "关闭自动增益失败，继续频道就绪流程：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
	}

	private static void ApplyEchoCancellation(string stage)
	{
		if (!YouMeTalkWindowsAudio.IsSupported)
		{
			return;
		}
		try
		{
			YouMeTalkWindowsAudio.SetEchoCancellationAutomatic(mEchoCancellationAutomatic);
			string text = (mEchoCancellationAutomatic ? "自动" : "关闭");
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[Voice][YouMeTalk] " + stage + "回声消除模式已设为" + text + "。");
			}
		}
		catch (Exception exception)
		{
			Debug.LogWarning("[Voice][YouMeTalk] " + stage + "设置回声消除失败：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
	}

	private static void KeepMicrophoneOpenWhenMuted()
	{
		try
		{
			YouMeTalkVoiceSession.CheckResult(mApi.SetReleaseMicWhenMute(enabled: false), "设置静音时保留录音采集");
		}
		catch (Exception exception)
		{
			Debug.LogWarning("[Voice][YouMeTalk] 无法在静音时保留麦克风设备：" + YouMeTalkVoiceSession.DescribeException(exception));
		}
	}

	private static bool MatchesConfiguration(YouMeTalkVoiceSettings settings)
	{
		if (string.Equals(mAppKey, settings.AppKey, StringComparison.Ordinal) && string.Equals(mAppSecret, settings.AppSecret, StringComparison.Ordinal) && mRegion == settings.ServerRegion)
		{
			return string.Equals(mExtendedRegion, settings.ExtendedServerRegion, StringComparison.Ordinal);
		}
		return false;
	}

	private static void Fault(string reason)
	{
		if (mState == ERuntimeState.Stopped || mState == ERuntimeState.Faulted)
		{
			return;
		}
		ERuntimeState eRuntimeState = mState;
		mState = ERuntimeState.Faulted;
		if (eRuntimeState == ERuntimeState.Uninitialized || eRuntimeState == ERuntimeState.Initializing)
		{
			SteamTelemetry.RecordYouMeInitFailure(SteamYouMeInitFailure.Runtime);
		}
		mFailureReason = reason;
		mDeadline = 0.0;
		mEvents.Clear();
		try
		{
			if (mOwnsEngine && (eRuntimeState == ERuntimeState.Joined || eRuntimeState == ERuntimeState.Reconnecting || eRuntimeState == ERuntimeState.Leaving))
			{
				mApi.SetMicrophoneMute(mute: true);
				mApi.SetSpeakerMute(bMute: true);
			}
		}
		catch (Exception)
		{
		}
		try
		{
			if (mOwnsEngine && (eRuntimeState == ERuntimeState.Joining || eRuntimeState == ERuntimeState.Joined || eRuntimeState == ERuntimeState.Reconnecting || eRuntimeState == ERuntimeState.Ready))
			{
				mApi.LeaveChannelAll();
			}
		}
		catch (Exception)
		{
		}
		YouMeTalkVoiceSession youMeTalkVoiceSession = mCurrentSession;
		YouMeTalkVoiceSession youMeTalkVoiceSession2 = mPendingSession;
		mCurrentSession = null;
		mPendingSession = null;
		youMeTalkVoiceSession?.Fail(reason);
		youMeTalkVoiceSession2?.Fail(reason);
		Debug.LogWarning(reason);
	}
}
