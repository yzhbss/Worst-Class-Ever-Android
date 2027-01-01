using System;
using UnityEngine;
using YouMe;

public sealed class YouMeTalkVoiceSession : IDisposable
{
	private sealed class SdkCallException : Exception
	{
		internal SdkCallException(string operation, YouMeErrorCode result)
			: base(operation + "失败，错误码=" + (int)result)
		{
		}
	}

	private readonly YouMeTalkVoiceSettings mSettings;

	private readonly Func<double> mClock;

	private bool mPendingFailure;

	public string RoomId { get; }

	public string LocalPlayerId { get; }

	public EYouMeTalkSessionState State { get; private set; }

	public bool IsDisposed { get; private set; }

	public bool IsJoined
	{
		get
		{
			if (!IsDisposed && !mPendingFailure)
			{
				return State == EYouMeTalkSessionState.Joined;
			}
			return false;
		}
	}

	public string FailureReason { get; private set; } = string.Empty;

	public static bool IsPlatformSupported
	{
		get
		{
			if (IntPtr.Size == 8)
			{
				if (Application.platform != RuntimePlatform.WindowsEditor)
				{
					return Application.platform == RuntimePlatform.WindowsPlayer;
				}
				return true;
			}
			return false;
		}
	}

	internal YouMeVoiceAPI Engine
	{
		get
		{
			if (IsDisposed || mPendingFailure)
			{
				return null;
			}
			return YouMeTalkRuntimeBridge.GetEngine(this);
		}
	}

	internal double CurrentTime => mClock();

	internal YouMeTalkVoiceSettings Settings => mSettings;

	internal Func<double> Clock => mClock;

	internal bool HasPendingFailure => mPendingFailure;

	public event Action StateChanged;

	internal event Action<YouMeEvent, YouMeErrorCode, string> AudioEvent;

	internal event Action<string, bool> MembersChanged;

	public YouMeTalkVoiceSession(string roomId, string userId, YouMeTalkVoiceSettings settings)
		: this(roomId, userId, settings, ReadClock)
	{
	}

	internal YouMeTalkVoiceSession(string roomId, string userId, YouMeTalkVoiceSettings settings, Func<double> clock)
	{
		RoomId = roomId;
		LocalPlayerId = userId;
		mSettings = settings;
		mClock = clock ?? throw new ArgumentNullException("clock");
	}

	public void Start()
	{
		if (State == EYouMeTalkSessionState.Created && !IsDisposed)
		{
			string error;
			if (string.IsNullOrWhiteSpace(RoomId) || string.IsNullOrWhiteSpace(LocalPlayerId))
			{
				Fail("YouMeTalk 缺少房间或用户身份。");
			}
			else if (mSettings == null)
			{
				Fail("YouMeTalk 应用配置尚未提供。");
			}
			else if (!mSettings.TryValidate(out error))
			{
				Fail(error);
			}
			else if (!IsPlatformSupported)
			{
				Fail("当前业务适配仅支持 Windows 64 位编辑器和客户端。");
			}
			else
			{
				YouMeTalkRuntimeBridge.Attach(this);
			}
		}
	}

	public void Update()
	{
		if (mPendingFailure && !IsDisposed)
		{
			Fail(FailureReason);
		}
		YouMeTalkRuntimeBridge.Update();
	}

	internal void RequestStop(string reason)
	{
		if (!IsDisposed && !mPendingFailure)
		{
			FailureReason = reason;
			mPendingFailure = true;
		}
	}

	public void Dispose()
	{
		if (!IsDisposed)
		{
			IsDisposed = true;
			if (State != EYouMeTalkSessionState.Failed)
			{
				State = EYouMeTalkSessionState.Disposed;
			}
			YouMeTalkRuntimeBridge.Release(this);
			NotifyStateChanged();
			StateChanged = null;
			AudioEvent = null;
			MembersChanged = null;
		}
	}

	internal void SetState(EYouMeTalkSessionState state)
	{
		if (!IsDisposed)
		{
			State = state;
			NotifyStateChanged();
		}
	}

	internal void DeliverAudioEvent(YouMeEvent eventType, YouMeErrorCode error, string parameter)
	{
		if (IsJoined)
		{
			AudioEvent?.Invoke(eventType, error, parameter);
		}
	}

	internal void DeliverMembers(string members, bool isUpdate)
	{
		if (IsJoined)
		{
			MembersChanged?.Invoke(members, isUpdate);
		}
	}

	internal void Fail(string reason)
	{
		if (!IsDisposed)
		{
			FailureReason = reason;
			State = EYouMeTalkSessionState.Failed;
			Debug.LogWarning(reason);
			Dispose();
		}
	}

	private void NotifyStateChanged()
	{
		Action action = StateChanged;
		if (action == null)
		{
			return;
		}
		Delegate[] invocationList = action.GetInvocationList();
		foreach (Delegate obj in invocationList)
		{
			try
			{
				((Action)obj)();
			}
			catch (Exception ex)
			{
				Debug.LogWarning("YouMeTalk 状态监听异常：" + ex.GetType().Name);
			}
		}
	}

	internal static void CheckResult(YouMeErrorCode result, string operation)
	{
		if (result != YouMeErrorCode.YOUME_SUCCESS)
		{
			throw new SdkCallException(operation, result);
		}
	}

	internal static string DescribeException(Exception exception)
	{
		if (!(exception is SdkCallException))
		{
			return exception.GetType().Name;
		}
		return exception.Message;
	}

	private static double ReadClock()
	{
		return Time.realtimeSinceStartupAsDouble;
	}
}
