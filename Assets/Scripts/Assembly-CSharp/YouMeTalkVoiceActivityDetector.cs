using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AOT;
using YouMe;

internal sealed class YouMeTalkVoiceActivityDetector : IDisposable
{
	private enum EFailure
	{
		None = 0,
		CallbackNotRegistered = 1,
		InvalidFormat = 2,
		NativeDetector = 3,
		MissingFrames = 4
	}

	private static readonly object mCaptureGate = new object();

	private static readonly NativeUnityPcmCallbackDelegate mNativeCallback = OnNativePcm;

	private static YouMeTalkVoiceActivityDetector mActiveDetector;

	private static bool mCallbackRegistered;

	private static readonly int mChannelsOffset = OffsetOf("channelNum");

	private static readonly int mRateOffset = OffsetOf("samplingRateHz");

	private static readonly int mDepthOffset = OffsetOf("bytesPerSample");

	private static readonly int mDataOffset = OffsetOf("data");

	private static readonly int mSizeOffset = OffsetOf("dataSizeInByte");

	private static readonly int mFlagOffset = OffsetOf("flag");

	private const int mSampleRate = 16000;

	private const int mSamplesPerFrame = 160;

	private const int mMaximumSamplesPerCallback = 1600;

	private const int mSpeechFramesToOpen = 3;

	private const double mSpeechHoldSeconds = 0.3;

	private const double mFreshFrameSeconds = 0.25;

	private const double mMissingFrameFailureSeconds = 2.0;

	private readonly short[] mPcm = new short[160];

	private readonly float[] mFrame = new float[160];

	private readonly Func<double> mClock;

	private NativeVoiceActivityDetector mDetector;

	private EFailure mFailure;

	private bool mEnabled;

	private bool mDisposed;

	private bool mHasFrame;

	private int mFrameSamples;

	private int mConsecutiveSpeechFrames;

	private double mEnabledAt;

	private double mLastFrameAt;

	private double mSpeakingUntil;

	private float mLocalLevel;

	private long mProcessedFrames;

	private int mInvalidChannels;

	private int mInvalidSampleRate;

	private int mInvalidSampleWidth;

	private int mInvalidBytes;

	private bool mInvalidDataMissing;

	private string mInvalidFormatReason;

	internal bool IsSpeaking
	{
		get
		{
			lock (mCaptureGate)
			{
				double num = mClock();
				CheckMissingFrames(num);
				return IsHealthy() && mHasFrame && num - mLastFrameAt <= 0.25 && mSpeakingUntil > num;
			}
		}
	}

	internal float LocalLevel
	{
		get
		{
			lock (mCaptureGate)
			{
				double num = mClock();
				CheckMissingFrames(num);
				return (IsHealthy() && mHasFrame && num - mLastFrameAt <= 0.25) ? mLocalLevel : 0f;
			}
		}
	}

	internal string FailureReason
	{
		get
		{
			lock (mCaptureGate)
			{
				CheckMissingFrames(mClock());
				return mFailure switch
				{
					EFailure.CallbackNotRegistered => "游密录音 PCM 回调尚未注册，说话状态检测不可用。", 
					EFailure.InvalidFormat => mInvalidFormatReason ?? (mInvalidFormatReason = "游密录音 PCM 格式不符合 16 kHz 单声道 PCM16" + $"（声道={mInvalidChannels}，采样率={mInvalidSampleRate}，采样宽度字段={mInvalidSampleWidth}，" + $"帧字节数={mInvalidBytes}，缓冲为空={mInvalidDataMissing}），说话状态检测不可用。"), 
					EFailure.NativeDetector => "独立人声检测器不可用，说话状态检测已停止。", 
					EFailure.MissingFrames => "未持续收到游密录音 PCM，说话状态检测已停止。", 
					_ => null, 
				};
			}
		}
	}

	internal long ProcessedFrames
	{
		get
		{
			lock (mCaptureGate)
			{
				return mProcessedFrames;
			}
		}
	}

	internal YouMeTalkVoiceActivityDetector(Func<double> clock = null)
	{
		mClock = clock ?? new Func<double>(ReadClock);
	}

	internal static YouMeErrorCode EnsureCallbackRegistered()
	{
		lock (mCaptureGate)
		{
			if (mCallbackRegistered)
			{
				return YouMeErrorCode.YOUME_SUCCESS;
			}
		}
		YouMeErrorCode youMeErrorCode = (YouMeErrorCode)YouMeVoiceNative.youme_setPcmCallbackEnable(mNativeCallback, 2, boutputtoSpeaker: true, 16000, 1);
		lock (mCaptureGate)
		{
			mCallbackRegistered = youMeErrorCode == YouMeErrorCode.YOUME_SUCCESS;
			return youMeErrorCode;
		}
	}

	internal static YouMeErrorCode UnregisterCallback()
	{
		bool flag;
		lock (mCaptureGate)
		{
			flag = mCallbackRegistered;
			mCallbackRegistered = false;
			if (mActiveDetector != null)
			{
				mActiveDetector.mEnabled = false;
				mActiveDetector.ClearSpeechState();
				mActiveDetector = null;
			}
		}
		if (!flag)
		{
			return YouMeErrorCode.YOUME_SUCCESS;
		}
		return (YouMeErrorCode)YouMeVoiceNative.youme_setPcmCallbackEnable(null, 0, boutputtoSpeaker: true, 16000, 1);
	}

	internal void SetEnabled(bool enabled)
	{
		lock (mCaptureGate)
		{
			if (mDisposed || mEnabled == enabled)
			{
				return;
			}
			mEnabled = false;
			if (mActiveDetector == this)
			{
				mActiveDetector = null;
			}
			ClearSpeechState();
			if (!enabled)
			{
				return;
			}
			if (!mCallbackRegistered)
			{
				mFailure = EFailure.CallbackNotRegistered;
				return;
			}
			if (mActiveDetector != null)
			{
				throw new InvalidOperationException("另一游密会话仍在接收录音 PCM。");
			}
			try
			{
				if (mDetector == null)
				{
					mDetector = new NativeVoiceActivityDetector();
				}
				else
				{
					mDetector.Reset();
				}
				mFailure = EFailure.None;
				mEnabledAt = mClock();
				mEnabled = true;
				mActiveDetector = this;
			}
			catch (Exception)
			{
				mFailure = EFailure.NativeDetector;
			}
		}
	}

	public void Dispose()
	{
		lock (mCaptureGate)
		{
			if (!mDisposed)
			{
				mDisposed = true;
				mEnabled = false;
				if (mActiveDetector == this)
				{
					mActiveDetector = null;
				}
				ClearSpeechState();
				mDetector?.Dispose();
				mDetector = null;
			}
		}
	}

	[MonoPInvokeCallback(typeof(NativeUnityPcmCallbackDelegate))]
	private static void OnNativePcm(IntPtr frame)
	{
		lock (mCaptureGate)
		{
			YouMeTalkVoiceActivityDetector youMeTalkVoiceActivityDetector = mActiveDetector;
			if (youMeTalkVoiceActivityDetector == null || !youMeTalkVoiceActivityDetector.IsHealthy())
			{
				return;
			}
			try
			{
				if (frame == IntPtr.Zero)
				{
					youMeTalkVoiceActivityDetector.RejectPcmFormat(IntPtr.Zero, 0, 0, 0, 0);
				}
				else if (Marshal.ReadInt32(frame, mFlagOffset) == 2)
				{
					youMeTalkVoiceActivityDetector.ProcessPcm(Marshal.ReadIntPtr(frame, mDataOffset), Marshal.ReadInt32(frame, mSizeOffset), Marshal.ReadInt32(frame, mChannelsOffset), Marshal.ReadInt32(frame, mRateOffset), Marshal.ReadInt32(frame, mDepthOffset));
				}
			}
			catch (Exception)
			{
				youMeTalkVoiceActivityDetector.Fail(EFailure.NativeDetector);
			}
		}
	}

	internal void ProcessPcm(IntPtr data, int bytes, int channels, int sampleRate, int bytesPerSample)
	{
		lock (mCaptureGate)
		{
			if (!IsHealthy())
			{
				return;
			}
			if (data == IntPtr.Zero || channels != 1 || sampleRate != 16000 || bytesPerSample != 2 || bytes <= 0 || bytes % 2 != 0 || bytes > 3200)
			{
				RejectPcmFormat(data, bytes, channels, sampleRate, bytesPerSample);
				return;
			}
			double num = mClock();
			if (mHasFrame && num - mLastFrameAt > 0.25)
			{
				ClearSpeechState();
			}
			mHasFrame = true;
			mLastFrameAt = num;
			try
			{
				int num2 = bytes / 2;
				int num3 = 0;
				while (num3 < num2)
				{
					int num4 = Math.Min(num2 - num3, 160 - mFrameSamples);
					Marshal.Copy(IntPtr.Add(data, num3 * 2), mPcm, 0, num4);
					for (int i = 0; i < num4; i++)
					{
						mFrame[mFrameSamples + i] = (float)mPcm[i] / 32768f;
					}
					mFrameSamples += num4;
					num3 += num4;
					if (mFrameSamples == 160)
					{
						ProcessCompleteFrame(num);
						mFrameSamples = 0;
					}
				}
			}
			catch (Exception)
			{
				Fail(EFailure.NativeDetector);
			}
		}
	}

	private void RejectPcmFormat(IntPtr data, int bytes, int channels, int sampleRate, int bytesPerSample)
	{
		mInvalidChannels = channels;
		mInvalidSampleRate = sampleRate;
		mInvalidSampleWidth = bytesPerSample;
		mInvalidBytes = bytes;
		mInvalidDataMissing = data == IntPtr.Zero;
		mInvalidFormatReason = null;
		Fail(EFailure.InvalidFormat);
	}

	private void ProcessCompleteFrame(double now)
	{
		bool flag = mDetector.Process(mFrame, 16000);
		mProcessedFrames++;
		double num = 0.0;
		for (int i = 0; i < mFrame.Length; i++)
		{
			num += (double)mFrame[i] * (double)mFrame[i];
		}
		double num2 = Math.Sqrt(num / (double)mFrame.Length);
		mLocalLevel = ((num2 < 0.002) ? 0f : ((float)Math.Min(1.0, Math.Sqrt(num2))));
		if (flag)
		{
			mConsecutiveSpeechFrames = Math.Min(mConsecutiveSpeechFrames + 1, 3);
			if (mConsecutiveSpeechFrames >= 3)
			{
				mSpeakingUntil = now + 0.3;
			}
		}
		else
		{
			mConsecutiveSpeechFrames = 0;
		}
	}

	private void CheckMissingFrames(double now)
	{
		if (IsHealthy() && now - (mHasFrame ? mLastFrameAt : mEnabledAt) >= 2.0)
		{
			Fail(EFailure.MissingFrames);
		}
	}

	private bool IsHealthy()
	{
		if (mEnabled && !mDisposed)
		{
			return mFailure == EFailure.None;
		}
		return false;
	}

	private void Fail(EFailure failure)
	{
		if (mFailure == EFailure.None)
		{
			mFailure = failure;
		}
		ClearSpeechState();
	}

	private void ClearSpeechState()
	{
		mFrameSamples = 0;
		mConsecutiveSpeechFrames = 0;
		mSpeakingUntil = 0.0;
		mHasFrame = false;
		mLocalLevel = 0f;
	}

	private static int OffsetOf(string field)
	{
		return Marshal.OffsetOf<UnityPcmCallbackData>(field).ToInt32();
	}

	private static double ReadClock()
	{
		return (double)Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
	}
}
