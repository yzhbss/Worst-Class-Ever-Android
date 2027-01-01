using System;
using System.Runtime.InteropServices;

internal static class YouMeTalkCpuCompatibility
{
	private static readonly string mFailureReason = Probe(HasBmi2);

	internal static bool TryValidate(out string reason)
	{
		reason = mFailureReason;
		return reason == null;
	}

	internal static string Probe(Func<int> probe)
	{
		try
		{
			return (probe() == 1) ? null : "当前 CPU 不支持游密语音所需的 BMI2 指令集，已停用游密语音，游戏可继续运行。";
		}
		catch (Exception ex)
		{
			return "无法确认游密语音的 CPU 兼容性，已停用游密语音，游戏可继续运行。检测错误：" + ex.GetType().Name;
		}
	}

	[DllImport("VoiceCpuGuard", CallingConvention = CallingConvention.Cdecl, EntryPoint = "VoiceCpuGuard_HasBmi2", ExactSpelling = true)]
	private static extern int HasBmi2();
}
