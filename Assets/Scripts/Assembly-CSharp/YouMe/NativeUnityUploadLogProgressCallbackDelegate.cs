using System;
using System.Runtime.InteropServices;

namespace YouMe
{
	[UnmanagedFunctionPointer(CallingConvention.Cdecl)]
	internal delegate void NativeUnityUploadLogProgressCallbackDelegate(int progress, YouMeErrorCode err, IntPtr msg);
}
