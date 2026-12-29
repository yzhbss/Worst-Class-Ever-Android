using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using WorstClassEver.Modding;

/// <summary>
/// 模组页面悬浮窗：
///  1) 导入/删除电脑版模组 —— 提取 mod.json 与 JSON 数值覆盖表，剥离 DLL 代码，转换为安卓可用的纯 JSON 覆盖包；
///  2) 自定义按键 —— 盖世风格的可拖动/缩放/透明度按键编辑，支持「游戏动作」「键码」「鼠标按键」三类绑定与改键映射。
/// 仅在模组页面打开时显示，不改动原版 UI 预制体。
/// </summary>
public class PortModFloatWindow : MonoBehaviour
{
    [Serializable]
    private sealed class SimpleManifest
    {
        public string id;
        public string name;
        public string version = "1.0.0";
        public string description;
        public int apiVersion = 1;
    }

    private sealed class Candidate
    {
        public string Path;
        public string Label;
        public bool IsZip;
        public bool HasDll;
        public string Error;
    }

    private const float WinW = 660f;
    private const float WinH = 780f;
    private const float RowH = 34f;

    private static PortModFloatWindow s_Instance;

    private bool _panelActive;
    private bool _open;
    private bool _collapsed;
    private int _tab;                 // 0=模组导入 1=DLL转换器 2=自定义按键
    private Vector2 _pos = new Vector2(0.06f, 0.04f);
    private bool _dragging;
    private Vector2 _dragOffset;
    private float _scale = 1f;
    private Vector2 _scroll;
    private Vector2 _dllScroll;
    private Vector2 _previewScroll;
    private string _dllPathInput = "";
    private PortDllConverterCore.ConversionResult _preview;
    private Vector2 _keyScroll;
    private Vector2 _bindScroll;
    private string _status = "";
    private bool _statusError;
    private string _pathInput = "";
    private readonly List<Candidate> _candidates = new List<Candidate>();
    private bool _scanned;
    private int _actionPage;
    private int _keyPage;
    private int _bindPick;            // 0=不新增映射 1=选键码/鼠标 2=选动作
    private int _bindPickType = PortCustomKeys.BindKeyCode;
    private int _bindPickCode;
    private bool _showBindings;
    private string _placingId = "";
    private PortCustomKeyConfig _cfg;
    private string _selectedId = "";
    private static System.Reflection.FieldInfo s_UiInstanceField;
    private static System.Reflection.FieldInfo s_UiListField;
    private static bool s_UiFieldChecked;

    public static void EnsureCreated()
    {
        if (s_Instance != null) return;
        var go = new GameObject("PortModFloatWindow");
        UnityEngine.Object.DontDestroyOnLoad(go);
        s_Instance = go.AddComponent<PortModFloatWindow>();
    }

    private void OnEnable()
    {
        s_Instance = this;
        _cfg = PortCustomKeys.Load();
    }

    private void OnDisable()
    {
        if (s_Instance == this) s_Instance = null;
    }

    // 只读获取已存在的 UIManager，避免 SingletonT<>.Instance 在初始化前抢先 new 一个
    private static bool IsModPanelOpen()
    {
        try
        {
            if (!s_UiFieldChecked)
            {
                s_UiFieldChecked = true;
                s_UiInstanceField = typeof(SingletonT<UIManager>).GetField("_instance",
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
                s_UiListField = typeof(UIManager).GetField("m_ShowUIList",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            }
            UIManager ui = s_UiInstanceField != null ? s_UiInstanceField.GetValue(null) as UIManager : null;
            if (ui == null) return false;
            var list = s_UiListField != null ? s_UiListField.GetValue(ui) as List<UIWindow> : null;
            if (list != null)
            {
                for (int i = 0; i < list.Count; i++)
                    if (list[i] != null && list[i].m_WindowType == EUIWindowType.ModPanel) return true;
                return false;
            }
            return ui.IsUIOpen(EUIWindowType.ModPanel);
        }
        catch { return false; }
    }

    private void Update()
    {
        bool shouldOpen = IsModPanelOpen();
        if (shouldOpen != _panelActive)
        {
            _panelActive = shouldOpen;
            if (shouldOpen)
            {
                _cfg = PortCustomKeys.Load();
                ScanCandidates();
            }
            else
            {
                _collapsed = false;
                _placingId = "";
            }
        }
        _open = shouldOpen && !_collapsed;

        // 「点屏幕定位」模式：下一次触摸/点击的位置即成为所选按键的新坐标
        if (_open && !string.IsNullOrEmpty(_placingId))
        {
            Vector2 mp = Input.mousePosition;
            if (Input.touchCount > 0) mp = Input.GetTouch(0).position;
            else if (!Input.GetMouseButtonDown(0)) return;

            var def = FindDef(_placingId);
            if (def != null)
            {
                float shortSide = Mathf.Max(1f, Mathf.Min(Screen.width, Screen.height));
                float fromRightPx = Screen.width - mp.x;
                float fromTopPx = Screen.height - mp.y;
                def.corner = fromTopPx < fromRightPx ? PortCustomKeys.CornerRightTop : PortCustomKeys.CornerRightBottom;
                def.ox = Mathf.Clamp(fromRightPx / shortSide, 0.03f, 0.96f);
                def.oy = Mathf.Clamp((def.corner == 1 ? fromTopPx : mp.y) / shortSide, 0.03f, 0.96f);
                PortCustomKeys.Save(_cfg);
                ApplyHud();
                SetStatus("已定位 " + def.label + " -> (" + def.ox.ToString("F2") + ", " + def.oy.ToString("F2") + ")", false);
            }
            _placingId = "";
        }
    }

    private void OnGUI()
    {
        if (!_panelActive) return;
        GUI.skin.font = TouchHud.UiFont;
        _scale = Mathf.Clamp(Mathf.Min(Screen.width / 720f, Screen.height / 1280f), 0.62f, 1.6f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(_scale, _scale, 1f));
        if (_collapsed)
        {
            float bx = Mathf.Clamp(_pos.x * Screen.width / _scale, 0f, Mathf.Max(0f, Screen.width / _scale - 130f));
            float by = Mathf.Clamp(_pos.y * Screen.height / _scale, 0f, Mathf.Max(0f, Screen.height / _scale - 60f));
            GUI.color = new Color(0.08f, 0.16f, 0.26f, 0.92f);
            GUI.DrawTexture(new Rect(bx, by, 130f, 54f), Texture2D.whiteTexture);
            GUI.color = Color.white;
            if (GUI.Button(new Rect(bx, by, 130f, 54f), "模组工具箱"))
                _collapsed = false;
            return;
        }
        if (!_open) return;

        float x = Mathf.Clamp(_pos.x * Screen.width / _scale, 0f, Mathf.Max(0f, Screen.width / _scale - WinW));
        float y = Mathf.Clamp(_pos.y * Screen.height / _scale, 0f, Mathf.Max(0f, Screen.height / _scale - WinH));
        Rect win = new Rect(x, y, WinW, WinH);

        GUI.color = new Color(0f, 0f, 0f, 0.88f);
        GUI.DrawTexture(win, Texture2D.whiteTexture);
        GUI.color = new Color(0.30f, 0.52f, 0.74f, 0.9f);
        GUI.DrawTexture(new Rect(win.x, win.y, win.width, 3f), Texture2D.whiteTexture);
        GUI.color = new Color(0.18f, 0.24f, 0.34f, 0.95f);
        GUI.DrawTexture(new Rect(win.x, win.y, win.width, 44f), Texture2D.whiteTexture);
        GUI.color = Color.white;

        Rect title = new Rect(win.x, win.y, win.width - 130f, 44f);
        HandleTitleDrag(title, x, y);
        GUI.Label(new Rect(win.x + 12f, win.y + 8f, win.width - 150f, 30f), "模组工具箱  ·  安卓移植", TitleStyle());
        if (GUI.Button(new Rect(win.x + win.width - 120f, win.y + 6f, 54f, 32f), "×")) _collapsed = true;
        if (GUI.Button(new Rect(win.x + win.width - 60f, win.y + 6f, 54f, 32f), "收起")) _collapsed = true;

        float bodyY = win.y + 50f;
        float tabW = (win.width - 40f) / 3f;
        if (GUI.Button(new Rect(win.x + 10f, bodyY, tabW, 36f), "模组导入 / 删除", _tab == 0 ? ActiveTab() : GUI.skin.button)) _tab = 0;
        if (GUI.Button(new Rect(win.x + 20f + tabW, bodyY, tabW, 36f), "DLL 转换器", _tab == 1 ? ActiveTab() : GUI.skin.button)) _tab = 1;
        if (GUI.Button(new Rect(win.x + 30f + tabW * 2f, bodyY, tabW, 36f), "自定义按键", _tab == 2 ? ActiveTab() : GUI.skin.button)) _tab = 2;

        Rect body = new Rect(win.x + 8f, bodyY + 42f, win.width - 16f, win.height - 100f);
        if (_tab == 0) DrawModsTab(body);
        else if (_tab == 1) DrawDllTab(body);
        else DrawKeysTab(body);

        if (!string.IsNullOrEmpty(_status))
        {
            GUI.color = _statusError ? new Color(1f, 0.55f, 0.55f, 1f) : new Color(0.62f, 1f, 0.76f, 1f);
            GUI.Label(new Rect(win.x + 10f, win.y + win.height - 46f, win.width - 20f, 42f), _status);
            GUI.color = Color.white;
        }
        if (!string.IsNullOrEmpty(_placingId))
        {
            GUI.color = new Color(1f, 0.85f, 0.40f, 1f);
            GUI.Label(new Rect(win.x + 10f, win.y + win.height - 74f, win.width - 20f, 28f), "请点击屏幕设置按键位置…");
            GUI.color = Color.white;
        }
    }

    private void HandleTitleDrag(Rect title, float x, float y)
    {
        Vector2 mp = Event.current.mousePosition;
        Vector2 gui = new Vector2(mp.x, Screen.height - mp.y) / _scale;
        if (Event.current.type == EventType.MouseDown && title.Contains(gui))
        {
            _dragging = true;
            _dragOffset = gui - new Vector2(x, y);
        }
        if (Event.current.type == EventType.MouseUp) _dragging = false;
        if (_dragging && (Event.current.type == EventType.MouseDrag || Event.current.type == EventType.MouseMove))
        {
            _pos = new Vector2(Mathf.Clamp01((gui.x - _dragOffset.x) * _scale / Mathf.Max(1, Screen.width)),
                               Mathf.Clamp01((gui.y - _dragOffset.y) * _scale / Mathf.Max(1, Screen.height)));
        }
    }

    private static GUIStyle TitleStyle()
    {
        var s = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 22 };
        s.normal.textColor = Color.white;
        return s;
    }

    private static GUIStyle ActiveTab()
    {
        var s = new GUIStyle(GUI.skin.button) { fontStyle = FontStyle.Bold };
        s.normal.textColor = new Color(1f, 0.86f, 0.5f);
        return s;
    }

    private void SetStatus(string text, bool error)
    {
        _status = text;
        _statusError = error;
    }

    // ================================================================ 模组导入 / 删除

    private void DrawModsTab(Rect body)
    {
        float y = body.y;
        GUI.Label(new Rect(body.x, y, body.width, 24f), "已导入模组（安卓可写入，纯 JSON 覆盖）");
        y += 28f;

        string[] installed = new string[0];
        try
        {
            if (Directory.Exists(ModRuntime.InstalledDirectory))
                installed = Directory.GetDirectories(ModRuntime.InstalledDirectory);
        }
        catch { }

        _scroll = GUILayout.BeginScrollView(_scroll, GUI.skin.box, GUILayout.Width(body.width), GUILayout.Height(190f));
        if (installed.Length == 0) GUILayout.Label("  暂无导入模组");
        for (int i = 0; i < installed.Length; i++)
        {
            string dir = installed[i];
            GUILayout.BeginHorizontal();
            string name = Path.GetFileName(dir);
            try
            {
                var mf = JsonUtility.FromJson<ModManifest>(File.ReadAllText(Path.Combine(dir, "mod.json")));
                if (mf != null && !string.IsNullOrEmpty(mf.name)) name = mf.name + " [" + mf.id + "]";
            }
            catch { }
            GUILayout.Label(name, GUILayout.Width(body.width - 110f));
            bool deletePicked = GUILayout.Button("删除", GUILayout.Width(70f));
            GUILayout.EndHorizontal();
            if (deletePicked) { DeleteImported(dir); break; }
        }
        GUILayout.EndScrollView();
        y += 196f;

        GUILayout.BeginArea(new Rect(body.x, y, body.width, body.yMax - y));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("扫描 Download / 文档中的模组", GUILayout.Height(34f))) { ScanCandidates(); _scanned = true; }
        if (GUILayout.Button("刷新列表", GUILayout.Height(34f))) { ModRuntime.RefreshCatalog(); SetStatus("已刷新模组列表", false); }
        GUILayout.EndHorizontal();

        GUILayout.Label("候选文件（.zip 或含 mod.json 的文件夹）:");
        _bindScroll = GUILayout.BeginScrollView(_bindScroll, GUI.skin.box, GUILayout.Height(260f));
        if (!_scanned) GUILayout.Label("  点「扫描」查找电脑版模组压缩包");
        else if (_candidates.Count == 0) GUILayout.Label("  未找到候选，可在下方手动输入路径");
        for (int i = 0; i < _candidates.Count; i++)
        {
            Candidate c = _candidates[i];
            GUILayout.BeginHorizontal();
            GUILayout.Label((c.HasDll ? "[DLL] " : "") + c.Label, GUILayout.Width(body.width - 100f));
            bool importPicked = GUILayout.Button("导入", GUILayout.Width(70f));
            GUILayout.EndHorizontal();
            if (importPicked) { ImportFrom(c.Path); break; }
        }
        GUILayout.EndScrollView();

        GUILayout.BeginHorizontal();
        _pathInput = GUILayout.TextField(_pathInput, GUILayout.Width(body.width - 110f), GUILayout.Height(32f));
        if (GUILayout.Button("按路径导入", GUILayout.Width(100f), GUILayout.Height(32f)))
            ImportFrom(_pathInput.Trim());
        GUILayout.EndHorizontal();
        GUILayout.Label("说明：含 DLL 的包会自动调用转换器，提取 JSON 覆盖与常量赋值；详见「DLL 转换器」报告。");
        GUILayout.EndArea();
    }

    private void ScanCandidates()
    {
        _candidates.Clear();
        var roots = new List<string> { "/sdcard/Download", "/sdcard/Documents", "/sdcard", Application.persistentDataPath };
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (string r in roots)
        {
            try
            {
                if (!Directory.Exists(r)) continue;
                string[] files = Directory.GetFiles(r, "*.zip");
                for (int i = 0; i < files.Length && _candidates.Count < 40; i++)
                {
                    if (seen.Add(files[i]))
                        _candidates.Add(new Candidate { Path = files[i], Label = Path.GetFileName(files[i]), IsZip = true, HasDll = ZipHasDll(files[i]) });
                }
                string[] dirs = Directory.GetDirectories(r);
                for (int i = 0; i < dirs.Length && _candidates.Count < 40; i++)
                {
                    if (File.Exists(Path.Combine(dirs[i], "mod.json")) && seen.Add(dirs[i]))
                        _candidates.Add(new Candidate
                        {
                            Path = dirs[i], Label = Path.GetFileName(dirs[i]), IsZip = false,
                            HasDll = Directory.GetFiles(dirs[i], "*.dll", SearchOption.AllDirectories).Length > 0
                        });
                }
            }
            catch { }
        }
    }

    private void ImportFrom(string source)
    {
        if (string.IsNullOrEmpty(source)) { SetStatus("请先选择文件或输入路径", true); return; }
        if (HasDllIn(source))
        {
            ConvertAndImportDll(source, false);
            return;
        }
        try
        {
            bool isZip = source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            string jsonText = null;
            var overrides = new List<KeyValuePair<string, byte[]>>();

            if (isZip)
            {
                using (var fs = File.OpenRead(source))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry manifestEntry = null;
                    string prefix = "";
                    foreach (var e in zip.Entries)
                    {
                        string n = e.FullName.Replace('\\', '/');
                        if (n.EndsWith("/mod.json", StringComparison.OrdinalIgnoreCase) || n.Equals("mod.json", StringComparison.OrdinalIgnoreCase))
                        {
                            manifestEntry = e;
                            prefix = n.Substring(0, n.Length - "mod.json".Length);
                            break;
                        }
                    }
                    if (manifestEntry == null) { SetStatus("压缩包内找不到 mod.json", true); return; }
                    using (var sr = new StreamReader(manifestEntry.Open())) jsonText = sr.ReadToEnd();

                    foreach (var e in zip.Entries)
                    {
                        string n = e.FullName.Replace('\\', '/');
                        string rel = !string.IsNullOrEmpty(prefix) && n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                            ? n.Substring(prefix.Length) : n;
                        string target = MapOverrideName(rel);
                        if (target == null || overrides.Count >= 32) continue;
                        using (var ms = new MemoryStream())
                        {
                            using (var es = e.Open()) es.CopyTo(ms);
                            if (ms.Length > 8L * 1024 * 1024) continue;
                            overrides.Add(new KeyValuePair<string, byte[]>(target, ms.ToArray()));
                        }
                    }
                }
            }
            else
            {
                if (!Directory.Exists(source)) { SetStatus("目录不存在: " + source, true); return; }
                string manifestPath = Path.Combine(source, "mod.json");
                if (!File.Exists(manifestPath)) { SetStatus("目录中找不到 mod.json", true); return; }
                jsonText = File.ReadAllText(manifestPath);
                string[] files = Directory.GetFiles(source, "*.json", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length && overrides.Count < 32; i++)
                {
                    string rel = Path.GetRelativePath(source, files[i]).Replace('\\', '/');
                    string target = MapOverrideName(rel);
                    if (target == null) continue;
                    var fi = new FileInfo(files[i]);
                    if (fi.Length > 8L * 1024 * 1024) continue;
                    overrides.Add(new KeyValuePair<string, byte[]>(target, File.ReadAllBytes(files[i])));
                }
            }

            if (overrides.Count == 0)
            {
                SetStatus("未找到 JSON 数值覆盖表；纯 DLL 代码模组无法在安卓运行", true);
                return;
            }

            var manifest = JsonUtility.FromJson<ModManifest>(jsonText);
            if (manifest == null || string.IsNullOrWhiteSpace(manifest.id)) { SetStatus("mod.json 缺少 id", true); return; }
            string id = SanitizeId(manifest.id);
            string name = string.IsNullOrWhiteSpace(manifest.name) ? id : manifest.name.Trim();
            string targetDir = Path.Combine(ModRuntime.InstalledDirectory, id);
            int suffix = 2;
            while (Directory.Exists(targetDir) && suffix < 100)
            {
                targetDir = Path.Combine(ModRuntime.InstalledDirectory, id + "_" + suffix);
                suffix++;
            }
            id = Path.GetFileName(targetDir);

            string cfgDir = Path.Combine(targetDir, "Overrides", "Assets", "Pack", "Data", "Config");
            Directory.CreateDirectory(cfgDir);
            var simple = new SimpleManifest
            {
                id = id, name = name,
                description = "安卓导入转换：仅保留 JSON 数值覆盖，已移除电脑版 DLL 代码"
            };
            File.WriteAllText(Path.Combine(targetDir, "mod.json"), JsonUtility.ToJson(simple, true), new UTF8Encoding(false));
            for (int i = 0; i < overrides.Count; i++)
                File.WriteAllBytes(Path.Combine(cfgDir, overrides[i].Key), overrides[i].Value);

            var check = ModCatalog.ReadPackage(targetDir);
            if (!string.IsNullOrEmpty(check.Error))
            {
                try { Directory.Delete(targetDir, true); } catch { }
                SetStatus("转换后校验失败：" + check.Error, true);
                return;
            }
            ModRuntime.RefreshCatalog();
            SetStatus("已导入「" + name + "」：" + overrides.Count + " 个 JSON 覆盖表（已剥离 DLL）；请在模组列表勾选后重启游戏生效", false);
        }
        catch (Exception ex)
        {
            SetStatus("导入失败：" + ex.GetType().Name + " " + ex.Message, true);
        }
    }

    /// <summary>把电脑版常见的配置表路径映射为 ModJsonOverrides 要求的相对路径，返回 null 表示非配置表。</summary>
    private static string MapOverrideName(string rel)
    {
        string n = Path.GetFileName(rel).Replace('\\', '/');
        if (string.IsNullOrEmpty(n) || n.Equals("mod.json", StringComparison.OrdinalIgnoreCase)) return null;
        if (!n.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) return null;
        if (!rel.Contains("Overrides/Assets/Pack/Data/Config/")
            && !rel.Contains("Assets/Pack/Data/Config/")
            && !rel.Contains("Config/")
            && !rel.Contains("config/")) return null;
        if (n.EndsWith(".patch.json", StringComparison.OrdinalIgnoreCase)) return n;
        return n;
    }

    private static string SanitizeId(string id)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < id.Length && sb.Length < 100; i++)
        {
            char c = char.ToLowerInvariant(id[i]);
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '-') sb.Append(c);
            else sb.Append('_');
        }
        string s = sb.ToString().Trim('_', '.', '-');
        if (s.Length < 2) s = "imp" + Mathf.Abs(id.GetHashCode()).ToString("x");
        if (char.IsDigit(s[0])) s = "m_" + s;
        return s;
    }

    private void DeleteImported(string dir)
    {
        try
        {
            string id = Path.GetFileName(dir);
            Directory.Delete(dir, true);
            var list = ModRuntime.GetSavedSelection();
            list.RemoveAll(s => s != null && s.workshopId == 0L && s.id == id);
            ModRuntime.SaveSelection(list);
            SetStatus("已删除导入模组：" + id, false);
        }
        catch (Exception ex)
        {
            SetStatus("删除失败：" + ex.Message, true);
        }
    }

    // ================================================================ DLL 模组转换器

    private static bool ZipHasDll(string path)
    {
        try
        {
            using (var fs = File.OpenRead(path))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                for (int i = 0; i < zip.Entries.Count; i++)
                    if (zip.Entries[i].FullName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)) return true;
            }
        }
        catch { }
        return false;
    }

    private static bool HasDllIn(string source)
    {
        if (string.IsNullOrEmpty(source)) return false;
        if (source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(source))
            return ZipHasDll(source);
        if (Directory.Exists(source))
            return Directory.GetFiles(source, "*.dll", SearchOption.AllDirectories).Length > 0;
        return false;
    }

    private static GUIStyle ReportStyle()
    {
        var s = new GUIStyle(GUI.skin.label) { wordWrap = true, fontSize = 15 };
        s.normal.textColor = new Color(0.86f, 0.90f, 0.96f, 1f);
        return s;
    }

    private void DrawDllTab(Rect body)
    {
        GUILayout.BeginArea(new Rect(body.x, body.y, body.width, body.height));
        GUILayout.Label("DLL 模组转换器  ·  静态解析 Harmony 补丁，提取可转换规则");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("重新扫描", GUILayout.Height(30f))) { ScanCandidates(); _scanned = true; }
        if (GUILayout.Button("分析预览", GUILayout.Height(30f))) PreviewDll(_dllPathInput.Trim());
        if (GUILayout.Button("转换并导入", GUILayout.Height(30f))) ConvertAndImportDll(_dllPathInput.Trim(), false);
        if (GUILayout.Button("导出 zip", GUILayout.Height(30f))) ConvertAndImportDll(_dllPathInput.Trim(), true);
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        _dllPathInput = GUILayout.TextField(_dllPathInput, GUILayout.Height(30f));
        GUILayout.EndHorizontal();

        _dllScroll = GUILayout.BeginScrollView(_dllScroll, GUI.skin.box, GUILayout.Height(168f));
        if (!_scanned) GUILayout.Label("  点「重新扫描」查找 Download / 文档中的电脑版模组");
        else if (_candidates.Count == 0) GUILayout.Label("  未找到候选，可在上方输入 .zip 或文件夹路径");
        else
        {
            for (int i = 0; i < _candidates.Count; i++)
            {
                Candidate c = _candidates[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label((c.HasDll ? "[DLL] " : "[JSON] ") + c.Label, GUILayout.Width(body.width - 200f));
                if (GUILayout.Button("预览", GUILayout.Width(60f))) { _dllPathInput = c.Path; PreviewDll(c.Path); }
                if (GUILayout.Button("转换", GUILayout.Width(60f))) { _dllPathInput = c.Path; ConvertAndImportDll(c.Path, false); }
                if (GUILayout.Button("导出", GUILayout.Width(60f))) { _dllPathInput = c.Path; ConvertAndImportDll(c.Path, true); }
                GUILayout.EndHorizontal();
            }
        }
        GUILayout.EndScrollView();

        GUILayout.Space(4f);
        GUILayout.Label("转换报告:");
        _previewScroll = GUILayout.BeginScrollView(_previewScroll, GUI.skin.box, GUILayout.Height(230f));
        GUILayout.Label(_preview != null ? _preview.ReportText : "点「预览」查看可转换内容与不支持项。", ReportStyle());
        GUILayout.EndScrollView();
        GUILayout.Label("可转换：JSON 覆盖表、DLL 内嵌表、常量字段/属性赋值。");
        GUILayout.Label("不可转换：Transpiler / Finalizer / 条件分支 / 动态调用（需电脑版代码执行）。");
        GUILayout.EndArea();
    }

    private void PreviewDll(string source)
    {
        if (string.IsNullOrEmpty(source)) { SetStatus("请先扫描或输入模组路径", true); return; }
        _preview = PortDllConverterCore.Analyze(source);
        SetStatus(_preview.Summary + (string.IsNullOrEmpty(_preview.Error) ? "" : " · " + _preview.Error),
            !string.IsNullOrEmpty(_preview.Error));
    }

    private void ConvertAndImportDll(string source, bool exportZip)
    {
        if (string.IsNullOrEmpty(source)) { SetStatus("请先扫描或输入模组路径", true); return; }
        var result = PortDllConverterCore.Convert(source, null);
        _preview = result;
        if (!string.IsNullOrEmpty(result.Error)) { SetStatus("转换失败：" + result.Error, true); return; }
        if (result.Overrides.Count == 0 && result.Rules.Count == 0)
        {
            SetStatus("没有可转换内容：无 JSON 覆盖表、内嵌配置或可静态转换的常量赋值", true);
            return;
        }
        try
        {
            string targetDir = Path.Combine(ModRuntime.InstalledDirectory, result.Id);
            int suffix = 2;
            while (Directory.Exists(targetDir) && suffix < 100)
            {
                targetDir = Path.Combine(ModRuntime.InstalledDirectory, result.Id + "_" + suffix);
                suffix++;
            }
            result.Id = Path.GetFileName(targetDir);
            PortDllConverterCore.WritePackage(result, targetDir);
            var check = ModCatalog.ReadPackage(targetDir);
            if (!string.IsNullOrEmpty(check.Error))
            {
                try { Directory.Delete(targetDir, true); } catch { }
                SetStatus("转换包校验失败：" + check.Error, true);
                return;
            }
            ModRuntime.RefreshCatalog();
            string msg = "已转换「" + result.Name + "」：" + result.Summary + "；请在模组列表勾选后重启生效";
            if (exportZip)
            {
                try
                {
                    string outDir = "/sdcard/Download/ConvertedMods";
                    Directory.CreateDirectory(outDir);
                    string zipPath = Path.Combine(outDir, result.Id + ".zip");
                    PortDllConverterCore.WriteZip(result, zipPath);
                    msg += "；已导出 " + zipPath;
                }
                catch (Exception ze) { msg += "；导出 zip 失败：" + ze.Message; }
            }
            SetStatus(msg, false);
        }
        catch (Exception ex)
        {
            SetStatus("转换导入失败：" + ex.GetType().Name + " " + ex.Message, true);
        }
    }

    // ================================================================ 自定义按键

    private void DrawKeysTab(Rect body)
    {
        float y = body.y;
        GUILayout.BeginArea(new Rect(body.x, y, body.width, body.height));
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("+ 新增按键", GUILayout.Height(32f)))
        {
            var d = new PortCustomKeyDef
            {
                id = "c:" + Guid.NewGuid().ToString("N").Substring(0, 8),
                label = "新键", bindType = PortCustomKeys.BindAction, action = "Jump",
                ox = 0.18f, oy = 0.45f, r = 0.045f, alpha = 1f, visible = true, builtIn = false
            };
            _cfg.keys.Add(d);
            _selectedId = d.id;
            SetStatus("已新增按键，可调整绑定与位置", false);
        }
        if (GUILayout.Button("保存并应用", GUILayout.Height(32f)))
        {
            PortCustomKeys.Save(_cfg);
            ApplyHud();
            SetStatus("按键配置已保存并生效", false);
        }
        if (GUILayout.Button("恢复默认", GUILayout.Height(32f)))
        {
            _cfg = PortCustomKeys.Default();
            PortCustomKeys.Save(_cfg);
            ApplyHud();
            _selectedId = "";
            SetStatus("已恢复默认按键布局", false);
        }
        GUILayout.EndHorizontal();

        _keyScroll = GUILayout.BeginScrollView(_keyScroll, GUI.skin.box, GUILayout.Height(230f));
        for (int i = 0; i < _cfg.keys.Count; i++)
        {
            var d = _cfg.keys[i];
            if (d == null) continue;
            GUILayout.BeginHorizontal();
            bool sel = d.id == _selectedId;
            if (GUILayout.Button((sel ? "▶ " : "  ") + d.label + "  " + PortCustomKeys.Describe(d), sel ? ActiveTab() : GUI.skin.button,
                GUILayout.Width(body.width - 150f), GUILayout.Height(30f)))
                _selectedId = d.id;
            if (GUILayout.Button(d.visible ? "显" : "隐", GUILayout.Width(42f), GUILayout.Height(30f)))
                d.visible = !d.visible;
            bool removePicked = !d.builtIn && GUILayout.Button("删", GUILayout.Width(42f), GUILayout.Height(30f));
            GUILayout.EndHorizontal();
            if (removePicked)
            {
                _cfg.keys.RemoveAt(i);
                if (_selectedId == d.id) _selectedId = "";
                break;
            }
        }
        GUILayout.EndScrollView();

        var selected = FindDef(_selectedId);
        if (selected == null)
        {
            GUILayout.Label("选中一个按键后，在这里调整绑定、大小、透明度和位置。");
        }
        else
        {
            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("名称", GUILayout.Width(56f));
            selected.label = GUILayout.TextField(selected.label, GUILayout.Width(body.width - 80f));
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("游戏动作", selected.bindType == PortCustomKeys.BindAction ? ActiveTab() : GUI.skin.button)) selected.bindType = PortCustomKeys.BindAction;
            if (GUILayout.Button("键码", selected.bindType == PortCustomKeys.BindKeyCode ? ActiveTab() : GUI.skin.button)) selected.bindType = PortCustomKeys.BindKeyCode;
            if (GUILayout.Button("鼠标", selected.bindType == PortCustomKeys.BindMouse ? ActiveTab() : GUI.skin.button)) selected.bindType = PortCustomKeys.BindMouse;
            GUILayout.EndHorizontal();

            if (selected.bindType == PortCustomKeys.BindAction)
                DrawActionPicker(selected);
            else if (selected.bindType == PortCustomKeys.BindKeyCode)
                DrawKeyPicker(selected);
            else
                DrawMousePicker(selected);

            GUILayout.BeginHorizontal();
            GUILayout.Label("半径 " + selected.r.ToString("F3"), GUILayout.Width(130f));
            selected.r = GUILayout.HorizontalSlider(selected.r, 0.024f, 0.100f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUILayout.Label("透明度 " + selected.alpha.ToString("F2"), GUILayout.Width(130f));
            selected.alpha = GUILayout.HorizontalSlider(selected.alpha, 0.20f, 1f);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(selected.corner == 0 ? "角落:右下" : "角落:右上")) selected.corner = selected.corner == 0 ? 1 : 0;
            if (GUILayout.Button(selected.hold ? "按住:开" : "按住:关")) selected.hold = !selected.hold;
            if (GUILayout.Button("点屏幕定位")) { _placingId = selected.id; SetStatus("请点击屏幕设置「" + selected.label + "」的位置", false); }
            GUILayout.EndHorizontal();
        }

        GUILayout.Space(4f);
        if (GUILayout.Button(_showBindings ? "▼ 键码 / 鼠标改键映射（展开）" : "▶ 键码 / 鼠标改键映射（展开）"))
            _showBindings = !_showBindings;
        if (_showBindings) DrawBindings();
        GUILayout.EndArea();
    }

    private void DrawActionPicker(PortCustomKeyDef d)
    {
        string[] names = PortCustomKeys.ActionNames;
        int perPage = 9;
        int maxPage = Mathf.Max(0, (names.Length - 1) / perPage);
        _actionPage = Mathf.Clamp(_actionPage, 0, maxPage);
        GUILayout.BeginHorizontal();
        if (_actionPage > 0 && GUILayout.Button("◀", GUILayout.Width(30f))) _actionPage--;
        GUILayout.BeginVertical();
        for (int i = _actionPage * perPage; i < Mathf.Min(names.Length, (_actionPage + 1) * perPage); i += 3)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < Mathf.Min(names.Length, i + 3); j++)
            {
                if (GUILayout.Button(PortCustomKeys.ActionChinese(names[j]), d.action == names[j] ? ActiveTab() : GUI.skin.button, GUILayout.Height(28f)))
                    d.action = names[j];
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
        if (_actionPage < maxPage && GUILayout.Button("▶", GUILayout.Width(30f))) _actionPage++;
        GUILayout.EndHorizontal();
    }

    private void DrawKeyPicker(PortCustomKeyDef d)
    {
        var keys = PortCustomKeys.KeyCodes;
        int perPage = 12;
        int maxPage = Mathf.Max(0, (keys.Length - 1) / perPage);
        _keyPage = Mathf.Clamp(_keyPage, 0, maxPage);
        GUILayout.BeginHorizontal();
        if (_keyPage > 0 && GUILayout.Button("◀", GUILayout.Width(30f))) _keyPage--;
        GUILayout.BeginVertical();
        for (int i = _keyPage * perPage; i < Mathf.Min(keys.Length, (_keyPage + 1) * perPage); i += 4)
        {
            GUILayout.BeginHorizontal();
            for (int j = i; j < Mathf.Min(keys.Length, i + 4); j++)
            {
                if (GUILayout.Button(keys[j].ToString(), d.keyCode == (int)keys[j] ? ActiveTab() : GUI.skin.button, GUILayout.Height(26f)))
                    d.keyCode = (int)keys[j];
            }
            GUILayout.EndHorizontal();
        }
        GUILayout.EndVertical();
        if (_keyPage < maxPage && GUILayout.Button("▶", GUILayout.Width(30f))) _keyPage++;
        GUILayout.EndHorizontal();
    }

    private void DrawMousePicker(PortCustomKeyDef d)
    {
        GUILayout.BeginHorizontal();
        string[] labels = { "鼠标左键 (Mouse0)", "鼠标右键 (Mouse1)", "鼠标中键 (Mouse2)" };
        for (int i = 0; i < labels.Length; i++)
        {
            if (GUILayout.Button(labels[i], d.mouseButton == i ? ActiveTab() : GUI.skin.button, GUILayout.Height(30f)))
                d.mouseButton = i;
        }
        GUILayout.EndHorizontal();
    }

    private void DrawBindings()
    {
        _bindScroll = GUILayout.BeginScrollView(_bindScroll, GUI.skin.box, GUILayout.Height(180f));
        for (int i = 0; i < _cfg.bindings.Count; i++)
        {
            var b = _cfg.bindings[i];
            if (b == null) continue;
            GUILayout.BeginHorizontal();
            string keyName = b.bindType == PortCustomKeys.BindMouse
                ? ("鼠标" + (b.code == 0 ? "左" : (b.code == 1 ? "右" : "中")))
                : ((KeyCode)b.code).ToString();
            GUILayout.Label(keyName + " →", GUILayout.Width(130f));
            if (GUILayout.Button(PortCustomKeys.ActionChinese(b.action), GUILayout.Width(190f)))
            {
                _bindPick = 2;
                _bindPickType = b.bindType;
                _bindPickCode = b.code;
            }
            bool removeBind = GUILayout.Button("删", GUILayout.Width(40f));
            GUILayout.EndHorizontal();
            if (removeBind) { _cfg.bindings.RemoveAt(i); break; }
        }
        GUILayout.EndScrollView();
        if (_bindPick == 2)
        {
            GUILayout.Label("选择 " + (_bindPickType == PortCustomKeys.BindMouse ? "鼠标" + _bindPickCode : ((KeyCode)_bindPickCode).ToString()) + " 映射到的动作:");
            string[] names = PortCustomKeys.ActionNames;
            for (int i = 0; i < names.Length; i += 6)
            {
                GUILayout.BeginHorizontal();
                for (int j = i; j < Mathf.Min(names.Length, i + 6); j++)
                {
                    if (GUILayout.Button(PortCustomKeys.ActionChinese(names[j]), GUILayout.Height(26f)))
                    {
                        PortKeyBinding found = null;
                        for (int k = 0; k < _cfg.bindings.Count; k++)
                        {
                            var q = _cfg.bindings[k];
                            if (q != null && q.bindType == _bindPickType && q.code == _bindPickCode) { found = q; break; }
                        }
                        if (found == null) { found = new PortKeyBinding { bindType = _bindPickType, code = _bindPickCode }; _cfg.bindings.Add(found); }
                        found.action = names[j];
                        _bindPick = 0;
                    }
                }
                GUILayout.EndHorizontal();
            }
            if (GUILayout.Button("取消")) _bindPick = 0;
        }
        else if (GUILayout.Button("+ 添加键码 / 鼠标映射"))
        {
            _bindPick = 1;
        }
        if (_bindPick == 1)
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("选键码")) { _bindPickType = PortCustomKeys.BindKeyCode; _bindPickCode = (int)KeyCode.Space; _bindPick = 2; }
            if (GUILayout.Button("鼠标左")) { _bindPickType = PortCustomKeys.BindMouse; _bindPickCode = 0; _bindPick = 2; }
            if (GUILayout.Button("鼠标右")) { _bindPickType = PortCustomKeys.BindMouse; _bindPickCode = 1; _bindPick = 2; }
            if (GUILayout.Button("取消")) _bindPick = 0;
            GUILayout.EndHorizontal();
        }
    }

    private PortCustomKeyDef FindDef(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < _cfg.keys.Count; i++)
            if (_cfg.keys[i] != null && _cfg.keys[i].id == id) return _cfg.keys[i];
        return null;
    }

    private static void ApplyHud()
    {
        try
        {
            var hud = UnityEngine.Object.FindObjectOfType<TouchHud>();
            if (hud != null) hud.ReloadCustomConfig();
        }
        catch { }
    }
}
