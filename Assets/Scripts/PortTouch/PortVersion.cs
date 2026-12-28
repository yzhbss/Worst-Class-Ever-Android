using System.IO;
using UnityEngine;

/// <summary>
/// Android 移植版构建版本隔离：
/// 原版场景里的 VersionIndex 为 130，历次移植构建一直沿用，导致旧 APK 能连进新版本房间、产生协议/资源不一致。
/// 这里在 GameRoot 启动时强制覆盖为独立版本号，每次发版必须递增，让原有 VersionMismatch 校验真正生效。
/// </summary>
public static class PortVersion
{
    // 每次发布新 APK 时 +1；必须大于官方场景里的 130，避免与官方版本撞号。
    public const int VersionIndex = 2026122808;
    public const string VersionTag = "1.2.0-A8";

    /// <summary>启动时清掉历史诊断日志目录（网络质量采样、房间规则追踪）。</summary>
    public static void CleanupDiagnosticLogs()
    {
        RemoveDir(Path.Combine(Application.persistentDataPath, "NetworkQuality"));
        RemoveDir(Path.Combine(Application.persistentDataPath, "RoomRuleTrace"));
    }

    private static void RemoveDir(string path)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
        catch { }
    }
}
