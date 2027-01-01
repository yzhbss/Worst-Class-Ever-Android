using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void NativeUnityPcmCallbackDelegate(IntPtr unityPcmCallbackData);
}
