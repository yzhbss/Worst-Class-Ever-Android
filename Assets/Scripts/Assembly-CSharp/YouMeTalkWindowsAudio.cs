using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using YouMe;

internal static class YouMeTalkWindowsAudio
{
	internal readonly struct Device
	{
		public string Name { get; }

		public string Id { get; }

		internal Device(string name, string id)
		{
			Name = name;
			Id = id;
		}
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
	internal struct WaveInputCaps
	{
		public ushort Manufacturer;

		public ushort Product;

		public uint Version;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string Name;

		public uint Formats;

		public ushort Channels;

		public ushort Reserved;
	}

	internal static class Native
	{
		[DllImport("winmm.dll", EntryPoint = "waveInGetNumDevs", ExactSpelling = true)]
		internal static extern uint GetWaveInputCount();

		[DllImport("winmm.dll", EntryPoint = "waveInMessage", ExactSpelling = true)]
		internal static extern uint GetPreferredWaveInput(IntPtr device, uint message, out uint index, out uint flags);

		[DllImport("winmm.dll", EntryPoint = "waveInMessage", ExactSpelling = true)]
		internal static extern uint GetWaveInputInterfaceSize(IntPtr device, uint message, out uint size, UIntPtr unused);

		[DllImport("winmm.dll", EntryPoint = "waveInMessage", ExactSpelling = true)]
		internal static extern uint GetWaveInputInterface(IntPtr device, uint message, [Out] byte[] buffer, UIntPtr size);

		[DllImport("winmm.dll", EntryPoint = "waveInGetDevCapsW", ExactSpelling = true)]
		internal static extern uint GetWaveInputCaps(UIntPtr index, out WaveInputCaps caps, uint size);

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_getRecordDeviceCount", ExactSpelling = true)]
		internal static extern int GetRecordDeviceCount();

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_getRecordDeviceInfo", ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool GetRecordDeviceInfo(int index, [Out] byte[] name, [Out] byte[] uid);

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_getCurrentRecordDeviceInfo", ExactSpelling = true)]
		[return: MarshalAs(UnmanagedType.I1)]
		internal static extern bool GetCurrentRecordDeviceInfo([Out] byte[] uid);

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_setRecordDevice", ExactSpelling = true)]
		internal static extern int SetRecordDevice([In] byte[] uid);

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_setForceDisableAEC", ExactSpelling = true)]
		internal static extern int SetForceDisableAec([MarshalAs(UnmanagedType.I1)] bool disabled);

		[DllImport("youme_voice_engine", CallingConvention = CallingConvention.Cdecl, EntryPoint = "youme_setForceDisableAGC", ExactSpelling = true)]
		internal static extern int SetForceDisableAgc([MarshalAs(UnmanagedType.I1)] bool disabled);
	}

	private const int mDeviceBufferSize = 512;

	private const string mLibraryName = "youme_voice_engine";

	private static readonly Encoding mUtf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

	internal static bool IsSupported => IntPtr.Size == 8;

	internal static bool SupportsResetToDefault => IsSupported;

	internal static bool TryGetSystemDefaultDevice(out Device device, out string interfaceId)
	{
		EnsureSupported();
		device = default;
		interfaceId = null;
		if (Native.GetWaveInputCount() == 0)
		{
			interfaceId = string.Empty;
			return true;
		}
		if (Native.GetPreferredWaveInput(new IntPtr(-1), 8213u, out var index, out var flags) != 0)
		{
			return false;
		}
		if (index == uint.MaxValue)
		{
			interfaceId = string.Empty;
			return true;
		}
		if (index > int.MaxValue || Native.GetWaveInputCaps(new UIntPtr(index), out var caps, (uint)Marshal.SizeOf<WaveInputCaps>()) != 0)
		{
			return false;
		}
		byte[] array = new byte[512];
		byte[] array2 = new byte[512];
		if (!Native.GetRecordDeviceInfo((int)index, array, array2))
		{
			return false;
		}
		string text = DecodeBuffer(array);
		string text2 = DecodeBuffer(array2);
		if (string.IsNullOrEmpty(text) || !caps.Name.StartsWith(text, StringComparison.Ordinal) || !string.Equals(text2, index.ToString(CultureInfo.InvariantCulture) + "_" + text, StringComparison.Ordinal))
		{
			return false;
		}
		interfaceId = text2;
		IntPtr device2 = new IntPtr(index);
		if (Native.GetWaveInputInterfaceSize(device2, 2061u, out var size, UIntPtr.Zero) == 0 && size != 0 && size <= 65536 && size % 2 == 0)
		{
			byte[] array3 = new byte[size];
			if (Native.GetWaveInputInterface(device2, 2060u, array3, new UIntPtr(size)) == 0)
			{
				string text3 = Encoding.Unicode.GetString(array3).TrimEnd('\0');
				if (!string.IsNullOrEmpty(text3))
				{
					interfaceId = text3;
				}
			}
		}
		if (Native.GetPreferredWaveInput(new IntPtr(-1), 8213u, out var index2, out flags) != 0 || index2 != index)
		{
			return false;
		}
		device = new Device(text, text2);
		return true;
	}

	internal static void GetDevices(List<Device> devices)
	{
		if (devices == null)
		{
			throw new ArgumentNullException("devices");
		}
		EnsureSupported();
		devices.Clear();
		int recordDeviceCount = Native.GetRecordDeviceCount();
		if (recordDeviceCount < 0)
		{
			throw new InvalidOperationException("YouMeTalk 返回了无效的录音设备数量。");
		}
		if (recordDeviceCount == 0)
		{
			return;
		}
		byte[] array = new byte[512];
		byte[] array2 = new byte[512];
		for (int i = 0; i < recordDeviceCount; i++)
		{
			Array.Clear(array, 0, array.Length);
			Array.Clear(array2, 0, array2.Length);
			if (Native.GetRecordDeviceInfo(i, array, array2))
			{
				string text = DecodeBuffer(array2);
				if (!string.IsNullOrEmpty(text))
				{
					devices.Add(new Device(DecodeBuffer(array), text));
				}
			}
		}
	}

	internal static bool TryGetCurrentDevice(out string uid)
	{
		EnsureSupported();
		uid = string.Empty;
		byte[] array = new byte[512];
		if (!Native.GetCurrentRecordDeviceInfo(array))
		{
			return false;
		}
		uid = DecodeBuffer(array);
		return !string.IsNullOrEmpty(uid);
	}

	internal static void SelectDevice(string uid)
	{
		EnsureSupported();
		if (string.IsNullOrEmpty(uid))
		{
			throw new ArgumentException("请选择枚举得到的 YouMeTalk 设备标识。", "uid");
		}
		if (uid.IndexOf('\0') >= 0)
		{
			throw new ArgumentException("YouMeTalk 设备标识不能包含零字符。", "uid");
		}
		int byteCount = mUtf8.GetByteCount(uid);
		if (byteCount >= 512)
		{
			throw new ArgumentException("YouMeTalk 设备标识超过原生缓冲区长度。", "uid");
		}
		byte[] array = new byte[byteCount + 1];
		mUtf8.GetBytes(uid, 0, uid.Length, array, 0);
		EnsureSuccess(Native.SetRecordDevice(array), "选择录音设备");
	}

	internal static void ResetToDefault()
	{
		EnsureSupported();
		EnsureSuccess(Native.SetRecordDevice(new byte[1]), "恢复 SDK 默认录音设备策略");
	}

	internal static void SetEchoCancellationAutomatic(bool automatic)
	{
		EnsureSupported();
		YouMeTalkVoiceSession.CheckResult((YouMeErrorCode)Native.SetForceDisableAec(!automatic), "设置回声消除");
	}

	internal static void DisableAutomaticGain()
	{
		EnsureSupported();
		YouMeTalkVoiceSession.CheckResult((YouMeErrorCode)Native.SetForceDisableAgc(disabled: true), "关闭自动增益");
	}

	private static void EnsureSupported()
	{
		if (!IsSupported)
		{
			throw new PlatformNotSupportedException("YouMeTalk Windows 音频设备封装仅支持 Windows 64 位。");
		}
	}

	private static string DecodeBuffer(byte[] buffer)
	{
		int num = Array.IndexOf(buffer, (byte)0);
		if (num < 0)
		{
			throw new InvalidOperationException("YouMeTalk 设备信息缺少字符串终止符。");
		}
		return mUtf8.GetString(buffer, 0, num);
	}

	private static void EnsureSuccess(int errorCode, string operation)
	{
		if (errorCode != 0)
		{
			throw new InvalidOperationException($"YouMeTalk {operation}失败，错误码：{errorCode}。");
		}
	}
}
