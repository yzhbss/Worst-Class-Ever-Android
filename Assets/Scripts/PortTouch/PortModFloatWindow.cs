using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.Modding;

/// <summary>
/// 模组页面可视化工具箱（自写 UGUI，与游戏手账风格一致）：
///  1) 模组导入 / 删除 —— 导入电脑版 JSON 覆盖包与独立转换器产出的安卓包（含 port-patches.json）；
///  2) 自定义按键 —— 盖世风格的可视化按键编辑（游戏动作 / 键码 / 鼠标绑定、位置、大小、透明度、改键映射）。
/// DLL 反编译转换已拆分为独立桌面应用，本界面只负责导入与运行其结果。
/// </summary>
public class PortModFloatWindow : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private sealed class Candidate
    {
        public string Path;
        public string Label;
        public bool IsZip;
        public bool HasDll;
    }

    private const float WinW = 680f;
    private const float WinH = 620f;
    private const float HeaderH = 46f;
    private const float TabH = 40f;
    private const float StatusH = 44f;
    private const float BodyY = HeaderH + TabH;
    private const float BodyH = WinH - BodyY - StatusH;
    private const float RefW = 1280f;
    private const float RefH = 720f;

    private static PortModFloatWindow s_Instance;
    private static System.Reflection.FieldInfo s_UiInstanceField;
    private static System.Reflection.FieldInfo s_UiListField;
    private static bool s_UiFieldChecked;

    private Canvas _canvas;
    private GameObject _rootGo;
    private RectTransform _root;
    private GameObject _collapsedGo;
    private GameObject _titleDragGo;
    private GameObject _modsPanel;
    private GameObject _keysPanel;
    private GameObject _bindOverlay;
    private Transform _installedContent;
    private Transform _candidatesContent;
    private Transform _keysContent;
    private Transform _bindContent;
    private Text _statusText;
    private Text _nameText;
    private Text _radiusText;
    private Text _alphaText;
    private Text _pickerTitle;
    private Text _bindTitle;
    private Transform _pickerArea;
    private InputField _pathField;
    private InputField _keyNameField;

    private bool _panelActive;
    private bool _collapsed;
    private int _tab;                 // 0=模组导入 1=自定义按键
    private bool _dragging;
    private Vector2 _dragStart;
    private Vector2 _rootStart;
    private string _status = "";
    private bool _statusError;
    private string _pathInput = "";
    private readonly List<Candidate> _candidates = new List<Candidate>();
    private bool _scanned;

    private PortCustomKeyConfig _cfg;
    private string _selectedId = "";
    private int _actionPage;
    private int _keyPage;
    private int _bindStage;           // 0=列表 1=选键码/鼠标 2=选动作
    private int _bindType = PortCustomKeys.BindKeyCode;
    private int _bindCode;
    private string _placingId = "";
    private bool _placingWaitRelease;
    private float _placingReadyAt;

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
        try
        {
            _cfg = PortCustomKeys.Load();
            BuildUi();
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            // 构建失败时绝不留下一块遮住模组页的空白卡片
            if (_rootGo != null) _rootGo.SetActive(false);
            if (_collapsedGo != null) _collapsedGo.SetActive(false);
        }
    }

    private void OnDisable()
    {
        if (s_Instance == this) s_Instance = null;
    }

    // 从系统「所有文件访问」设置页返回后重新探测统一目录，并及时刷新列表
    private void OnApplicationFocus(bool focus)
    {
        if (!focus || Application.platform != RuntimePlatform.Android) return;
        try
        {
            string before = ModRuntime.InstalledDirectory;
            ModRuntime.ResetSharedModDirectoryCache();
            string after = ModRuntime.InstalledDirectory;
            if (!string.Equals(before, after, StringComparison.OrdinalIgnoreCase))
            {
                ModRuntime.RefreshCatalog();
                ScanCandidates();
                RebuildInstalled();
                RebuildCandidates();
                SetStatus("统一目录已切换：" + after, false);
            }
        }
        catch (Exception e) { Debug.LogException(e); }
    }

    private void OpenStoragePermissionSettings()
    {
        if (Application.platform != RuntimePlatform.Android)
        {
            SetStatus("仅 Android 设备需要存储权限", false);
            return;
        }
        try
        {
            using (var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = unity.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                string package = activity.Call<string>("getPackageName");
                string action = "android.settings.APPLICATION_DETAILS_SETTINGS";
                try
                {
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                    {
                        if (version.GetStatic<int>("SDK_INT") >= 30)
                            action = "android.settings.MANAGE_APP_ALL_FILES_ACCESS_PERMISSION";
                    }
                }
                catch { }
                using (var intent = new AndroidJavaObject("android.content.Intent", action))
                using (var uriClass = new AndroidJavaClass("android.net.Uri"))
                using (var uri = uriClass.CallStatic<AndroidJavaObject>("parse", "package:" + package))
                {
                    intent.Call<AndroidJavaObject>("setData", uri);
                    activity.Call("startActivity", intent);
                }
                SetStatus("请开启「所有文件访问权限」，返回游戏后会自动切换到 Download/WorstClassEvermod", false);
            }
        }
        catch (Exception e)
        {
            SetStatus("打开权限设置失败：" + e.Message, true);
        }
    }

    // 只读获取已存在的 UIManager，避免 SingletonT<>.Instance 在初始化前抢先 new 一个
    private static bool IsModPanelOpen()
    {
        try
        {
            if (!s_UiFieldChecked)
            {
                s_UiFieldChecked = true;
                var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                string[] instanceNames = { "_instance", "m_Instance", "instance" };
                for (int i = 0; i < instanceNames.Length; i++)
                {
                    s_UiInstanceField = typeof(SingletonT<UIManager>).GetField(instanceNames[i], flags);
                    if (s_UiInstanceField != null) break;
                }
                string[] listNames = { "m_ShowUIList", "_showUIList", "showUIList" };
                var instFlags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public;
                for (int i = 0; i < listNames.Length; i++)
                {
                    s_UiListField = typeof(UIManager).GetField(listNames[i], instFlags);
                    if (s_UiListField != null) break;
                }
            }
            UIManager ui = s_UiInstanceField != null ? s_UiInstanceField.GetValue(null) as UIManager : null;
            if (ui == null)
            {
                // 反射拿不到单例字段时，退回到场景里是否存在已打开的模组页窗口（绝不触发 SingletonT.Instance 抢先 new）。
                // FindObjectOfType 是全场景扫描，单独降频到 1 次/秒，避免每帧或高频扫描造成间歇性卡顿。
                if (Time.unscaledTime < s_NextFallbackCheck) return s_LastFallbackOpen;
                s_NextFallbackCheck = Time.unscaledTime + 1f;
                UIModPanelView panel = UnityEngine.Object.FindObjectOfType<UIModPanelView>();
                s_LastFallbackOpen = panel != null && panel.gameObject.activeInHierarchy;
                return s_LastFallbackOpen;
            }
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

    private float _nextPanelCheck;
    private static float s_NextFallbackCheck;
    private static bool s_LastFallbackOpen;

    private void Update()
    {
        // 面板检测降频，减少反射/全场景扫描带来的周期性 GC 与 CPU 尖峰。
        if (Time.unscaledTime >= _nextPanelCheck)
        {
            _nextPanelCheck = Time.unscaledTime + 0.4f;
            bool shouldOpen = IsModPanelOpen();
            if (shouldOpen != _panelActive)
            {
                _panelActive = shouldOpen;
                if (shouldOpen)
                {
                    _cfg = PortCustomKeys.Load();
                    ScanCandidates();
                    RebuildInstalled();
                    RebuildCandidates();
                    RebuildKeys();
                    bool sharedReady = !string.IsNullOrEmpty(ModRuntime.SharedModDirectory);
                    SetStatus(sharedReady ? "" : "未授权「所有文件访问」：当前使用应用私有目录，请点右上角「存储权限」授权后返回自动刷新", !sharedReady);
                }
                else
                {
                    _collapsed = false;
                    _placingId = "";
                    if (_bindOverlay != null) _bindOverlay.SetActive(false);
                }
            }
            bool editorOpen = PortKeyMappingEditor.IsOpen;
            if (_rootGo != null) _rootGo.SetActive(shouldOpen && !_collapsed && !editorOpen);
            if (_collapsedGo != null) _collapsedGo.SetActive(shouldOpen && _collapsed && !editorOpen);
        }

        // 「点屏幕定位」：先等按按钮的手指抬起，再等下一次落在工具箱外的全新点击才定位
        if (_panelActive && !_collapsed && !PortKeyMappingEditor.IsOpen && !string.IsNullOrEmpty(_placingId))
        {
            bool anyDown = Input.touchCount > 0 || Input.GetMouseButton(0);
            if (_placingWaitRelease)
            {
                if (!anyDown && Time.unscaledTime >= _placingReadyAt)
                    _placingWaitRelease = false;
                return;
            }

            Vector2 mp;
            if (Input.touchCount > 0)
            {
                Touch t = Input.GetTouch(0);
                if (t.phase != TouchPhase.Began) return;
                mp = t.position;
            }
            else if (Input.GetMouseButtonDown(0))
            {
                mp = Input.mousePosition;
            }
            else return;

            if (_canvas != null)
            {
                Camera uiCam = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
                if (_rootGo != null && _rootGo.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(_root, mp, uiCam)) return;
                if (_collapsedGo != null && _collapsedGo.activeSelf
                    && RectTransformUtility.RectangleContainsScreenPoint(_collapsedGo.GetComponent<RectTransform>(), mp, uiCam)) return;
            }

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

    // ================================================================ UGUI 构建

    private void BuildUi()
    {
        var canvasGo = new GameObject("PortModToolboxCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGo.transform.SetParent(transform, false);
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        // 游戏模组页 Canvas 为 Menu=500、弹窗 PopUp=5000，工具箱必须高于它们才不会被盖住
        canvas.sortingOrder = 9500;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        _canvas = canvas;

        // 主卡片
        _rootGo = PortUiKit.Node(canvasGo.transform, "Toolbox", 0f, 0f, WinW, WinH);
        _root = _rootGo.GetComponent<RectTransform>();
        _root.anchorMin = new Vector2(0f, 0.5f);
        _root.anchorMax = new Vector2(0f, 0.5f);
        _root.pivot = new Vector2(0f, 0.5f);
        _root.anchoredPosition = new Vector2(18f, 0f);
        var card = PortUiKit.MakeImage(_root, "Card", 0f, 0f, WinW, WinH, PortUiKit.Palette.CardBg, Color.white);
        card.raycastTarget = true;

        // 标题栏
        PortUiKit.MakeImage(_root, "Header", 0f, 0f, WinW, HeaderH, PortUiKit.Palette.HeaderBg, Color.white);
        PortUiKit.MakeText(_root, "Title", 18f, 6f, WinW - 280f, HeaderH - 12f, "模组工具箱  ·  安卓移植", 22,
            new Color(1f, 0.97f, 0.88f, 1f), TextAnchor.MiddleLeft, true);
        PortUiKit.MakeButton(_root, "Perm", WinW - 184f, 7f, 86f, 32f, "存储权限", OpenStoragePermissionSettings, false, false, 15);
        PortUiKit.MakeButton(_root, "Collapse", WinW - 92f, 7f, 82f, 32f, "收起 —", () => _collapsed = true, false, false, 17);
        var dragGo = PortUiKit.Node(_root, "DragHit", 0f, 0f, WinW - 100f, HeaderH);
        var dragImg = dragGo.AddComponent<Image>();
        dragImg.color = new Color(1f, 1f, 1f, 0.001f);
        _titleDragGo = dragGo;

        // 标签栏
        PortUiKit.MakeButton(_root, "TabMods", 10f, HeaderH + 4f, (WinW - 30f) / 2f, TabH - 8f,
            "模组导入 / 删除", () => SwitchTab(0), true, false, 19);
        PortUiKit.MakeButton(_root, "TabKeys", 20f + (WinW - 30f) / 2f, HeaderH + 4f, (WinW - 30f) / 2f, TabH - 8f,
            "自定义按键", () => SwitchTab(1), false, false, 19);

        _modsPanel = PortUiKit.Node(_root, "ModsPanel", 0f, BodyY, WinW, BodyH);
        _keysPanel = PortUiKit.Node(_root, "KeysPanel", 0f, BodyY, WinW, BodyH);
        BuildModsPanel();
        BuildKeysPanel();

        // 状态栏
        PortUiKit.MakeImage(_root, "StatusBg", 8f, WinH - StatusH, WinW - 16f, StatusH - 6f,
            PortUiKit.Palette.ItemBg, new Color(0.96f, 0.93f, 0.86f, 1f));
        _statusText = PortUiKit.MakeText(_root, "StatusText", 16f, WinH - StatusH + 2f, WinW - 32f, StatusH - 10f,
            "", 16, new Color(0.25f, 0.45f, 0.25f, 1f), TextAnchor.MiddleLeft, false, true);

        // 收起后的小入口
        _collapsedGo = PortUiKit.Node(canvasGo.transform, "CollapsedBtn", 0f, 0f, 180f, 52f);
        _collapsedGo.GetComponent<RectTransform>().anchorMin = new Vector2(0f, 1f);
        _collapsedGo.GetComponent<RectTransform>().anchorMax = new Vector2(0f, 1f);
        _collapsedGo.GetComponent<RectTransform>().pivot = new Vector2(0f, 1f);
        _collapsedGo.GetComponent<RectTransform>().anchoredPosition = new Vector2(18f, -18f);
        PortUiKit.MakeButton(_collapsedGo.transform, "Open", 0f, 0f, 180f, 52f, "模组工具箱", () => _collapsed = false, false, false, 20);

        _rootGo.SetActive(false);
        _collapsedGo.SetActive(false);
        SwitchTab(0);
    }

    private void BuildModsPanel()
    {
        var p = _modsPanel.transform;
        PortUiKit.MakeText(p, "H1", 14f, 6f, WinW - 28f, 22f, "已导入模组（安卓可写入）", 17, PortUiKit.Palette.AccentText, bold: true);
        _installedContent = PortUiKit.MakeScrollView(p, "InstalledScroll", 12f, 32f, WinW - 24f, 112f);

        PortUiKit.MakeButton(p, "Scan", 12f, 150f, 220f, 34f, "扫描 WorstClassEvermod", () => { ScanCandidates(); RebuildCandidates(); }, false, false, 17);
        PortUiKit.MakeButton(p, "Refresh", 240f, 150f, 160f, 34f, "刷新模组列表", () => { ModRuntime.RefreshCatalog(); SetStatus("已刷新模组列表", false); }, false, false, 17);
        PortUiKit.MakeButton(p, "ImportHelp", 408f, 150f, WinW - 420f, 34f, "DLL 请用独立转换器", () =>
            SetStatus("电脑版 DLL 模组请先用独立「DLL 模组转换器」生成安卓包，再扫描导入", false), false, false, 16);

        PortUiKit.MakeText(p, "H2", 14f, 190f, WinW - 28f, 22f, "候选文件（.zip 或含 mod.json 的文件夹）", 17, PortUiKit.Palette.AccentText, bold: true);
        _candidatesContent = PortUiKit.MakeScrollView(p, "CandidatesScroll", 12f, 216f, WinW - 24f, 156f);

        _pathField = PortUiKit.MakeInput(p, "PathInput", 12f, 380f, WinW - 132f, 36f, "");
        _pathField.onValueChanged.AddListener(v => _pathInput = v);
        PortUiKit.MakeButton(p, "ImportPath", WinW - 112f, 380f, 100f, 36f, "按路径导入", () => ImportFrom(_pathInput.Trim()), true, false, 17);

        PortUiKit.MakeText(p, "Hint", 14f, 424f, WinW - 28f, 56f,
            "统一目录：Download/WorstClassEvermod。需先在右上角「存储权限」允许访问所有文件，转换器导入导出与游戏内识别才共用此目录。导入后在原「模组管理」勾选并重启生效。",
            15, PortUiKit.Palette.Text, TextAnchor.UpperLeft, false, true);
    }

    private void BuildKeysPanel()
    {
        var p = _keysPanel.transform;
        PortUiKit.MakeButton(p, "AddKey", 12f, 6f, 150f, 34f, "+ 新增按键", () =>
        {
            var d = new PortCustomKeyDef
            {
                id = "c:" + Guid.NewGuid().ToString("N").Substring(0, 8),
                label = "新键", bindType = PortCustomKeys.BindAction, action = "Jump",
                ox = 0.18f, oy = 0.45f, r = 0.045f, alpha = 1f, visible = true, builtIn = false
            };
            _cfg.keys.Add(d);
            _selectedId = d.id;
            RebuildKeys();
            SetStatus("已新增按键，可调整绑定与位置", false);
        }, true, false, 17);
        PortUiKit.MakeButton(p, "SaveKeys", 170f, 6f, 170f, 34f, "保存并应用", () =>
        {
            PortCustomKeys.Save(_cfg);
            ApplyHud();
            SetStatus("按键配置已保存并生效", false);
        }, false, false, 17);
        PortUiKit.MakeButton(p, "ResetKeys", 348f, 6f, 150f, 34f, "恢复默认", () =>
        {
            _cfg = PortCustomKeys.Default();
            PortCustomKeys.Save(_cfg);
            ApplyHud();
            _selectedId = "";
            RebuildKeys();
            SetStatus("已恢复默认按键布局", false);
        }, false, false, 17);
        PortUiKit.MakeButton(p, "Bindings", 506f, 6f, WinW - 518f, 34f, "改键映射", () =>
        {
            _bindStage = 0;
            _bindOverlay.SetActive(true);
            RebuildBindings();
        }, false, false, 17);
        PortUiKit.MakeButton(p, "GesirEditor", 12f, 46f, WinW - 24f, 38f, "盖世风格 · 可视化键位编辑（拖动/缩放）", () =>
        {
            _collapsed = true;
            PortKeyMappingEditor.Open();
        }, true, false, 17);

        _keysContent = PortUiKit.MakeScrollView(p, "KeysScroll", 12f, 92f, WinW - 24f, 86f);

        // 选中按键编辑区
        PortUiKit.MakeImage(p, "EditorBg", 12f, 184f, WinW - 24f, BodyH - 190f, PortUiKit.Palette.ItemBg, new Color(1f, 0.99f, 0.96f, 1f));

        PortUiKit.MakeText(p, "NameLabel", 24f, 192f, 56f, 30f, "名称", 17, PortUiKit.Palette.Text, bold: true);
        _keyNameField = PortUiKit.MakeInput(p, "KeyName", 86f, 192f, WinW - 110f, 30f, "");
        _keyNameField.onEndEdit.AddListener(v =>
        {
            var d = FindDef(_selectedId);
            if (d != null) { d.label = string.IsNullOrWhiteSpace(v) ? d.label : v; RebuildKeys(); }
        });

        PortUiKit.MakeButton(p, "BindAction", 24f, 230f, 200f, 30f, "游戏动作", () => SetBindType(PortCustomKeys.BindAction), false, false, 17);
        PortUiKit.MakeButton(p, "BindCode", 232f, 230f, 200f, 30f, "键码", () => SetBindType(PortCustomKeys.BindKeyCode), false, false, 17);
        PortUiKit.MakeButton(p, "BindMouse", 440f, 230f, 200f, 30f, "鼠标", () => SetBindType(PortCustomKeys.BindMouse), false, false, 17);

        _pickerTitle = PortUiKit.MakeText(p, "PickerTitle", 24f, 266f, WinW - 48f, 22f, "选择动作 / 键码", 15, PortUiKit.Palette.AccentText, bold: true);
        _pickerArea = PortUiKit.Node(p, "PickerArea", 24f, 290f, WinW - 48f, 104f).transform;

        _radiusText = PortUiKit.MakeText(p, "RadiusLabel", 24f, 400f, 150f, 28f, "半径", 16);
        PortUiKit.MakeButton(p, "RadiusDown", 180f, 400f, 48f, 28f, "−", () => AdjustRadius(-0.005f), false, false, 18);
        PortUiKit.MakeButton(p, "RadiusUp", 234f, 400f, 48f, 28f, "+", () => AdjustRadius(0.005f), false, false, 18);
        _alphaText = PortUiKit.MakeText(p, "AlphaLabel", 310f, 400f, 170f, 28f, "透明度", 16);
        PortUiKit.MakeButton(p, "AlphaDown", 486f, 400f, 48f, 28f, "−", () => AdjustAlpha(-0.1f), false, false, 18);
        PortUiKit.MakeButton(p, "AlphaUp", 540f, 400f, 48f, 28f, "+", () => AdjustAlpha(0.1f), false, false, 18);

        PortUiKit.MakeButton(p, "CornerBtn", 24f, 434f, 200f, 32f, "角落", () =>
        {
            var d = FindDef(_selectedId);
            if (d == null) return;
            d.corner = d.corner == 0 ? 1 : 0;
            RebuildEditor();
        }, false, false, 16);
        PortUiKit.MakeButton(p, "HoldBtn", 232f, 434f, 200f, 32f, "按住", () =>
        {
            var d = FindDef(_selectedId);
            if (d == null) return;
            d.hold = !d.hold;
            RebuildEditor();
        }, false, false, 16);
        PortUiKit.MakeButton(p, "PlaceBtn", 440f, 434f, 200f, 32f, "点屏幕定位", () =>
        {
            if (string.IsNullOrEmpty(_selectedId)) return;
            _placingId = _selectedId;
            _placingWaitRelease = true;
            _placingReadyAt = Time.unscaledTime + 0.35f;
            SetStatus("松开手指后，再点工具箱外的屏幕位置定位按键", false);
        }, true, false, 16);

        // 改键映射覆盖层
        _bindOverlay = PortUiKit.Node(_root, "BindOverlay", 6f, BodyY, WinW - 12f, BodyH - 8f);
        var ov = _bindOverlay.GetComponent<RectTransform>();
        var ovImg = ov.gameObject.AddComponent<Image>();
        ovImg.sprite = PortUiKit.Palette.CardBg;
        ovImg.type = Image.Type.Sliced;
        ovImg.color = Color.white;
        _bindTitle = PortUiKit.MakeText(_bindOverlay.transform, "BindTitle", 14f, 8f, WinW - 120f, 30f, "键码 / 鼠标改键映射", 19,
            PortUiKit.Palette.AccentText, bold: true);
        PortUiKit.MakeButton(_bindOverlay.transform, "CloseBind", WinW - 100f, 8f, 80f, 30f, "返回", () => _bindOverlay.SetActive(false), false, false, 16);
        _bindContent = PortUiKit.MakeScrollView(_bindOverlay.transform, "BindList", 12f, 46f, WinW - 36f, BodyH - 62f);
        _bindOverlay.SetActive(false);
    }

    private void SwitchTab(int tab)
    {
        _tab = tab;
        _modsPanel.SetActive(tab == 0);
        _keysPanel.SetActive(tab == 1);
        _bindOverlay.SetActive(false);
        var b1 = _root.Find("TabMods");
        var b2 = _root.Find("TabKeys");
        if (b1 != null) b1.GetComponent<Image>().sprite = tab == 0 ? PortUiKit.Palette.BtnActive : PortUiKit.Palette.BtnNormal;
        if (b2 != null) b2.GetComponent<Image>().sprite = tab == 1 ? PortUiKit.Palette.BtnActive : PortUiKit.Palette.BtnNormal;
        if (tab == 0) RebuildCandidates();
        else { RebuildKeys(); RebuildEditor(); }
    }

    private void SetBindType(int type)
    {
        var d = FindDef(_selectedId);
        if (d == null) { SetStatus("请先选中一个按键", true); return; }
        d.bindType = type;
        _actionPage = 0;
        _keyPage = 0;
        RebuildEditor();
        RebuildKeys();
    }

    private void AdjustRadius(float delta)
    {
        var d = FindDef(_selectedId);
        if (d == null) return;
        d.r = Mathf.Clamp(d.r + delta, 0.024f, 0.100f);
        PortCustomKeys.Save(_cfg);
        ApplyHud();
        RebuildEditor();
    }

    private void AdjustAlpha(float delta)
    {
        var d = FindDef(_selectedId);
        if (d == null) return;
        d.alpha = Mathf.Clamp(d.alpha + delta, 0.20f, 1f);
        PortCustomKeys.Save(_cfg);
        ApplyHud();
        RebuildEditor();
    }

    // ================================================================ 列表刷新

    private void RebuildInstalled()
    {
        PortUiKit.ClearChildren(_installedContent);
        string[] installed = new string[0];
        try
        {
            if (Directory.Exists(ModRuntime.InstalledDirectory))
                installed = Directory.GetDirectories(ModRuntime.InstalledDirectory);
        }
        catch { }
        if (installed.Length == 0)
            PortUiKit.MakeText(_installedContent, "Empty", 8f, 10f, 560f, 28f, "  暂无导入模组", 16, PortUiKit.Palette.Text);

        float w = _installedContent.GetComponent<RectTransform>().sizeDelta.x;
        for (int i = 0; i < installed.Length; i++)
        {
            string dir = installed[i];
            float y = i * 38f;
            var row = PortUiKit.Node(_installedContent, "Row" + i, 0f, y, w, 36f);
            PortUiKit.MakeImage(row.transform, "Bg", 0f, 1f, w, 34f, PortUiKit.Palette.ItemBg, Color.white);
            string name = Path.GetFileName(dir);
            try
            {
                var mf = JsonUtility.FromJson<SimpleManifest>(File.ReadAllText(Path.Combine(dir, "mod.json")));
                if (mf != null && !string.IsNullOrEmpty(mf.name)) name = mf.name + "  [" + mf.id + "]";
            }
            catch { }
            PortUiKit.MakeText(row.transform, "Name", 10f, 2f, w - 86f, 32f, name, 16, PortUiKit.Palette.Text, TextAnchor.MiddleLeft, false, true);
            string captured = dir;
            PortUiKit.MakeButton(row.transform, "Del", w - 78f, 3f, 72f, 30f, "删除", () => DeleteImported(captured), false, true, 16);
        }
        _installedContent.GetComponent<RectTransform>().sizeDelta =
            new Vector2(w, Mathf.Max(38f, installed.Length * 38f + 4f));
    }

    private void RebuildCandidates()
    {
        PortUiKit.ClearChildren(_candidatesContent);
        if (!_scanned)
            PortUiKit.MakeText(_candidatesContent, "Empty", 8f, 10f, 560f, 28f, "  点「扫描」查找电脑版模组压缩包", 16, PortUiKit.Palette.Text);
        else if (_candidates.Count == 0)
            PortUiKit.MakeText(_candidatesContent, "Empty", 8f, 10f, 560f, 28f, "  未找到候选，可在下方手动输入路径", 16, PortUiKit.Palette.Text);

        float w = _candidatesContent.GetComponent<RectTransform>().sizeDelta.x;
        for (int i = 0; i < _candidates.Count; i++)
        {
            Candidate c = _candidates[i];
            float y = i * 38f;
            var row = PortUiKit.Node(_candidatesContent, "Row" + i, 0f, y, w, 36f);
            PortUiKit.MakeImage(row.transform, "Bg", 0f, 1f, w, 34f, PortUiKit.Palette.ItemBg, Color.white);
            string tag = c.HasDll ? "[DLL] " : "[JSON] ";
            PortUiKit.MakeText(row.transform, "Name", 10f, 2f, w - 86f, 32f, tag + c.Label, 16, PortUiKit.Palette.Text, TextAnchor.MiddleLeft, false, true);
            string captured = c.Path;
            PortUiKit.MakeButton(row.transform, "Import", w - 78f, 3f, 72f, 30f, "导入", () => ImportFrom(captured), true, false, 16);
        }
        _candidatesContent.GetComponent<RectTransform>().sizeDelta =
            new Vector2(w, Mathf.Max(38f, _candidates.Count * 38f + 4f));
    }

    private void RebuildKeys()
    {
        PortUiKit.ClearChildren(_keysContent);
        if (_cfg == null || _cfg.keys == null || _cfg.keys.Count == 0)
        {
            PortUiKit.MakeText(_keysContent, "Empty", 8f, 10f, 560f, 28f,
                "  暂无自定义按键，点上方「+ 新增按键」添加", 16, PortUiKit.Palette.Text);
            return;
        }
        float w = _keysContent.GetComponent<RectTransform>().sizeDelta.x;
        for (int i = 0; i < _cfg.keys.Count; i++)
        {
            var d = _cfg.keys[i];
            if (d == null) continue;
            float y = i * 40f;
            var row = PortUiKit.Node(_keysContent, "Row" + i, 0f, y, w, 38f);
            bool sel = d.id == _selectedId;
            PortUiKit.MakeImage(row.transform, "Bg", 0f, 1f, w, 36f,
                sel ? PortUiKit.Palette.BtnActive : PortUiKit.Palette.ItemBg, Color.white);
            string capturedId = d.id;
            PortUiKit.MakeButton(row.transform, "Pick", 4f, 3f, w - 118f, 32f,
                (sel ? "▶ " : "  ") + d.label + "  " + PortCustomKeys.Describe(d),
                () => { _selectedId = capturedId; RebuildKeys(); RebuildEditor(); }, sel, false, 15);
            PortUiKit.MakeButton(row.transform, "Vis", w - 110f, 3f, 48f, 32f, d.visible ? "显" : "隐", () =>
            {
                d.visible = !d.visible;
                PortCustomKeys.Save(_cfg);
                ApplyHud();
                RebuildKeys();
            }, false, false, 15);
            if (!d.builtIn)
                PortUiKit.MakeButton(row.transform, "Del", w - 58f, 3f, 52f, 32f, "删", () =>
                {
                    _cfg.keys.Remove(d);
                    if (_selectedId == d.id) _selectedId = "";
                    PortCustomKeys.Save(_cfg);
                    ApplyHud();
                    RebuildKeys();
                    RebuildEditor();
                }, false, true, 15);
        }
        _keysContent.GetComponent<RectTransform>().sizeDelta =
            new Vector2(w, Mathf.Max(38f, _cfg.keys.Count * 40f + 4f));
    }

    private void RebuildEditor()
    {
        var d = FindDef(_selectedId);
        var p = _keysPanel.transform;
        _keyNameField.text = d != null ? d.label : "";
        _radiusText.text = d != null ? "半径 " + d.r.ToString("F3") : "半径 —";
        _alphaText.text = d != null ? "透明度 " + d.alpha.ToString("F2") : "透明度 —";
        var corner = p.Find("CornerBtn");
        if (corner != null) corner.GetComponentInChildren<Text>().text = d == null ? "角落" : (d.corner == 0 ? "角落:右下" : "角落:右上");
        var hold = p.Find("HoldBtn");
        if (hold != null) hold.GetComponentInChildren<Text>().text = d == null ? "按住" : (d.hold ? "按住:开" : "按住:关");
        SetButtonActive(p.Find("BindAction"), d != null && d.bindType == PortCustomKeys.BindAction);
        SetButtonActive(p.Find("BindCode"), d != null && d.bindType == PortCustomKeys.BindKeyCode);
        SetButtonActive(p.Find("BindMouse"), d != null && d.bindType == PortCustomKeys.BindMouse);

        PortUiKit.ClearChildren(_pickerArea);
        if (d == null)
        {
            _pickerTitle.text = "选中一个按键后，在这里调整绑定、大小、透明度与位置";
            return;
        }
        float w = _pickerArea.GetComponent<RectTransform>().sizeDelta.x;

        if (d.bindType == PortCustomKeys.BindAction)
        {
            string[] names = PortCustomKeys.ActionNames;
            int per = 12;
            int maxPage = Mathf.Max(0, (names.Length - 1) / per);
            _actionPage = Mathf.Clamp(_actionPage, 0, maxPage);
            _pickerTitle.text = "游戏动作（第 " + (_actionPage + 1) + "/" + (maxPage + 1) + " 页）";
            float bw = (w - 50f) / 4f;
            for (int i = _actionPage * per; i < Mathf.Min(names.Length, (_actionPage + 1) * per); i++)
            {
                int col = (i - _actionPage * per) % 4;
                int row = (i - _actionPage * per) / 4;
                string act = names[i];
                PortUiKit.MakeButton(_pickerArea, "A" + i, col * (bw + 4f), row * 34f, bw, 30f,
                    PortCustomKeys.ActionChinese(act), () => { d.action = act; RebuildKeys(); RebuildEditor(); },
                    d.action == act, false, 14);
            }
            if (_actionPage > 0) PortUiKit.MakeButton(_pickerArea, "Prev", w - 42f, 4f, 40f, 30f, "◀", () => { _actionPage--; RebuildEditor(); }, false, false, 15);
            if (_actionPage < maxPage) PortUiKit.MakeButton(_pickerArea, "Next", w - 42f, 44f, 40f, 30f, "▶", () => { _actionPage++; RebuildEditor(); }, false, false, 15);
        }
        else if (d.bindType == PortCustomKeys.BindKeyCode)
        {
            var keys = PortCustomKeys.KeyCodes;
            int per = 16;
            int maxPage = Mathf.Max(0, (keys.Length - 1) / per);
            _keyPage = Mathf.Clamp(_keyPage, 0, maxPage);
            _pickerTitle.text = "键码（第 " + (_keyPage + 1) + "/" + (maxPage + 1) + " 页）";
            float bw = (w - 50f) / 4f;
            for (int i = _keyPage * per; i < Mathf.Min(keys.Length, (_keyPage + 1) * per); i++)
            {
                int col = (i - _keyPage * per) % 4;
                int row = (i - _keyPage * per) / 4;
                int code = (int)keys[i];
                PortUiKit.MakeButton(_pickerArea, "K" + i, col * (bw + 4f), row * 26f, bw, 24f,
                    PortCustomKeys.KeyLabel(keys[i]), () => { d.keyCode = code; RebuildKeys(); RebuildEditor(); },
                    d.keyCode == code, false, 12);
            }
            if (_keyPage > 0) PortUiKit.MakeButton(_pickerArea, "Prev", w - 42f, 4f, 40f, 30f, "◀", () => { _keyPage--; RebuildEditor(); }, false, false, 15);
            if (_keyPage < maxPage) PortUiKit.MakeButton(_pickerArea, "Next", w - 42f, 44f, 40f, 30f, "▶", () => { _keyPage++; RebuildEditor(); }, false, false, 15);
        }
        else
        {
            _pickerTitle.text = "鼠标按键";
            string[] labels = { "鼠标左键 (Mouse0)", "鼠标右键 (Mouse1)", "鼠标中键 (Mouse2)" };
            float bw = (w - 8f) / 3f;
            for (int i = 0; i < labels.Length; i++)
            {
                int btn = i;
                PortUiKit.MakeButton(_pickerArea, "M" + i, i * (bw + 4f), 6f, bw, 34f, labels[i],
                    () => { d.mouseButton = btn; RebuildKeys(); RebuildEditor(); }, d.mouseButton == btn, false, 15);
            }
        }
    }

    private static void SetButtonActive(Transform t, bool active)
    {
        if (t == null) return;
        var img = t.GetComponent<Image>();
        if (img != null) img.sprite = active ? PortUiKit.Palette.BtnActive : PortUiKit.Palette.BtnNormal;
        var txt = t.GetComponentInChildren<Text>();
        if (txt != null) txt.color = active ? PortUiKit.Palette.AccentText : PortUiKit.Palette.Text;
    }

    private void RebuildBindings()
    {
        PortUiKit.ClearChildren(_bindContent);
        _bindTitle.text = _bindStage == 0 ? "键码 / 鼠标改键映射"
            : (_bindStage == 1 ? "选择要映射的键码 / 鼠标" : "选择映射到的游戏动作");
        float w = _bindContent.GetComponent<RectTransform>().sizeDelta.x;
        float y = 4f;

        if (_bindStage == 0)
        {
            for (int i = 0; i < _cfg.bindings.Count; i++)
            {
                var b = _cfg.bindings[i];
                if (b == null) continue;
                string keyName = b.bindType == PortCustomKeys.BindMouse
                    ? ("鼠标" + (b.code == 0 ? "左" : (b.code == 1 ? "右" : "中")))
                    : PortCustomKeys.KeyLabel(b.code);
                PortUiKit.MakeText(_bindContent, "K" + i, 6f, y, 140f, 32f, keyName + " →", 16, PortUiKit.Palette.Text);
                PortUiKit.MakeButton(_bindContent, "A" + i, 150f, y, w - 232f, 32f, PortCustomKeys.ActionChinese(b.action), () =>
                {
                    _bindType = b.bindType;
                    _bindCode = b.code;
                    _bindStage = 2;
                    RebuildBindings();
                }, false, false, 16);
                PortUiKit.MakeButton(_bindContent, "D" + i, w - 74f, y, 68f, 32f, "删除", () =>
                {
                    _cfg.bindings.Remove(b);
                    PortCustomKeys.Save(_cfg);
                    ApplyHud();
                    RebuildBindings();
                }, false, true, 15);
                y += 36f;
            }
            PortUiKit.MakeButton(_bindContent, "AddKey", 6f, y + 8f, 220f, 34f, "+ 添加键码映射", () => { _bindStage = 1; _bindType = PortCustomKeys.BindKeyCode; RebuildBindings(); }, true, false, 16);
            PortUiKit.MakeButton(_bindContent, "AddMouse", 234f, y + 8f, 220f, 34f, "+ 添加鼠标映射", () => { _bindStage = 1; _bindType = PortCustomKeys.BindMouse; RebuildBindings(); }, true, false, 16);
            y += 48f;
        }
        else if (_bindStage == 1)
        {
            if (_bindType == PortCustomKeys.BindMouse)
            {
                string[] labels = { "鼠标左键", "鼠标右键", "鼠标中键" };
                for (int i = 0; i < labels.Length; i++)
                {
                    int code = i;
                    PortUiKit.MakeButton(_bindContent, "M" + i, 6f, y, 200f, 34f, labels[i], () =>
                    {
                        _bindType = PortCustomKeys.BindMouse;
                        _bindCode = code;
                        _bindStage = 2;
                        RebuildBindings();
                    }, false, false, 16);
                    y += 38f;
                }
            }
            else
            {
                var keys = PortCustomKeys.KeyCodes;
                int per = 24;
                int maxPage = Mathf.Max(0, (keys.Length - 1) / per);
                _keyPage = Mathf.Clamp(_keyPage, 0, maxPage);
                float bw = (w - 50f) / 4f;
                for (int i = _keyPage * per; i < Mathf.Min(keys.Length, (_keyPage + 1) * per); i++)
                {
                    int col = (i - _keyPage * per) % 4;
                    int row = (i - _keyPage * per) / 4;
                    int code = (int)keys[i];
                    PortUiKit.MakeButton(_bindContent, "K" + i, col * (bw + 4f), y + row * 30f, bw, 28f, PortCustomKeys.KeyLabel(keys[i]), () =>
                    {
                        _bindType = PortCustomKeys.BindKeyCode;
                        _bindCode = code;
                        _bindStage = 2;
                        RebuildBindings();
                    }, false, false, 13);
                }
                y += 8 * 30f + 6f;
                if (_keyPage > 0) PortUiKit.MakeButton(_bindContent, "Prev", 6f, y, 90f, 32f, "◀ 上一页", () => { _keyPage--; RebuildBindings(); }, false, false, 15);
                if (_keyPage < maxPage) PortUiKit.MakeButton(_bindContent, "Next", 104f, y, 90f, 32f, "下一页 ▶", () => { _keyPage++; RebuildBindings(); }, false, false, 15);
                y += 38f;
            }
            PortUiKit.MakeButton(_bindContent, "Cancel", w - 100f, 4f, 94f, 32f, "取消", () => { _bindStage = 0; RebuildBindings(); }, false, false, 15);
        }
        else
        {
            string[] names = PortCustomKeys.ActionNames;
            float bw = (w - 8f) / 3f;
            for (int i = 0; i < names.Length; i += 3)
            {
                for (int j = i; j < Mathf.Min(names.Length, i + 3); j++)
                {
                    string act = names[j];
                    PortUiKit.MakeButton(_bindContent, "A" + j, (j - i) * (bw + 4f), y, bw, 32f,
                        PortCustomKeys.ActionChinese(act), () =>
                        {
                            PortKeyBinding found = null;
                            for (int k = 0; k < _cfg.bindings.Count; k++)
                            {
                                var q = _cfg.bindings[k];
                                if (q != null && q.bindType == _bindType && q.code == _bindCode) { found = q; break; }
                            }
                            if (found == null) { found = new PortKeyBinding { bindType = _bindType, code = _bindCode }; _cfg.bindings.Add(found); }
                            found.action = act;
                            PortCustomKeys.Save(_cfg);
                            ApplyHud();
                            _bindStage = 0;
                            RebuildBindings();
                            SetStatus("已保存改键映射并生效", false);
                        }, false, false, 14);
                }
                y += 36f;
            }
        }
        _bindContent.GetComponent<RectTransform>().sizeDelta = new Vector2(w, Mathf.Max(40f, y + 8f));
    }

    // ================================================================ 模组扫描与导入

    private void ScanCandidates()
    {
        _candidates.Clear();
        var roots = new List<string>
        {
            "/sdcard/Download/WorstClassEvermod",
            "/storage/emulated/0/Download/WorstClassEvermod",
            "/sdcard/Download",
            "/storage/emulated/0/Download",
            "/sdcard/Documents",
            "/sdcard",
            Application.persistentDataPath
        };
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
        _scanned = true;
    }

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

    [Serializable]
    private sealed class SimpleManifest
    {
        public string id;
        public string name;
        public string version = "1.3.0";
        public string description;
        public int apiVersion = 1;
    }

    private void ImportFrom(string source)
    {
        if (string.IsNullOrEmpty(source)) { SetStatus("请先选择文件或输入路径", true); return; }
        try
        {
            bool isZip = source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase);
            string jsonText = null;
            var overrides = new List<KeyValuePair<string, byte[]>>();
            var extra = new List<KeyValuePair<string, byte[]>>();

            if (isZip)
            {
                if (!File.Exists(source)) { SetStatus("文件不存在: " + source, true); return; }
                using (var fs = File.OpenRead(source))
                using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
                {
                    ZipArchiveEntry manifestEntry = null;
                    string prefix = "";
                    foreach (var e in zip.Entries)
                    {
                        string n = e.FullName.Replace('\\', '/');
                        string f = Path.GetFileName(n);
                        if (f.Equals("mod.json", StringComparison.OrdinalIgnoreCase))
                        {
                            manifestEntry = e;
                            prefix = n.Substring(0, n.Length - f.Length);
                            break;
                        }
                    }
                    if (manifestEntry == null) { SetStatus("压缩包内找不到 mod.json", true); return; }
                    using (var sr = new StreamReader(manifestEntry.Open(), Encoding.UTF8, true)) jsonText = sr.ReadToEnd();

                    foreach (var e in zip.Entries)
                    {
                        string n = e.FullName.Replace('\\', '/');
                        string rel = !string.IsNullOrEmpty(prefix) && n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                            ? n.Substring(prefix.Length) : n;
                        string fileName = Path.GetFileName(rel);
                        if (string.IsNullOrEmpty(fileName) || fileName.Equals("mod.json", StringComparison.OrdinalIgnoreCase)) continue;
                        string target = MapOverrideName(rel);
                        string extraName = IsExtraFile(fileName) ? fileName : null;
                        if (target == null && extraName == null) continue;
                        if (overrides.Count >= 32 && target != null) continue;
                        using (var ms = new MemoryStream())
                        {
                            using (var es = e.Open()) es.CopyTo(ms);
                            if (ms.Length > 8L * 1024 * 1024) continue;
                            if (target != null) overrides.Add(new KeyValuePair<string, byte[]>(target, ms.ToArray()));
                            else extra.Add(new KeyValuePair<string, byte[]>(extraName, ms.ToArray()));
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
                string[] files = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
                for (int i = 0; i < files.Length && (overrides.Count < 32 || extra.Count < 4); i++)
                {
                    string rel = Path.GetRelativePath(source, files[i]).Replace('\\', '/');
                    string fileName = Path.GetFileName(rel);
                    if (fileName.Equals("mod.json", StringComparison.OrdinalIgnoreCase)) continue;
                    string target = MapOverrideName(rel);
                    string extraName = IsExtraFile(fileName) ? fileName : null;
                    if (target == null && extraName == null) continue;
                    var fi = new FileInfo(files[i]);
                    if (fi.Length > 8L * 1024 * 1024) continue;
                    if (target != null) overrides.Add(new KeyValuePair<string, byte[]>(target, File.ReadAllBytes(files[i])));
                    else extra.Add(new KeyValuePair<string, byte[]>(extraName, File.ReadAllBytes(files[i])));
                }
            }

            if (overrides.Count == 0 && extra.Count == 0)
            {
                SetStatus("未找到 JSON 数值覆盖表或补丁文件；纯 DLL 模组请先用独立「DLL 模组转换器」转换", true);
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
                description = "安卓导入：" + overrides.Count + " 个配置表" + (extra.Count > 0 ? " + 常量补丁规则" : "")
            };
            File.WriteAllText(Path.Combine(targetDir, "mod.json"), JsonUtility.ToJson(simple, true), new UTF8Encoding(false));
            for (int i = 0; i < overrides.Count; i++)
                File.WriteAllBytes(Path.Combine(cfgDir, overrides[i].Key), overrides[i].Value);
            for (int i = 0; i < extra.Count; i++)
                File.WriteAllBytes(Path.Combine(targetDir, extra[i].Key), extra[i].Value);

            var check = ModCatalog.ReadPackage(targetDir);
            if (!string.IsNullOrEmpty(check.Error))
            {
                try { Directory.Delete(targetDir, true); } catch { }
                SetStatus("校验失败：" + check.Error, true);
                return;
            }
            ModRuntime.RefreshCatalog();
            RebuildInstalled();
            // 事件驱动刷新 IL/常量补丁，取代原先每 3/6 秒的定时目录轮询
            PortDllVm.NotifyModsChanged();
            PortDllPatchRunner.NotifyModsChanged();
            SetStatus("已导入「" + name + "」：" + overrides.Count + " 个配置表"
                + (extra.Count > 0 ? " + " + extra.Count + " 个补丁文件" : "")
                + "；请勾选后重启游戏生效", false);
        }
        catch (Exception ex)
        {
            SetStatus("导入失败：" + ex.GetType().Name + " " + ex.Message, true);
        }
    }

    private static bool IsExtraFile(string fileName)
    {
        return fileName.Equals("port-patches.json", StringComparison.OrdinalIgnoreCase)
            || fileName.Equals("port-il.json", StringComparison.OrdinalIgnoreCase)
            || fileName.Equals("port-convert-report.txt", StringComparison.OrdinalIgnoreCase);
    }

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
            RebuildInstalled();
            PortDllVm.NotifyModsChanged();
            PortDllPatchRunner.NotifyModsChanged();
            SetStatus("已删除导入模组：" + id, false);
        }
        catch (Exception ex)
        {
            SetStatus("删除失败：" + ex.Message, true);
        }
    }

    private void SetStatus(string text, bool error)
    {
        _status = text;
        _statusError = error;
        if (_statusText != null)
        {
            _statusText.text = _status;
            _statusText.color = error ? new Color(0.72f, 0.20f, 0.17f, 1f) : new Color(0.22f, 0.44f, 0.24f, 1f);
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

    /// <summary>盖世风格键位编辑保存后同步悬浮窗内的按键列表与 HUD。</summary>
    public static void RefreshKeysUi()
    {
        if (s_Instance == null) return;
        try
        {
            s_Instance._cfg = PortCustomKeys.Load();
            s_Instance._selectedId = "";
            s_Instance.RebuildKeys();
            ApplyHud();
        }
        catch { }
    }

    /// <summary>全屏键位编辑关闭后恢复悬浮工具箱并刷新按键页。</summary>
    public static void NotifyEditorClosed()
    {
        if (s_Instance == null) return;
        s_Instance._collapsed = false;
        RefreshKeysUi();
    }

    // ================================================================ 拖拽

    private Vector2 ClampPos(Vector2 p)
    {
        Vector2 half = new Vector2(WinW * 0.5f, WinH * 0.5f);
        return new Vector2(Mathf.Clamp(p.x, half.x + 4f, RefW - half.x - 4f),
                           Mathf.Clamp(p.y, -RefH * 0.5f + half.y + 4f, RefH * 0.5f - half.y - 4f));
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.pointerPress != _titleDragGo) return;
        _dragging = true;
        _dragStart = eventData.position;
        _rootStart = _root.anchoredPosition;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!_dragging || _canvas == null) return;
        Vector2 delta = (eventData.position - _dragStart) / Mathf.Max(0.01f, _canvas.scaleFactor);
        _root.anchoredPosition = ClampPos(_rootStart + delta);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        _dragging = false;
    }
}
