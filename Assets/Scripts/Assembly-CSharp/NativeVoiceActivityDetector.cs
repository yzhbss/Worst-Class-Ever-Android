using System;
using System.Runtime.InteropServices;

internal sealed class NativeVoiceActivityDetector : IDisposable
{
	private static class Native
	{
		private const string mLibrary = "AudioPluginDissonance";

		private const CallingConvention mConvention = CallingConvention.Cdecl;

		[DllImport("AudioPluginDissonance", CallingConvention = CallingConvention.Cdecl, EntryPoint = "Dissonance_CreatePreprocessor")]
		internal static extern IntPtr CreatePreprocessor(int noiseSuppression, int echoCancellation, bool delayAgnostic, bool extendedFilter, bool refinedFilter, int mobileEchoCancellation, bool comfortNoise);

		[DllImport("AudioPluginDissonance", CallingConvention = CallingConvention.Cdecl, EntryPoint = "Dissonance_DestroyPreprocessor")]
		internal static extern void DestroyPreprocessor(IntPtr handle);

		[DllImport("AudioPluginDissonance", CallingConvention = CallingConvention.Cdecl, EntryPoint = "Dissonance_ConfigureVadSensitivity")]
		internal static extern void ConfigureVadSensitivity(IntPtr handle, int sensitivity);

		[DllImport("AudioPluginDissonance", CallingConvention = CallingConvention.Cdecl, EntryPoint = "Dissonance_PreprocessCaptureFrame")]
		internal static extern int PreprocessCaptureFrame(IntPtr handle, int sampleRate, float[] input, float[] output, int streamDelay);

		[DllImport("AudioPluginDissonance", CallingConvention = CallingConvention.Cdecl, EntryPoint = "Dissonance_GetVadSpeechState")]
		internal static extern bool GetVadSpeechState(IntPtr handle);
	}

	private const int mSampleRate = 48000;

	private const int mFrameSamples = 480;

	private const int mNoiseSuppressionHigh = 2;

	private const int mEchoCancellationDisabled = -1;

	private const int mVadSensitivityMedium = 1;

	private readonly object mGate = new object();

	private readonly float[] mOutput = new float[480];

	private IntPtr mHandle;

	private bool mDisposed;

	internal NativeVoiceActivityDetector()
	{
		Reset();
	}

	internal bool Process(float[] samples)
	{
		return Process(samples, 48000);
	}

	internal bool Process(float[] samples, int sampleRate)
	{
		if (samples == null)
		{
			throw new ArgumentNullException("samples");
		}
		if (sampleRate != 16000 && sampleRate != 48000)
		{
			throw new ArgumentOutOfRangeException("sampleRate", "人声检测仅接收已验证的 16 kHz 或 48 kHz 输入。");
		}
		if (samples.Length != sampleRate / 100)
		{
			throw new ArgumentException("人声检测需要当前采样率下 10 ms 的单声道音频帧。", "samples");
		}
		lock (mGate)
		{
			ThrowIfDisposed();
			int num = Native.PreprocessCaptureFrame(mHandle, sampleRate, samples, mOutput, 0);
			if (num != 0)
			{
				throw new InvalidOperationException($"人声检测原生处理失败，错误码：{num}。");
			}
			return Native.GetVadSpeechState(mHandle);
		}
	}

	internal void Reset()
	{
		lock (mGate)
		{
			ThrowIfDisposed();
			IntPtr intPtr = Native.CreatePreprocessor(2, -1, delayAgnostic: false, extendedFilter: false, refinedFilter: false, -1, comfortNoise: false);
			if (intPtr == IntPtr.Zero)
			{
				throw new InvalidOperationException("人声检测原生处理器创建失败。");
			}
			try
			{
				Native.ConfigureVadSensitivity(intPtr, 1);
			}
			catch
			{
				Native.DestroyPreprocessor(intPtr);
				throw;
			}
			IntPtr intPtr2 = mHandle;
			mHandle = intPtr;
			Array.Clear(mOutput, 0, mOutput.Length);
			if (intPtr2 != IntPtr.Zero)
			{
				Native.DestroyPreprocessor(intPtr2);
			}
		}
	}

	public void Dispose()
	{
		lock (mGate)
		{
			if (!mDisposed)
			{
				mDisposed = true;
				IntPtr intPtr = mHandle;
				mHandle = IntPtr.Zero;
				if (intPtr != IntPtr.Zero)
				{
					Native.DestroyPreprocessor(intPtr);
				}
			}
		}
	}

	private void ThrowIfDisposed()
	{
		if (mDisposed)
		{
			throw new ObjectDisposedException("NativeVoiceActivityDetector");
		}
	}
}
