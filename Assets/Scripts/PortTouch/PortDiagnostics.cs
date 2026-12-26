using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

/// <summary>
/// 可隐藏的运行时诊断叠层：默认不显示，点屏幕左上角切换显示。
/// 用于排查 Android 黑屏/UI 不显示问题，不影响正常画面。
/// </summary>
public class PortDiagnostics : MonoBehaviour
{
    private const int MaxLogs = 6;

    public static bool Visible;

    private readonly List<string> _logs = new List<string>();
    private string _text = "";
    private float _next;
    private GUIStyle _style;
    private float _logCooldown;

    public static void EnsureCreated()
    {
        if (UnityEngine.Object.FindObjectOfType<PortDiagnostics>() != null) return;
        var go = new GameObject("PortDiagnostics");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<PortDiagnostics>();
    }

    public static void Toggle()
    {
        Visible = !Visible;
    }

    private void OnEnable()
    {
        Application.logMessageReceived += HandleLog;
    }

    private void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;
    }

    private void HandleLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert && type != LogType.Warning) return;
        if (string.IsNullOrEmpty(condition)) return;
        if (condition.Contains("[Port] 解压")) return;
        string line = condition.Replace("\r", " ").Replace("\n", " ");
        if (type == LogType.Warning && line.Length > 160) line = line.Substring(0, 160);
        if (line.Length > 240) line = line.Substring(0, 240);
        if (_logs.Count > 0 && _logs[_logs.Count - 1] == line) return;
        _logs.Add((type == LogType.Warning ? "W " : "E ") + line);
        while (_logs.Count > MaxLogs) _logs.RemoveAt(0);
        if (type != LogType.Warning && Time.unscaledTime - _logCooldown > 1f)
        {
            _logCooldown = Time.unscaledTime;
            Debug.Log("[Port] 运行时错误: " + line);
        }
    }

    private bool _touchDownInCorner;

    // 帧卡顿探针：只记录明显卡顿（>150ms），供定位 GC / 加载尖峰
    private float _prevRealtime;
    private int _gc0, _gc1, _gc2;
    private float _jankNextLog;

    private void MonitorJank()
    {
        float now = Time.realtimeSinceStartup;
        if (_prevRealtime <= 0f)
        {
            _prevRealtime = now;
            _gc0 = GC.CollectionCount(0);
            _gc1 = GC.CollectionCount(1);
            _gc2 = GC.CollectionCount(2);
            return;
        }
        float dt = now - _prevRealtime;
        _prevRealtime = now;
        int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
        int d0 = g0 - _gc0, d1 = g1 - _gc1, d2 = g2 - _gc2;
        _gc0 = g0; _gc1 = g1; _gc2 = g2;
        if (dt >= 0.15f && dt < 3f && Time.frameCount > 300 && now >= _jankNextLog)
        {
            _jankNextLog = now + 0.8f;
            Debug.Log("[Port] 帧卡顿 dt=" + dt.ToString("0.00", CultureInfo.InvariantCulture)
                + "s frame=" + Time.frameCount
                + " gc+" + d0 + "/" + d1 + "/" + d2
                + " scene=" + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
        }
    }

    private void Update()
    {
        MonitorJank();

        // 左上角（x 前 12%、y 顶部 12%）点一下切换
        float w = Screen.width, h = Screen.height;
        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                bool inCorner = t.position.x < w * 0.12f && t.position.y > h * 0.88f;
                if (t.phase == TouchPhase.Began && inCorner) _touchDownInCorner = true;
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    if (_touchDownInCorner && inCorner) Toggle();
                    _touchDownInCorner = false;
                }
            }
        }
        else if (Input.GetMouseButtonDown(0))
        {
            Vector3 m = Input.mousePosition;
            if (m.x < w * 0.12f && m.y > h * 0.88f) Toggle();
        }

        if (!Visible) return;
        if (Time.unscaledTime < _next) return;
        _next = Time.unscaledTime + 0.5f;
        try { _text = BuildText(); }
        catch (Exception e) { _text = "diag error: " + e.Message; }
    }

    private string BuildText()
    {
        var sb = new StringBuilder();
        sb.Append("API=").Append(SystemInfo.graphicsDeviceType)
          .Append(" GPU=").Append(SystemInfo.graphicsDeviceName)
          .Append(" GL=").Append(SystemInfo.graphicsDeviceVersion)
          .Append(" Dev=").Append(SystemInfo.deviceModel)
          .Append(" Mem=").Append(SystemInfo.systemMemorySize).Append("MB");

        string pipe = "?";
        try
        {
            var rp = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
            pipe = rp != null ? rp.name + "(" + rp.GetType().Name + ")" : "Builtin";
        }
        catch { }
        sb.Append("\nRP=").Append(pipe)
          .Append(" Res=").Append(Screen.width).Append("x").Append(Screen.height)
          .Append(" Dpi=").Append(Screen.dpi)
          .Append(" Ori=").Append(Screen.orientation)
          .Append(" FPS=").Append((1f / Mathf.Max(0.0001f, Time.unscaledDeltaTime)).ToString("F0"));

        UnityEngine.SceneManagement.Scene sc = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        sb.Append("\nScene=").Append(sc.name).Append(" roots=").Append(sc.rootCount)
          .Append(" loaded=").Append(UnityEngine.SceneManagement.SceneManager.sceneCount)
          .Append(" Init=").Append(GameRoot.DebugInitStage);
        if (!string.IsNullOrEmpty(GameRoot.DebugInitError)) sb.Append(" InitErr=").Append(GameRoot.DebugInitError);
        if (!string.IsNullOrEmpty(SceneManager.DebugStage)) sb.Append(" Stage=").Append(SceneManager.DebugStage);
        if (!string.IsNullOrEmpty(SceneManager.LastError)) sb.Append(" ScnErr=").Append(SceneManager.LastError);

        // Cameras
        Camera[] cams = null;
        try { cams = FindObjectsOfType<Camera>(true); } catch { cams = Camera.allCameras; }
        sb.Append("\nCams=").Append(cams != null ? cams.Length : 0);
        if (cams != null)
        {
            int shown = 0;
            for (int i = 0; i < cams.Length && shown < 4; i++)
            {
                Camera c = cams[i];
                if (c == null) continue;
                sb.Append(" [").Append(c.name)
                  .Append(" en=").Append(c.enabled ? 1 : 0)
                  .Append(" act=").Append(c.gameObject.activeInHierarchy ? 1 : 0)
                  .Append(" dep=").Append(c.depth.ToString("F0"))
                  .Append(" clr=").Append(c.clearFlags)
                  .Append(" bg=").Append(ColorUtility.ToHtmlStringRGB(c.backgroundColor))
                  .Append(" mask=").Append(c.cullingMask.ToString("X"))
                  .Append(" pos=").Append(c.transform.position.ToString("F0"))
                  .Append(" rt=").Append(c.targetTexture != null ? "Y" : "N")
                  .Append("]");
                shown++;
            }
        }

        // Canvases
        try
        {
            Canvas[] canvases = FindObjectsOfType<Canvas>(true);
            sb.Append("\nCanvas=").Append(canvases != null ? canvases.Length : 0);
            if (canvases != null)
            {
                for (int i = 0; i < canvases.Length && i < 6; i++)
                {
                    Canvas cv = canvases[i];
                    if (cv == null) continue;
                    sb.Append(" [").Append(cv.name)
                      .Append(" ").Append(cv.renderMode)
                      .Append(" en=").Append(cv.enabled ? 1 : 0)
                      .Append(" act=").Append(cv.gameObject.activeInHierarchy ? 1 : 0)
                      .Append(" ord=").Append(cv.sortingOrder)
                      .Append(" cam=").Append(cv.worldCamera != null ? cv.worldCamera.name : "-")
                      .Append("]");
                }
            }
        }
        catch (Exception e) { sb.Append("\nCanvas=ERR ").Append(e.Message); }

        // UI windows
        try
        {
            var instField = typeof(SingletonT<UIManager>).GetField("_instance",
                BindingFlags.Static | BindingFlags.NonPublic);
            object ui = instField != null ? instField.GetValue(null) : null;
            if (ui == null) sb.Append("\nUI=<none>");
            else
            {
                var listField = typeof(UIManager).GetField("m_ShowUIList",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                IList list = listField != null ? listField.GetValue(ui) as IList : null;
                sb.Append("\nUI=");
                if (list == null) sb.Append("<null list>");
                else if (list.Count == 0) sb.Append("<empty>");
                else
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        object win = list[i];
                        if (win == null) { sb.Append("null,"); continue; }
                        object wt = null;
                        try
                        {
                            var p = win.GetType().GetProperty("m_WindowType",
                                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                            if (p != null) wt = p.GetValue(win);
                            else
                            {
                                var f = win.GetType().GetField("m_WindowType",
                                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                                if (f != null) wt = f.GetValue(win);
                            }
                        }
                        catch { }
                        sb.Append(wt != null ? wt.ToString() : win.GetType().Name).Append(",");
                    }
                }
            }
        }
        catch (Exception e) { sb.Append("\nUI=ERR ").Append(e.Message); }

        // Renderers / shaders
        try
        {
            Renderer[] rs = FindObjectsOfType<Renderer>(true);
            int active = 0, badShader = 0;
            string sample = "";
            for (int i = 0; i < rs.Length; i++)
            {
                Renderer r = rs[i];
                if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                active++;
                Material m = r.sharedMaterial;
                if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader")
                {
                    badShader++;
                    if (badShader <= 2 && m != null) sample += m.name + ",";
                }
            }
            sb.Append("\nRenderers=").Append(rs.Length).Append(" active=").Append(active).Append(" badShader=").Append(badShader);
            if (!string.IsNullOrEmpty(sample)) sb.Append(" badMat=").Append(sample);
        }
        catch (Exception e) { sb.Append("\nRenderers=ERR ").Append(e.Message); }

        sb.Append("\n--- logs ---");
        if (_logs.Count == 0) sb.Append("\n(no errors)");
        for (int i = 0; i < _logs.Count; i++) sb.Append("\n").Append(_logs[i]);
        return sb.ToString();
    }

    private void OnGUI()
    {
        if (!Visible || string.IsNullOrEmpty(_text)) return;
        if (_style == null)
        {
            _style = new GUIStyle(GUI.skin.label);
            _style.wordWrap = true;
            _style.richText = false;
        }
        _style.fontSize = Mathf.Max(11, Mathf.RoundToInt(Screen.height / 62f));
        _style.normal.textColor = Color.white;
        float w = Screen.width * 0.96f;
        float h = Screen.height * 0.62f;
        GUI.color = new Color(0f, 0f, 0f, 0.78f);
        GUI.DrawTexture(new Rect(0f, 0f, w, h), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(8f, 6f, w - 16f, h - 12f), _text, _style);
    }
}
