using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void NativeUnityAIAgentResultCallbackDelegate(IntPtr aiRoom, IntPtr aiName, YouMeAIAgentResultType type, ulong roundMs, bool isFinal, IntPtr result);
}
