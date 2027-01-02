using UnityEngine;

/// <summary>
/// 屏幕左下角的诊断信息条（仅 Android 生效）：
/// 进入场景失败时把 SceneManager.LastError / DebugStage 以及最近一次错误日志直接显示在屏幕上，
/// 便于用户截图即可定位具体是哪个资源包/哪个 Job 出错，不必抓 logcat。
/// </summary>
public class PortSceneDiagnostics : MonoBehaviour
{
    private static string s_lastNonEmptyError;
    private static string s_lastLogError;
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
        Application.logMessageReceived += OnLog;
    }

    private void OnDestroy()
    {
        Application.logMessageReceived -= OnLog;
    }

    private static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (string.IsNullOrEmpty(condition)) return;
        s_lastLogError = condition;
        if (s_lastLogError.Length > 300) s_lastLogError = s_lastLogError.Substring(0, 300);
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
        string text = sb.ToString();

        float fs = Mathf.Max(14f, Screen.height / 60f);
        var style = new GUIStyle(GUI.skin.label);
        style.fontSize = Mathf.RoundToInt(fs);
        style.wordWrap = true;
        style.alignment = TextAnchor.LowerLeft;
        style.normal.textColor = new Color(1f, 0.85f, 0.3f);

        float w = Screen.width * 0.62f;
        float h = Mathf.Min(Screen.height * 0.5f, fs * 5.2f);
        Rect r = new Rect(Screen.width * 0.01f, Screen.height - h - Screen.height * 0.02f, w, h);

        Color old = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.65f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = old;
        GUI.Label(new Rect(r.x + 6, r.y + 4, r.width - 12, r.height - 8), text, style);
    }
}
