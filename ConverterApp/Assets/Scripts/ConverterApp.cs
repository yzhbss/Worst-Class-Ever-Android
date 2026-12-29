using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// DLL 模组转换器（Android 独立应用）：在手机上选择电脑版模组 .zip / 文件夹，
/// 静态分析 Harmony DLL 并生成可直接导入《Worst Class Ever》安卓移植版的 *_android.zip。
/// </summary>
public class ConverterApp : MonoBehaviour
{
    private const string AppVersion = "1.3.0";

    private Font _font;
    private Text _statusText;
    private Text _reportText;
    private RectTransform _listContent;
    private Button _btnScan, _btnAnalyze, _btnExport;

    private readonly List<string> _candidates = new List<string>();
    private string _selected = "";
    private PortDllConverterCore.ConversionResult _result;
    private volatile bool _busy;

    // 后台线程完成后在主线程刷新的结果
    private volatile bool _jobDone;
    private string _jobKind = "";
    private PortDllConverterCore.ConversionResult _jobResult;
    private string _jobMessage = "";
    private string _jobError = "";

    private void Awake()
    {
        _font = LoadFont();
        BuildUi();
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.ExternalStorageWrite))
                UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.ExternalStorageWrite);
        }
        catch { }
#endif
        SetStatus("就绪 · 把电脑版模组 .zip 放进手机 Download，然后点「扫描模组」");
        Scan();
    }

    private void Update()
    {
        if (!_jobDone) return;
        _jobDone = false;
        _busy = false;
        SetButtons(true);

        if (!string.IsNullOrEmpty(_jobError))
        {
            SetStatus("失败：" + _jobError, true);
            return;
        }
        if (_jobKind == "analyze")
        {
            _result = _jobResult;
            if (_result != null)
            {
                if (!string.IsNullOrEmpty(_result.Error)) SetStatus("分析出错：" + _result.Error, true);
                else SetStatus("分析完成：" + _result.Summary);
                _reportText.text = _result.ReportText;
            }
        }
        else if (_jobKind == "export")
        {
            _result = _jobResult;
            SetStatus(_jobMessage);
            if (_result != null) _reportText.text = _result.ReportText + "\n\n已输出：" + _jobMessage;
        }
    }

    // ================================================================ UI

    private void BuildUi()
    {
        GameObject camObj = new GameObject("Camera");
        Camera cam = camObj.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = new Color(0.045f, 0.06f, 0.09f, 1f);
        cam.orthographic = true;
        cam.orthographicSize = 5f;
        camObj.AddComponent<AudioListener>();

        GameObject esObj = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
        esObj.transform.SetParent(transform, false);

        GameObject canvasObj = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(720f, 1280f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        RectTransform root = canvasObj.GetComponent<RectTransform>();

        Image bg = MakeImage(root, "Bg", 0f, 0f, 1f, 1f, null, new Color(0.05f, 0.07f, 0.10f, 1f));
        bg.raycastTarget = false;

        // 顶栏
        RectTransform header = Anchored(root, "Header", 0f, 0.94f, 1f, 1f, new Vector2(0f, 0f), new Vector2(0f, 0f));
        MakeImage(header, "HeaderBg", 0f, 0f, 1f, 1f, Rounded("header", new Color(0.09f, 0.13f, 0.19f, 1f), new Color(0.20f, 0.42f, 0.52f, 1f)), Color.white);
        MakeText(header, "Title", 24f, 8f, 672f, 64f, "DLL 模组转换器  v" + AppVersion, 30, new Color(0.72f, 0.95f, 0.98f, 1f), TextAnchor.MiddleLeft, true);

        // 状态条
        RectTransform statusBar = Anchored(root, "StatusBar", 0f, 0.875f, 1f, 0.94f, Vector2.zero, Vector2.zero);
        MakeImage(statusBar, "StatusBg", 0f, 0f, 1f, 1f, Rounded("status", new Color(0.08f, 0.11f, 0.16f, 1f), new Color(0.16f, 0.24f, 0.32f, 0.9f)), Color.white);
        _statusText = MakeText(statusBar, "Status", 20f, 6f, 680f, 62f, "", 20, new Color(0.96f, 0.88f, 0.62f, 1f), TextAnchor.MiddleLeft, false, true);

        // 候选模组列表（上半区）
        RectTransform listPanel = Anchored(root, "ListPanel", 0f, 0.46f, 1f, 0.865f, Vector2.zero, Vector2.zero);
        MakeImage(listPanel, "ListBg", 0f, 0f, 1f, 1f, Rounded("card", new Color(0.075f, 0.10f, 0.145f, 1f), new Color(0.18f, 0.28f, 0.36f, 1f)), Color.white);
        MakeText(listPanel, "ListTitle", 24f, 10f, 400f, 36f, "模组列表（点选并分析）", 22, new Color(0.66f, 0.88f, 0.98f, 1f), TextAnchor.MiddleLeft, true);
        MakeScroll(listPanel, "ListScroll", 14f, 54f, 692f, 290f, out _listContent);

        // 转换报告（下半区）
        RectTransform reportPanel = Anchored(root, "ReportPanel", 0f, 0.14f, 1f, 0.45f, Vector2.zero, Vector2.zero);
        MakeImage(reportPanel, "ReportBg", 0f, 0f, 1f, 1f, Rounded("card2", new Color(0.075f, 0.10f, 0.145f, 1f), new Color(0.18f, 0.28f, 0.36f, 1f)), Color.white);
        MakeText(reportPanel, "ReportTitle", 24f, 10f, 400f, 36f, "转换报告预览", 22, new Color(0.66f, 0.88f, 0.98f, 1f), TextAnchor.MiddleLeft, true);
        RectTransform reportScroll;
        MakeScroll(reportPanel, "ReportScroll", 14f, 54f, 692f, 320f, out reportScroll);
        _reportText = MakeText(reportScroll, "ReportText", 8f, 4f, 676f, 1200f, "尚未选择模组。\n\n把电脑版模组 .zip 或文件夹放进手机 Download，点「扫描模组」后选择。", 18,
            new Color(0.88f, 0.92f, 0.96f, 1f), TextAnchor.UpperLeft, false, true);
        _reportText.verticalOverflow = VerticalWrapMode.Overflow;

        // 底部按钮
        RectTransform footer = Anchored(root, "Footer", 0f, 0f, 1f, 0.13f, Vector2.zero, Vector2.zero);
        _btnScan = MakeButton(footer, "BtnScan", 18f, 24f, 220f, 76f, "扫描模组", () => Scan(), false, false, 24);
        _btnAnalyze = MakeButton(footer, "BtnAnalyze", 250f, 24f, 220f, 76f, "分析预览", () => AnalyzeSelected(), false, false, 24);
        _btnExport = MakeButton(footer, "BtnExport", 482f, 24f, 220f, 76f, "生成安卓包", () => ExportSelected(), true, false, 24);
        MakeText(footer, "Hint", 18f, 106f, 684f, 44f, "生成 *_android.zip 后，在游戏内模组工具箱 → 导入，勾选并重启游戏生效", 16,
            new Color(0.62f, 0.70f, 0.78f, 1f), TextAnchor.MiddleCenter, false, true);
    }

    private static RectTransform Anchored(Transform parent, string name, float xmin, float ymin, float xmax, float ymax, Vector2 offsetMin, Vector2 offsetMax)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(xmin, ymin);
        rt.anchorMax = new Vector2(xmax, ymax);
        rt.offsetMin = offsetMin;
        rt.offsetMax = offsetMax;
        return rt;
    }

    private void MakeScroll(Transform parent, string name, float x, float y, float w, float h, out RectTransform content)
    {
        GameObject vp = new GameObject(name + "Viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
        vp.transform.SetParent(parent, false);
        RectTransform vprt = vp.GetComponent<RectTransform>();
        vprt.anchorMin = new Vector2(0f, 1f); vprt.anchorMax = new Vector2(0f, 1f); vprt.pivot = new Vector2(0f, 1f);
        vprt.anchoredPosition = new Vector2(x, -y); vprt.sizeDelta = new Vector2(w, h);
        vp.GetComponent<Image>().color = new Color(0.03f, 0.045f, 0.07f, 0.85f);
        vp.GetComponent<Mask>().showMaskGraphic = false;

        GameObject contentGo = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
        contentGo.transform.SetParent(vp.transform, false);
        content = contentGo.GetComponent<RectTransform>();
        content.anchorMin = new Vector2(0f, 1f); content.anchorMax = new Vector2(1f, 1f); content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero; content.sizeDelta = new Vector2(0f, 0f);
        var layout = contentGo.GetComponent<VerticalLayoutGroup>();
        layout.spacing = 8f; layout.padding = new RectOffset(8, 8, 8, 8);
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
        var fitter = contentGo.GetComponent<ContentSizeFitter>();
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject scrollGo = new GameObject(name, typeof(RectTransform), typeof(ScrollRect));
        scrollGo.transform.SetParent(parent, false);
        RectTransform sr = scrollGo.GetComponent<RectTransform>();
        sr.anchorMin = new Vector2(0f, 1f); sr.anchorMax = new Vector2(0f, 1f); sr.pivot = new Vector2(0f, 1f);
        sr.anchoredPosition = new Vector2(x, -y); sr.sizeDelta = new Vector2(w, h);
        var scroll = scrollGo.GetComponent<ScrollRect>();
        scroll.viewport = vprt;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
    }

    private Image MakeImage(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.type = (sprite != null && sprite.border.magnitude > 0.01f) ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private Text MakeText(Transform parent, string name, float x, float y, float w, float h, string content,
        int size, Color color, TextAnchor align, bool bold, bool wrap = false)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
        var txt = go.GetComponent<Text>();
        txt.font = _font;
        txt.fontSize = size;
        txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        txt.text = content ?? "";
        txt.color = color;
        txt.alignment = align;
        txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.raycastTarget = false;
        return txt;
    }

    private Button MakeButton(Transform parent, string name, float x, float y, float w, float h,
        string label, UnityEngine.Events.UnityAction onClick, bool active, bool danger, int size)
    {
        Color fill = active ? new Color(0.10f, 0.34f, 0.38f, 1f)
            : (danger ? new Color(0.36f, 0.12f, 0.14f, 1f) : new Color(0.12f, 0.19f, 0.27f, 1f));
        Color border = active ? new Color(0.30f, 0.88f, 0.82f, 1f)
            : (danger ? new Color(0.92f, 0.38f, 0.38f, 1f) : new Color(0.32f, 0.52f, 0.66f, 1f));
        Image img = MakeImage(parent, name, x, y, w, h, Rounded(name, fill, border), Color.white);
        img.raycastTarget = true;
        var btn = img.GetComponent<Button>();
        btn.targetGraphic = img;
        btn.onClick.AddListener(onClick);
        MakeText(img.transform, "Label", 4f, 2f, w - 8f, h - 4f, label, size, Color.white, TextAnchor.MiddleCenter, true);
        return btn;
    }

    private static readonly Dictionary<string, Sprite> s_Sprites = new Dictionary<string, Sprite>();

    private static Sprite Rounded(string key, Color fill, Color border)
    {
        Sprite cached;
        if (s_Sprites.TryGetValue(key, out cached) && cached != null) return cached;
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var pixels = new Color[size * size];
        float r = 12f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - x, 0f, x - (size - 1 - r));
                float dy = Mathf.Max(r - y, 0f, y - (size - 1 - r));
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                pixels[y * size + x] = d > r + 0.5f ? new Color(0, 0, 0, 0) : (d > r - 3f ? border : fill);
            }
        }
        tex.SetPixels(pixels); tex.Apply(false, false);
        var sp = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(14f, 14f, 14f, 14f));
        s_Sprites[key] = sp;
        return sp;
    }

    private static Font LoadFont()
    {
        string[] prefer = { "Noto Sans CJK SC", "NotoSansCJK-Regular", "Noto Sans SC",
                            "Source Han Sans CN", "Droid Sans Fallback", "sans-serif" };
        try
        {
            string[] installed = Font.GetOSInstalledFontNames();
            if (installed != null)
            {
                for (int i = 0; i < prefer.Length; i++)
                {
                    for (int j = 0; j < installed.Length; j++)
                    {
                        if (string.Equals(installed[j], prefer[i], StringComparison.OrdinalIgnoreCase))
                            return Font.CreateDynamicFontFromOSFont(installed[j], 32);
                    }
                }
                if (installed.Length > 0) return Font.CreateDynamicFontFromOSFont("sans-serif", 32);
            }
        }
        catch { }
        Font packed = Resources.Load<Font>("Fonts/CJK");
        if (packed != null) return packed;
        return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
    }

    private void SetStatus(string text, bool error = false)
    {
        if (_statusText != null)
        {
            _statusText.text = text;
            _statusText.color = error ? new Color(1f, 0.52f, 0.48f, 1f) : new Color(0.96f, 0.88f, 0.62f, 1f);
        }
    }

    private void SetButtons(bool enabled)
    {
        if (_btnScan != null) _btnScan.interactable = enabled;
        if (_btnAnalyze != null) _btnAnalyze.interactable = enabled && !string.IsNullOrEmpty(_selected);
        if (_btnExport != null) _btnExport.interactable = enabled && !string.IsNullOrEmpty(_selected);
    }

    // ================================================================ 业务逻辑

    private static string DownloadDir()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (var env = new AndroidJavaClass("android.os.Environment"))
            {
                string dir = env.CallStatic<AndroidJavaObject>("getExternalStoragePublicDirectory", env.GetStatic<string>("DIRECTORY_DOWNLOADS"))?.Call<string>("getAbsolutePath");
                if (!string.IsNullOrEmpty(dir)) return dir;
            }
        }
        catch { }
        return "/storage/emulated/0/Download";
#else
        return Path.Combine(Application.persistentDataPath, "Download");
#endif
    }

    private static string[] ScanRoots()
    {
        string dl = DownloadDir();
        return new[]
        {
            dl,
            "/sdcard/Download",
            "/storage/emulated/0/Download",
            Application.persistentDataPath
        };
    }

    public void Scan()
    {
        _candidates.Clear();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        try
        {
            foreach (string root in ScanRoots())
            {
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root) || !seen.Add(Path.GetFullPath(root))) continue;
                string[] zips = Directory.GetFiles(root, "*.zip");
                Array.Sort(zips, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < zips.Length && _candidates.Count < 40; i++)
                {
                    if (seen.Add(zips[i])) _candidates.Add(zips[i]);
                }
                string[] dirs = Directory.GetDirectories(root);
                Array.Sort(dirs, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < dirs.Length && _candidates.Count < 40; i++)
                {
                    if (File.Exists(Path.Combine(dirs[i], "mod.json")) && seen.Add(dirs[i]))
                        _candidates.Add(dirs[i]);
                }
            }
        }
        catch (Exception e) { SetStatus("扫描部分目录失败：" + e.Message, true); }

        RebuildList();
        if (_candidates.Count == 0)
            SetStatus("没有找到模组：把电脑版模组 .zip 放进手机 Download 后点「扫描模组」");
        else
            SetStatus("找到 " + _candidates.Count + " 个候选，点选一个开始分析");
    }

    private void RebuildList()
    {
        if (_listContent == null) return;
        for (int i = _listContent.childCount - 1; i >= 0; i--)
            Destroy(_listContent.GetChild(i).gameObject);

        for (int i = 0; i < _candidates.Count; i++)
        {
            string path = _candidates[i];
            string label = Path.GetFileName(path);
            if (label.Length > 38) label = label.Substring(0, 35) + "...";
            if (path == _selected) label = "[已选] " + label;
            else if (path.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) label = "[ZIP] " + label;
            else label = "[目录] " + label;

            var go = new GameObject("Item" + i, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(_listContent, false);
            go.GetComponent<LayoutElement>().preferredHeight = 62f;
            var img = go.GetComponent<Image>();
            img.sprite = Rounded("item" + (path == _selected ? "_sel" : "_norm"),
                path == _selected ? new Color(0.10f, 0.32f, 0.36f, 1f) : new Color(0.10f, 0.15f, 0.22f, 1f),
                path == _selected ? new Color(0.30f, 0.90f, 0.84f, 1f) : new Color(0.20f, 0.32f, 0.42f, 1f));
            img.type = Image.Type.Sliced;
            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            string captured = path;
            btn.onClick.AddListener(() => SelectCandidate(captured));
            MakeText(go.transform, "Label", 16f, 4f, 640f, 54f, label, 20, Color.white, TextAnchor.MiddleLeft, path == _selected);
        }
        SetButtons(!_busy);
    }

    private void SelectCandidate(string path)
    {
        _selected = path;
        _result = null;
        RebuildList();
        AnalyzeSelected();
    }

    public void AnalyzeSelected()
    {
        if (string.IsNullOrEmpty(_selected) || _busy) return;
        _busy = true;
        _jobDone = false;
        SetButtons(false);
        SetStatus("正在分析：" + Path.GetFileName(_selected));
        string path = _selected;
        new Thread(() =>
        {
            try
            {
                var r = PortDllConverterCore.Analyze(path);
                _jobResult = r; _jobKind = "analyze"; _jobError = "";
            }
            catch (Exception e) { _jobError = e.GetBaseException().Message; }
            _jobDone = true;
        }) { IsBackground = true }.Start();
    }

    public void ExportSelected()
    {
        if (string.IsNullOrEmpty(_selected) || _busy) return;
        _busy = true;
        _jobDone = false;
        SetButtons(false);
        SetStatus("正在生成安卓模组包：" + Path.GetFileName(_selected));
        string path = _selected;
        new Thread(() =>
        {
            try
            {
                var r = PortDllConverterCore.Convert(path, "");
                if (!string.IsNullOrEmpty(r.Error)) throw new Exception(r.Error);
                string outDir = DownloadDir();
                try { Directory.CreateDirectory(outDir); } catch { outDir = Application.persistentDataPath; }
                string outPath = Path.Combine(outDir, r.Id + "_android.zip");
                PortDllConverterCore.WriteZip(r, outPath);
                _jobResult = r;
                _jobMessage = "已生成：" + outPath;
                _jobKind = "export";
                _jobError = "";
            }
            catch (Exception e) { _jobError = e.GetBaseException().Message; }
            _jobDone = true;
        }) { IsBackground = true }.Start();
    }
}
