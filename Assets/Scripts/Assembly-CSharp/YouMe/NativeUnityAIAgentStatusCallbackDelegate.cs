using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void NativeUnityAIAgentStatusCallbackDelegate(IntPtr aiRoom, IntPtr aiName, YouMeAIAgentStatus status, ulong roundMs, int code, IntPtr msg);
}
