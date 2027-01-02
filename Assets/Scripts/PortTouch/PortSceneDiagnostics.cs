using System;
using System.IO;
using UnityEngine;

/// <summary>
/// 屏幕左下角的诊断信息条（仅 Android 生效）：
/// 进入场景失败时把 SceneManager.LastError / DebugStage、最近一次错误日志及异常堆栈
/// 直接显示在屏幕上，并追加写入 persistentDataPath/PortError.log，
/// 便于用户截图即可定位具体是哪个 Job / 哪行代码出错，不必抓 logcat。
/// </summary>
public class PortSceneDiagnostics : MonoBehaviour
{
    private static string s_lastNonEmptyError;
    private static string s_lastLogError;
    private static string s_firstExceptionTrace;
    private static string s_logPath;
    private static bool s_created;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoCreate()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        if (s_created) return;
        s_created = true;
        var go = new GameObject("PortSceneDiagnostics");
        DontDestroyOnLoad(go);
        go.AddComponent<PortSceneDiagnostics>();
    }

    private void Awake()
    {
        s_logPath = Path.Combine(Application.persistentDataPath, "PortError.log");
        try
        {
            if (File.Exists(s_logPath) && new FileInfo(s_logPath).Length > 512 * 1024) File.Delete(s_logPath);
        }
        catch { }
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    private static string Trim(string s, int max)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Length > max ? s.Substring(0, max) : s;
    }

    private static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (string.IsNullOrEmpty(condition)) return;
        s_lastLogError = Trim(condition.Replace('\r', ' ').Replace('\n', ' '), 260);
        if (string.IsNullOrEmpty(s_firstExceptionTrace)
            && (type == LogType.Exception || condition.IndexOf("Exception", StringComparison.OrdinalIgnoreCase) >= 0
                || condition.IndexOf("场景加载失败", StringComparison.Ordinal) >= 0)
            && !string.IsNullOrEmpty(stackTrace))
        {
            s_firstExceptionTrace = Trim(stackTrace, 2400);
        }
        try
        {
            if (!string.IsNullOrEmpty(s_logPath))
            {
                File.AppendAllText(s_logPath, DateTime.Now.ToString("HH:mm:ss") + " [" + type + "] "
                    + condition + "\n" + stackTrace + "\n---\n");
            }
        }
        catch { }
    }

    private void Update()
    {
        string err = null;
        try { err = SceneManager.LastError; } catch { }
        if (!string.IsNullOrEmpty(err)) s_lastNonEmptyError = err;
    }

    private void OnGUI()
    {
        string lastErr = s_lastNonEmptyError;
        string stage = "";
        try { stage = SceneManager.DebugStage; } catch { }
        string logErr = s_lastLogError;

        bool hasErr = !string.IsNullOrEmpty(lastErr);
        bool hasLog = !string.IsNullOrEmpty(logErr);
        if (!hasErr && !hasLog) return;

        var sb = new System.Text.StringBuilder();
        if (hasErr) sb.Append("场景失败: ").Append(lastErr);
        if (!string.IsNullOrEmpty(stage)) sb.Append('\n').Append("阶段: ").Append(stage);
        if (hasLog) sb.Append('\n').Append("日志: ").Append(logErr);
        if (!string.IsNullOrEmpty(s_firstExceptionTrace))
        {
            sb.Append('\n').Append("堆栈:");
            string[] lines = s_firstExceptionTrace.Split('\n');
            int shown = 0;
            for (int i = 0; i < lines.Length && shown < 7; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0) continue;
                sb.Append('\n').Append(Trim(line, 150));
                shown++;
            }
        }
        string text = sb.ToString();

        float fs = Mathf.Max(12f, Screen.height / 78f);
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(fs);
        style.wordWrap = true;
        style.alignment = TextAnchor.LowerLeft;
        style.normal.textColor = new Color(1f, 0.85f, 0.3f);

        float w = Screen.width * 0.94f;
        float h = Mathf.Min(Screen.height * 0.62f, fs * 15f);
        Rect r = new Rect(Screen.width * 0.01f, Screen.height - h - Screen.height * 0.01f, w, h);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.72f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(r.x + 6, r.y + 4, r.width - 12, r.height - 8), text, style);
    }
}
