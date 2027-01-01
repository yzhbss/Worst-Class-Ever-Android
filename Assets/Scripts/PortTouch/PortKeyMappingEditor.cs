using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 盖世游戏风格的自定义键位编辑器：
///  · 全屏可视化映射层：所有按键/摇杆直接显示在游戏画面位置，手指拖动即改位置、拖右下角手柄即改大小；
///  · 双击按键弹出属性栏：名称、绑定（动作/键码/鼠标）、触发方式（单击/长按/连发）、大小、透明度、角落、显隐、删除；
///  · 左侧工具栏：三套方案切换、新增按键/方向键、右侧视角摇杆开关、恢复推荐、网格开关、保存应用；
///  · 编辑期间屏蔽游戏 HUD 输入，保存后即时生效。不依赖 IMGUI，纯自写 UGUI。
/// </summary>
public class PortKeyMappingEditor : MonoBehaviour
{
    private const float RefW = 1280f;
    private const float RefH = 720f;
    private const float ToolW = 168f;
    private const float PropW = 286f;
    private const float TopH = 52f;

    private static PortKeyMappingEditor s_Instance;

    private int _profile;
    private PortCustomKeyConfig _cfg;
    private Canvas _keyCanvas, _panelCanvas;
    private RectTransform _stage;          // 预览舞台：按键层缩进到工具栏/属性栏之间的空闲区域
    private float _stageScale = 1f;
    private Vector2 _stageOffset;
    private float _freeLeft, _freeRight, _freeTop;
    private float _panelW = RefW, _panelH = RefH;
    private float _lastW, _lastH;
    private RectTransform _keyRoot, _panelRoot, _gridRoot, _propArea;
    private Text _statusText, _titleText;
    private bool _showGrid = true;
    private int _actionPage;
    private readonly List<KeyItem> _items = new List<KeyItem>();
    private readonly Dictionary<int, Drag> _drags = new Dictionary<int, Drag>();
    private KeyItem _selected;

    private CanvasGroup _gamePanelGroup;
    private float _gamePanelAlpha;
    private bool _gamePanelInteractable;
    private bool _gamePanelBlocks;
    private bool _gamePanelHidden;

    private static readonly Color BtnFill = new Color(0.09f, 0.14f, 0.21f, 0.97f);
    private static readonly Color BtnBorder = new Color(0.27f, 0.42f, 0.56f, 0.92f);
    private static readonly Color BtnActiveFill = new Color(0.12f, 0.38f, 0.60f, 0.99f);
    private static readonly Color BtnActiveBorder = new Color(0.55f, 0.86f, 1f, 0.98f);
    private static readonly Color BtnDangerFill = new Color(0.40f, 0.10f, 0.12f, 0.97f);
    private static readonly Color BtnDangerBorder = new Color(0.95f, 0.42f, 0.38f, 0.95f);

    private class KeyItem
    {
        public PortCustomKeyDef def;
        public int kind;                 // 0=按钮 1=移动摇杆 2=右侧视角摇杆
        public RectTransform rt;
        public Image ring, fill, handle;
        public Text label;
        public Vector2 center;
        public float size;
        public float lastTap = -10f;
    }

    private class Drag
    {
        public KeyItem item;
        public bool scale;
        public Vector2 start;
        public bool moved;
        public float downTime;
    }

    public static bool IsOpen { get { return s_Instance != null; } }

    public static void Open()
    {
        if (s_Instance != null) return;
        var go = new GameObject("PortKeyMappingEditor", typeof(RectTransform));
        UnityEngine.Object.DontDestroyOnLoad(go);
        s_Instance = go.AddComponent<PortKeyMappingEditor>();
        s_Instance.Init();
    }

    public static void Close()
    {
        if (s_Instance != null) s_Instance.CloseInternal();
    }

    private void Init()
    {
        _profile = PortCustomKeys.ActiveProfile;
        _cfg = PortCustomKeys.Load(_profile);
        TouchInputBridge.ReleaseAll();
        HideGameModPanel();
        TouchHud.EditorActive = true;
        BuildKeyLayer();
        BuildPanelLayer();
        _lastW = Screen.width;
        _lastH = Screen.height;
        RebuildItems();
        RebuildToolbar();
        RebuildProperties();
        SetStatus("直接拖动按键调整位置，拖右下角小圆缩放，双击打开属性", false);
    }

    private void OnDestroy()
    {
        TouchHud.EditorActive = false;
        RestoreGameModPanel();
        if (s_Instance == this) s_Instance = null;
    }

    private void CloseInternal()
    {
        SaveCurrent();
        RestoreGameModPanel();
        Destroy(gameObject);
        TouchHud.EditorActive = false;
        TouchHud.ReloadCustomKeys();
        PortModFloatWindow.NotifyEditorClosed();
    }

    // 编辑期间临时隐藏游戏原生模组页，避免透出后面的白色页面，退出编辑后原样恢复。
    private void HideGameModPanel()
    {
        try
        {
            UIModPanelView panel = UnityEngine.Object.FindObjectOfType<UIModPanelView>();
            if (panel == null) return;
            var cg = panel.GetComponent<CanvasGroup>();
            if (cg == null) cg = panel.gameObject.AddComponent<CanvasGroup>();
            _gamePanelGroup = cg;
            _gamePanelAlpha = cg.alpha;
            _gamePanelInteractable = cg.interactable;
            _gamePanelBlocks = cg.blocksRaycasts;
            cg.alpha = 0f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
            _gamePanelHidden = true;
        }
        catch { }
    }

    private void RestoreGameModPanel()
    {
        if (!_gamePanelHidden || _gamePanelGroup == null) return;
        try
        {
            _gamePanelGroup.alpha = _gamePanelAlpha;
            _gamePanelGroup.interactable = _gamePanelInteractable;
            _gamePanelGroup.blocksRaycasts = _gamePanelBlocks;
        }
        catch { }
        _gamePanelGroup = null;
        _gamePanelHidden = false;
    }

    private void SaveCurrent()
    {
        if (_cfg == null) return;
        PortCustomKeys.Save(_cfg, _profile);
    }

    // ============================================================ 两层 Canvas

    private void BuildKeyLayer()
    {
        var go = new GameObject("KeyMapLayer", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        _keyCanvas = go.GetComponent<Canvas>();
        _keyCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _keyCanvas.sortingOrder = 9800;
        _keyRoot = go.GetComponent<RectTransform>();

        var stageGo = new GameObject("Stage", typeof(RectTransform));
        stageGo.transform.SetParent(go.transform, false);
        _stage = stageGo.GetComponent<RectTransform>();

        var bg = PortUiKit.MakeImage(_stage, "Backdrop", 0f, 0f, Screen.width, Screen.height,
            PortUiKit.RoundedSprite("ke_blank", Color.white, Color.clear, 4, 0, 0), new Color(0.02f, 0.04f, 0.07f, 0.80f));
        bg.raycastTarget = true;
        bg.GetComponent<RectTransform>().anchorMin = Vector2.zero;
        bg.GetComponent<RectTransform>().anchorMax = Vector2.zero;
        bg.GetComponent<RectTransform>().pivot = Vector2.zero;

        _gridRoot = PortUiKit.Node(_stage, "Grid", 0f, 0f, Screen.width, Screen.height).GetComponent<RectTransform>();
        _gridRoot.anchorMin = _gridRoot.anchorMax = Vector2.zero;
        _gridRoot.pivot = Vector2.zero;
        RebuildGrid();
        LayoutStage();
    }

    // 把按键层（虚拟坐标 = 屏幕像素坐标）等比缩放并居中放入侧栏之间的空闲区域，
    // 这样右侧按键不会再被属性面板压住，也就不存在“点不到”。
    private void LayoutStage()
    {
        if (_stage == null) return;
        float ps = Mathf.Min(Screen.width / RefW, Screen.height / RefH);
        if (ps <= 0.0001f) ps = 1f;
        _freeLeft = ToolW * ps;
        _freeRight = Mathf.Max(_freeLeft + 40f, Screen.width - PropW * ps);
        _freeTop = TopH * ps;
        float freeW = Mathf.Max(40f, _freeRight - _freeLeft);
        float freeH = Mathf.Max(40f, Screen.height - _freeTop);
        float scale = Mathf.Min(freeW / Mathf.Max(1f, Screen.width), freeH / Mathf.Max(1f, Screen.height));
        if (scale <= 0.0001f) scale = 1f;
        _stageScale = scale;
        _stageOffset = new Vector2(_freeLeft + (freeW - Screen.width * scale) * 0.5f,
            (freeH - Screen.height * scale) * 0.5f);
        _stage.anchorMin = _stage.anchorMax = Vector2.zero;
        _stage.pivot = Vector2.zero;
        _stage.sizeDelta = new Vector2(Screen.width, Screen.height);
        _stage.localScale = new Vector3(scale, scale, 1f);
        _stage.anchoredPosition = _stageOffset;
    }

    private Vector2 ToVirtual(Vector2 screenPos)
    {
        if (_stageScale <= 0.0001f) return screenPos;
        return new Vector2((screenPos.x - _stageOffset.x) / _stageScale,
            (screenPos.y - _stageOffset.y) / _stageScale);
    }

    private void RebuildGrid()
    {
        if (_gridRoot == null) return;
        for (int i = _gridRoot.childCount - 1; i >= 0; i--) Destroy(_gridRoot.GetChild(i).gameObject);
        if (!_showGrid) return;
        Sprite line = PortUiKit.RoundedSprite("ke_grid", new Color(0.60f, 0.78f, 0.95f, 0.16f), Color.clear, 4, 0, 0);
        float step = Mathf.Max(40f, Mathf.Min(Screen.width, Screen.height) / 14f);
        int cols = Mathf.CeilToInt(Screen.width / step);
        int rows = Mathf.CeilToInt(Screen.height / step);
        for (int c = 1; c < cols; c++)
        {
            var img = PortUiKit.MakeImage(_gridRoot, "V" + c, c * step, 0f, 1f, Screen.height, line, Color.white);
            img.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            img.GetComponent<RectTransform>().anchorMax = Vector2.zero;
            img.GetComponent<RectTransform>().pivot = Vector2.zero;
        }
        for (int r = 1; r < rows; r++)
        {
            var img = PortUiKit.MakeImage(_gridRoot, "H" + r, 0f, r * step, Screen.width, 1f, line, Color.white);
            img.GetComponent<RectTransform>().anchorMin = Vector2.zero;
            img.GetComponent<RectTransform>().anchorMax = Vector2.zero;
            img.GetComponent<RectTransform>().pivot = Vector2.zero;
        }
    }

    private void BuildPanelLayer()
    {
        var go = new GameObject("KeyMapPanels", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.transform.SetParent(transform, false);
        _panelCanvas = go.GetComponent<Canvas>();
        _panelCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _panelCanvas.sortingOrder = 9850;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(RefW, RefH);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.matchWidthOrHeight = 0.5f;
        _panelRoot = go.GetComponent<RectTransform>();
        float ps = Mathf.Max(0.0001f, Mathf.Min(Screen.width / RefW, Screen.height / RefH));
        _panelW = Screen.width / ps;
        _panelH = Screen.height / ps;

        PortUiKit.MakeImage(_panelRoot, "TopBg", 0f, 0f, _panelW, TopH,
            PortUiKit.RoundedSprite("ke_top", new Color(0.05f, 0.08f, 0.13f, 0.98f), new Color(0.20f, 0.32f, 0.44f, 0.9f)), Color.white).raycastTarget = true;
        _titleText = PortUiKit.MakeText(_panelRoot, "Title", 16f, 8f, 420f, 36f,
            "键位编辑 · 盖世风格", 22, new Color(0.70f, 0.90f, 1f, 1f), TextAnchor.MiddleLeft, true);
        _statusText = PortUiKit.MakeText(_panelRoot, "Status", 440f, 10f, _panelW - 620f, 32f, "", 15,
            new Color(0.82f, 0.90f, 0.98f, 1f), TextAnchor.MiddleLeft);
        DarkButton(_panelRoot, "SaveExit", _panelW - 190f, 9f, 176f, 34f, "保存并应用", () => CloseInternal(), true, false, 17);

        PortUiKit.MakeImage(_panelRoot, "ToolBg", 0f, TopH, ToolW, _panelH - TopH,
            PortUiKit.RoundedSprite("ke_tool", new Color(0.05f, 0.08f, 0.13f, 0.97f), new Color(0.18f, 0.28f, 0.38f, 0.85f)), Color.white).raycastTarget = true;
        PortUiKit.MakeText(_panelRoot, "ToolTitle", 10f, TopH + 8f, ToolW - 20f, 28f, "工具箱", 17,
            new Color(0.68f, 0.88f, 0.98f, 1f), TextAnchor.MiddleLeft, true);
    }

    private void SetStatus(string text, bool error)
    {
        if (_statusText != null)
        {
            _statusText.text = text ?? "";
            _statusText.color = error ? new Color(1f, 0.55f, 0.52f, 1f) : new Color(0.78f, 0.93f, 0.82f, 1f);
        }
    }

    // ============================================================ 映射按键绘制

    private void RebuildItems()
    {
        for (int i = _items.Count - 1; i >= 0; i--)
            if (_items[i].rt != null) Destroy(_items[i].rt.gameObject);
        _items.Clear();
        _selected = null;
        if (_cfg == null) return;

        for (int i = 0; i < _cfg.keys.Count; i++)
            AddItem(_cfg.keys[i], 0);

        // 移动摇杆与视角摇杆以特殊项显示，也支持拖动与缩放
        var stickDef = new PortCustomKeyDef
        {
            id = "__stick", label = "移动摇杆", ox = _cfg.stickOx, oy = _cfg.stickOy,
            r = _cfg.stickR, corner = 0, alpha = 0.9f, visible = true
        };
        AddItem(stickDef, 1);
        var lookDef = new PortCustomKeyDef
        {
            id = "__lookstick", label = "视角摇杆", ox = _cfg.lookStickOx, oy = _cfg.lookStickOy,
            r = _cfg.lookStickR, corner = 0, alpha = _cfg.enableLookStick ? 0.9f : 0.35f, visible = true
        };
        AddItem(lookDef, 2);
        LayoutAll();
    }

    private KeyItem AddItem(PortCustomKeyDef def, int kind)
    {
        if (def == null) return null;
        Color accent = kind == 1 ? new Color(0.45f, 0.82f, 1f, 1f)
            : (kind == 2 ? new Color(0.80f, 0.70f, 1f, 1f)
            : new Color(0.98f, 0.72f, 0.42f, 1f));
        var go = PortUiKit.Node(_stage, "Key_" + def.id, 0f, 0f, 100f, 100f);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        var ring = PortUiKit.MakeImage(rt, "Ring", 0f, 0f, 100f, 100f,
            PortUiKit.RoundedSprite("ke_ring", new Color(0.05f, 0.08f, 0.13f, 0.55f), accent, 96, 48, 5), Color.white);
        ring.raycastTarget = false;
        ring.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        ring.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        ring.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        ring.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        var fill = PortUiKit.MakeImage(rt, "Fill", 0f, 0f, 84f, 84f,
            PortUiKit.RoundedSprite("ke_fill", new Color(0.10f, 0.15f, 0.22f, 0.62f), Color.clear, 96, 48, 0), Color.white);
        fill.raycastTarget = false;
        fill.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        fill.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        fill.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        fill.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;
        var label = PortUiKit.MakeText(rt, "Label", 0f, 0f, 100f, 100f, def.label, 18,
            Color.white, TextAnchor.MiddleCenter, true);
        label.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        label.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        label.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);
        label.GetComponent<RectTransform>().anchoredPosition = Vector2.zero;

        var handle = PortUiKit.MakeImage(rt, "Scale", 0f, 0f, 22f, 22f,
            PortUiKit.RoundedSprite("ke_scale", new Color(1f, 0.88f, 0.55f, 0.92f), new Color(0.10f, 0.10f, 0.12f, 0.9f), 48, 24, 3), Color.white);
        handle.raycastTarget = false;
        handle.GetComponent<RectTransform>().anchorMin = new Vector2(0.5f, 0.5f);
        handle.GetComponent<RectTransform>().anchorMax = new Vector2(0.5f, 0.5f);
        handle.GetComponent<RectTransform>().pivot = new Vector2(0.5f, 0.5f);

        var item = new KeyItem { def = def, kind = kind, rt = rt, ring = ring, fill = fill, handle = handle, label = label };
        _items.Add(item);
        return item;
    }

    private void LayoutAll()
    {
        for (int i = 0; i < _items.Count; i++) LayoutItem(_items[i]);
    }

    private void LayoutItem(KeyItem it)
    {
        if (it == null || it.def == null) return;
        float unit = Mathf.Min(Screen.width, Screen.height);
        float r = Mathf.Clamp(it.def.r, 0.025f, 0.160f);
        float size = unit * r * 2f;
        Vector2 center;
        if (it.kind == 0 && it.def.corner == 1)
            center = new Vector2(Screen.width - it.def.ox * unit, Screen.height - it.def.oy * unit);
        else
            center = new Vector2(Screen.width - it.def.ox * unit, it.def.oy * unit);

        it.center = center;
        it.size = size;
        it.rt.anchoredPosition = center;
        it.rt.sizeDelta = new Vector2(size, size);
        it.ring.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        it.fill.GetComponent<RectTransform>().sizeDelta = new Vector2(size * 0.86f, size * 0.86f);
        it.label.GetComponent<RectTransform>().sizeDelta = new Vector2(size, size);
        it.label.fontSize = Mathf.Max(10, Mathf.RoundToInt(size * 0.28f));
        it.handle.GetComponent<RectTransform>().sizeDelta = new Vector2(22f, 22f);
        it.handle.GetComponent<RectTransform>().anchoredPosition = new Vector2(size * 0.44f, -size * 0.44f);

        float alpha = it.kind == 2 ? (it.def.alpha * (_cfg.enableLookStick ? 1f : 0.45f)) : it.def.alpha;
        if (it.kind == 0 && !it.def.visible) alpha *= 0.32f;
        Color ringC = _selected == it ? new Color(1f, 0.96f, 0.60f, 1f)
            : (it.kind == 1 ? new Color(0.45f, 0.82f, 1f, 1f)
            : (it.kind == 2 ? new Color(0.80f, 0.70f, 1f, 1f) : new Color(0.98f, 0.72f, 0.42f, 1f)));
        it.ring.color = new Color(ringC.r, ringC.g, ringC.b, alpha);
        it.fill.color = new Color(0.08f, 0.12f, 0.18f, alpha * 0.72f);
        it.label.color = new Color(1f, 1f, 1f, alpha);
        it.handle.color = _selected == it ? new Color(1f, 0.90f, 0.55f, 0.95f) : new Color(0.85f, 0.90f, 0.95f, 0.45f);
    }

    // ============================================================ 拖动 / 缩放 / 双击

    private void Update()
    {
        if (_lastW != Screen.width || _lastH != Screen.height)
        {
            _lastW = Screen.width;
            _lastH = Screen.height;
            if (_stage != null)
            {
                var bg = _stage.Find("Backdrop");
                if (bg != null) bg.GetComponent<RectTransform>().sizeDelta = new Vector2(Screen.width, Screen.height);
                var grid = _stage.Find("Grid");
                if (grid != null) grid.GetComponent<RectTransform>().sizeDelta = new Vector2(Screen.width, Screen.height);
            }
            LayoutStage();
            RebuildGrid();
            LayoutAll();
            RebuildProperties();
        }

        if (Input.touchCount > 0)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                bool end = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                HandlePointer(t.fingerId, t.position, t.phase == TouchPhase.Began, end);
            }
        }
        else
        {
            bool end = Input.GetMouseButtonUp(0);
            HandlePointer(-1, Input.mousePosition, Input.GetMouseButtonDown(0), end);
        }
    }

    private bool InPanelArea(Vector2 screenPos)
    {
        float sy = Screen.height - screenPos.y;
        if (sy < _freeTop) return true;
        return screenPos.x < _freeLeft || screenPos.x > _freeRight;
    }

    private void HandlePointer(int id, Vector2 screenPos, bool down, bool up)
    {
        bool onPanel = InPanelArea(screenPos);
        Vector2 pos = ToVirtual(screenPos);
        Drag d;
        if (_drags.TryGetValue(id, out d))
        {
            if (up)
            {
                _drags.Remove(id);
                if (!d.moved)
                {
                    bool dbl = Time.unscaledTime - d.item.lastTap < 0.34f;
                    d.item.lastTap = Time.unscaledTime;
                    _selected = d.item;
                    if (dbl && d.item.kind == 0)
                    {
                        RebuildProperties();
                        SetStatus("已打开「" + d.item.def.label + "」属性：可改绑定、触发方式、大小与透明度", false);
                    }
                    else if (dbl && d.item.kind == 2)
                    {
                        _cfg.enableLookStick = !_cfg.enableLookStick;
                        SaveCurrent();
                        RebuildToolbar();
                        LayoutAll();
                        SetStatus("右侧视角摇杆已" + (_cfg.enableLookStick ? "开启" : "关闭"), false);
                    }
                    else RebuildProperties();
                    LayoutAll();
                }
                else
                {
                    SaveCurrent();
                    TouchHud.ReloadCustomKeys();
                    if (d.item.kind == 0)
                        SetStatus(d.item.def.label + " -> (" + d.item.def.ox.ToString("F2") + ", "
                            + d.item.def.oy.ToString("F2") + ") 大小 " + d.item.def.r.ToString("F3"), false);
                    else if (d.item.kind == 1)
                        SetStatus("移动摇杆位置/大小已更新", false);
                    else
                        SetStatus("视角摇杆位置/大小已更新", false);
                }
            }
            else if (Vector2.Distance(pos, d.start) > 6f) d.moved = true;
            else return;

            if (d.moved)
            {
                float unit = Mathf.Min(Screen.width, Screen.height);
                if (d.scale)
                {
                    float dist = Vector2.Distance(pos, d.item.center);
                    d.item.def.r = Mathf.Clamp(dist / (2f * unit), 0.025f, 0.160f);
                    if (d.item.kind == 1) _cfg.stickR = d.item.def.r;
                    else if (d.item.kind == 2) _cfg.lookStickR = d.item.def.r;
                }
                else
                {
                    d.item.def.ox = Mathf.Clamp((Screen.width - pos.x) / unit, 0.02f, 1.25f);
                    d.item.def.oy = Mathf.Clamp((d.item.kind == 0 && d.item.def.corner == 1
                        ? (Screen.height - pos.y) : pos.y) / unit, 0.02f, 1.25f);
                    if (d.item.kind == 1) { _cfg.stickOx = d.item.def.ox; _cfg.stickOy = d.item.def.oy; }
                    else if (d.item.kind == 2) { _cfg.lookStickOx = d.item.def.ox; _cfg.lookStickOy = d.item.def.oy; }
                }
                _selected = d.item;
                LayoutAll();
            }
            return;
        }

        if (!down || onPanel) return;

        // 优先命中缩放手柄，再命中按键主体（逆序：后绘制的在上层）
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var it = _items[i];
            Vector2 handlePos = it.center + new Vector2(it.size * 0.44f, -it.size * 0.44f);
            if (Vector2.Distance(pos, handlePos) <= 20f)
            {
                _drags[id] = new Drag { item = it, scale = true, start = pos, downTime = Time.unscaledTime };
                return;
            }
        }
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var it = _items[i];
            if (Vector2.Distance(pos, it.center) <= it.size * 0.62f)
            {
                _drags[id] = new Drag { item = it, scale = false, start = pos, downTime = Time.unscaledTime };
                return;
            }
        }
    }

    // ============================================================ 左侧工具栏

    private void RebuildToolbar()
    {
        if (_panelRoot == null) return;
        for (int i = _panelRoot.childCount - 1; i >= 0; i--)
        {
            var c = _panelRoot.GetChild(i);
            if (c.name.StartsWith("TB_", StringComparison.Ordinal)) Destroy(c.gameObject);
        }
        float y = TopH + 12f;
        const float bw = ToolW - 20f;

        DarkButton(_panelRoot, "TB_AddBtn", 10f, y, bw, 34f, "+ 圆形按键", AddButton, false, false, 15); y += 40f;
        DarkButton(_panelRoot, "TB_AddDir", 10f, y, bw, 34f, "+ 方向按键", AddDirectionButton, false, false, 15); y += 40f;
        DarkButton(_panelRoot, "TB_Look", 10f, y, bw, 34f,
            "视角摇杆 " + (_cfg.enableLookStick ? "开" : "关"), () =>
            {
                _cfg.enableLookStick = !_cfg.enableLookStick;
                SaveCurrent();
                RebuildToolbar();
                LayoutAll();
            }, _cfg.enableLookStick, false, 15);
        y += 40f;
        DarkButton(_panelRoot, "TB_Grid", 10f, y, bw, 34f,
            "辅助网格 " + (_showGrid ? "开" : "关"), () => { _showGrid = !_showGrid; RebuildGrid(); RebuildToolbar(); }, _showGrid, false, 15);
        y += 40f;
        DarkButton(_panelRoot, "TB_Reset", 10f, y, bw, 34f, "恢复推荐", () =>
        {
            _cfg = PortCustomKeys.Default(_profile);
            SaveCurrent();
            RebuildItems();
            RebuildToolbar();
            RebuildProperties();
            TouchHud.ReloadCustomKeys();
            SetStatus("已恢复" + PortCustomKeys.PresetName(_profile) + "推荐布局", false);
        }, false, false, 15);
        y += 44f;
        PortUiKit.MakeText(_panelRoot, "TB_Tip", 10f, y, bw, 150f,
            "操作提示\n\n· 拖动按键 = 改位置\n· 拖右下小圆 = 改大小\n· 双击按键 = 改属性\n· 双击视角摇杆 = 开/关\n· 点「保存并应用」生效",
            13, new Color(0.72f, 0.82f, 0.92f, 1f), TextAnchor.UpperLeft, false, true);

        if (_titleText != null) _titleText.text = "键位编辑 · " + PortCustomKeys.PresetName(_profile);
    }

    private void AddButton()
    {
        AddCustom("新按键", PortCustomKeys.BindAction, eCmdType.UseItem.ToString(), 0, 0.28f, 0.22f, 0.050f, false);
    }

    private void AddDirectionButton()
    {
        AddCustom("↑", PortCustomKeys.BindAction, eCmdType.MoveForward.ToString(), 0, 0.28f, 0.36f, 0.052f, true);
    }

    private void AddCustom(string label, int bindType, string action, int keyCode, float ox, float oy, float r, bool hold)
    {
        int n = _cfg.keys.Count + 1;
        var def = new PortCustomKeyDef
        {
            id = "c:" + Guid.NewGuid().ToString("N").Substring(0, 8),
            label = label, bindType = bindType, action = action, keyCode = keyCode,
            mouseButton = 0, hold = hold, ox = ox, oy = oy, r = r, corner = 0,
            alpha = 0.92f, visible = true, builtIn = false, trigger = 0, repeatInterval = 0.12f
        };
        _cfg.keys.Add(def);
        _selected = AddItem(def, 0);
        LayoutAll();
        SaveCurrent();
        RebuildProperties();
        TouchHud.ReloadCustomKeys();
        SetStatus("已新增「" + label + "」，可直接拖动定位，双击设置绑定", false);
    }

    // ============================================================ 右侧属性面板

    private void RebuildProperties()
    {
        if (_panelRoot == null) return;
        if (_propArea != null) Destroy(_propArea.gameObject);
        _propArea = PortUiKit.Node(_panelRoot, "PropArea", _panelW - PropW, TopH, PropW, _panelH - TopH).GetComponent<RectTransform>();
        var card = PortUiKit.MakeImage(_propArea, "Bg", 0f, 0f, PropW, _panelH - TopH,
            PortUiKit.RoundedSprite("ke_prop", new Color(0.05f, 0.08f, 0.13f, 0.97f), new Color(0.18f, 0.28f, 0.38f, 0.85f)), Color.white);
        card.raycastTarget = true;

        var d = _selected != null ? _selected.def : null;
        if (d == null || _selected.kind != 0)
        {
            PortUiKit.MakeText(_propArea, "Empty", 14f, 16f, PropW - 28f, 120f,
                "点选一个按键\n\n双击按键可打开属性面板，修改名称、绑定和触发方式",
                16, new Color(0.72f, 0.82f, 0.92f, 1f), TextAnchor.UpperLeft, false, true);
            if (_selected != null && _selected.kind != 0)
            {
                PortUiKit.MakeText(_propArea, "StickInfo", 14f, 150f, PropW - 28f, 180f,
                    "当前选中：" + _selected.def.label + "\n拖动圆点改位置，拖右下角小圆改大小。\n\n"
                    + "视角摇杆双击可开/关（也可点左侧按钮）。",
                    15, new Color(0.72f, 0.88f, 1f, 1f), TextAnchor.UpperLeft, false, true);
            }
            return;
        }

        float x = 14f, w = PropW - 28f, y = 12f;
        PortUiKit.MakeText(_propArea, "PropTitle", x, y, w, 30f, "按键属性：" + d.label, 18,
            new Color(0.72f, 0.92f, 1f, 1f), TextAnchor.MiddleLeft, true); y += 38f;

        var nameInput = DarkInput(_propArea, "Name", x, y, w, 34f, d.label);
        nameInput.onValueChanged.AddListener(v => { d.label = string.IsNullOrEmpty(v) ? "键" : v; _selected.label.text = d.label; SaveCurrent(); });
        y += 42f;

        PortUiKit.MakeText(_propArea, "BindLbl", x, y, w, 24f, "绑定方式", 14, new Color(0.72f, 0.84f, 0.94f, 1f)); y += 26f;
        DarkButton(_propArea, "BAction", x, y, (w - 8f) / 3f, 30f, "游戏动作", () => { d.bindType = PortCustomKeys.BindAction; _actionPage = 0; SaveCurrent(); RebuildProperties(); }, d.bindType == 0, false, 14);
        DarkButton(_propArea, "BKey", x + (w - 8f) / 3f + 4f, y, (w - 8f) / 3f, 30f, "键码", () => { d.bindType = PortCustomKeys.BindKeyCode; _actionPage = 0; SaveCurrent(); RebuildProperties(); }, d.bindType == 1, false, 14);
        DarkButton(_propArea, "BMouse", x + 2 * ((w - 8f) / 3f + 4f), y, (w - 8f) / 3f, 30f, "鼠标", () => { d.bindType = PortCustomKeys.BindMouse; _actionPage = 0; SaveCurrent(); RebuildProperties(); }, d.bindType == 2, false, 14);
        y += 38f;

        PortUiKit.MakeText(_propArea, "BindVal", x, y, w, 24f, "当前：" + PortCustomKeys.Describe(d), 14,
            new Color(0.85f, 0.92f, 0.98f, 1f)); y += 28f;
        BuildBindPicker(x, y, w, d);
        y += 190f;

        PortUiKit.MakeText(_propArea, "TrigLbl", x, y, w, 24f, "触发方式（盖世风格）", 14, new Color(0.72f, 0.84f, 0.94f, 1f)); y += 26f;
        string[] trigs = { "单击", "长按", "连发" };
        for (int i = 0; i < 3; i++)
        {
            int t = i;
            DarkButton(_propArea, "Trig" + t, x + i * ((w - 8f) / 3f + 4f), y, (w - 8f) / 3f, 30f,
                trigs[t], () => { d.trigger = t; SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties(); }, d.trigger == t, false, 14);
        }
        y += 38f;

        DarkButton(_propArea, "SizeD", x, y, 90f, 30f, "大小 −", () => { d.r = Mathf.Clamp(d.r - 0.006f, 0.025f, 0.160f); SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); }, false, false, 14);
        DarkButton(_propArea, "SizeU", x + 98f, y, 90f, 30f, "大小 +", () => { d.r = Mathf.Clamp(d.r + 0.006f, 0.025f, 0.160f); SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); }, false, false, 14);
        DarkButton(_propArea, "AlphaD", x + 196f, y, (w - 196f), 30f, "透明 −", () => { d.alpha = Mathf.Clamp(d.alpha - 0.12f, 0.15f, 1f); SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); }, false, false, 14);
        y += 36f;
        DarkButton(_propArea, "AlphaU", x, y, 90f, 30f, "透明 +", () => { d.alpha = Mathf.Clamp(d.alpha + 0.12f, 0.15f, 1f); SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); }, false, false, 14);
        DarkButton(_propArea, "Corner", x + 98f, y, 90f, 30f, d.corner == 0 ? "右下角" : "右上角", () => { d.corner = d.corner == 0 ? 1 : 0; SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); RebuildProperties(); }, false, false, 14);
        DarkButton(_propArea, "Hold", x + 196f, y, (w - 196f), 30f, d.hold ? "按住:开" : "按住:关", () => { d.hold = !d.hold; SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties(); }, d.hold, false, 14);
        y += 36f;
        DarkButton(_propArea, "Vis", x, y, (w - 8f) / 3f, 30f, d.visible ? "显" : "隐", () => { d.visible = !d.visible; SaveCurrent(); LayoutAll(); TouchHud.ReloadCustomKeys(); RebuildProperties(); }, d.visible, false, 14);
        DarkButton(_propArea, "Repeat", x + (w - 8f) / 3f + 4f, y, (w - 8f) / 3f, 30f, "连发间隔", () =>
        {
            d.repeatInterval = d.repeatInterval >= 0.30f ? 0.08f : Mathf.Min(0.40f, d.repeatInterval + 0.06f);
            SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties();
        }, false, false, 13);
        DarkButton(_propArea, "Del", x + 2 * ((w - 8f) / 3f + 4f), y, (w - 8f) / 3f, 30f, "删除", () =>
        {
            _cfg.keys.Remove(d);
            _selected = null;
            SaveCurrent();
            RebuildItems();
            RebuildProperties();
            TouchHud.ReloadCustomKeys();
            SetStatus("已删除按键：" + d.label, false);
        }, false, true, 14);
        y += 40f;
        PortUiKit.MakeText(_propArea, "RepeatInfo", x, y, w, 26f,
            "连发间隔 " + d.repeatInterval.ToString("F2") + "s（仅「连发」生效）", 13,
            new Color(0.72f, 0.84f, 0.94f, 1f));
    }

    private void BuildBindPicker(float x, float y, float w, PortCustomKeyDef d)
    {
        if (d.bindType == PortCustomKeys.BindAction)
        {
            int perPage = 12;
            int maxPage = Mathf.Max(0, (PortCustomKeys.ActionNames.Length - 1) / perPage);
            _actionPage = Mathf.Clamp(_actionPage, 0, maxPage);
            float bw = (w - 12f) / 3f;
            for (int i = 0; i < perPage; i++)
            {
                int idx = _actionPage * perPage + i;
                if (idx >= PortCustomKeys.ActionNames.Length) break;
                string act = PortCustomKeys.ActionNames[idx];
                int col = i % 3, row = i / 3;
                DarkButton(_propArea, "Act" + idx, x + col * (bw + 6f), y + row * 34f, bw, 30f,
                    PortCustomKeys.ActionChinese(act), () => { d.action = act; SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties(); },
                    d.action == act, false, 12);
            }
            if (maxPage > 0)
            {
                DarkButton(_propArea, "Prev", x, y + 160f, 90f, 28f, "◀ 上一页", () => { _actionPage--; RebuildProperties(); }, false, false, 13);
                DarkButton(_propArea, "Next", x + w - 90f, y + 160f, 90f, 28f, "下一页 ▶", () => { _actionPage++; RebuildProperties(); }, false, false, 13);
                PortUiKit.MakeText(_propArea, "Page", x + 90f, y + 160f, w - 180f, 28f,
                    (_actionPage + 1) + " / " + (maxPage + 1), 13, new Color(0.72f, 0.86f, 0.98f, 1f), TextAnchor.MiddleCenter);
            }
        }
        else if (d.bindType == PortCustomKeys.BindKeyCode)
        {
            float bw = (w - 12f) / 3f;
            var keys = PortCustomKeys.KeyCodes;
            int perPage = 12;
            int maxPage = Mathf.Max(0, (keys.Length - 1) / perPage);
            int page = Mathf.Clamp(_actionPage, 0, maxPage);
            for (int i = 0; i < perPage; i++)
            {
                int idx = page * perPage + i;
                if (idx >= keys.Length) break;
                KeyCode code = keys[idx];
                int col = i % 3, row = i / 3;
                DarkButton(_propArea, "K" + idx, x + col * (bw + 6f), y + row * 34f, bw, 30f,
                    PortCustomKeys.KeyLabel(code), () => { d.keyCode = (int)code; SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties(); },
                    d.keyCode == (int)code, false, 12);
            }
            if (maxPage > 0)
            {
                DarkButton(_propArea, "Prev", x, y + 160f, 90f, 28f, "◀ 上一页", () => { _actionPage--; RebuildProperties(); }, false, false, 13);
                DarkButton(_propArea, "Next", x + w - 90f, y + 160f, 90f, 28f, "下一页 ▶", () => { _actionPage++; RebuildProperties(); }, false, false, 13);
                PortUiKit.MakeText(_propArea, "Page", x + 90f, y + 160f, w - 180f, 28f,
                    (page + 1) + " / " + (maxPage + 1), 13, new Color(0.72f, 0.86f, 0.98f, 1f), TextAnchor.MiddleCenter);
            }
        }
        else
        {
            float bw = (w - 8f) / 3f;
            string[] labels = { "鼠标左键", "鼠标右键", "鼠标中键" };
            for (int i = 0; i < 3; i++)
            {
                int btn = i;
                DarkButton(_propArea, "M" + i, x + i * (bw + 4f), y, bw, 34f, labels[i],
                    () => { d.mouseButton = btn; SaveCurrent(); TouchHud.ReloadCustomKeys(); RebuildProperties(); },
                    d.mouseButton == btn, false, 13);
            }
        }
    }

    // ============================================================ 深色盖世风格控件

    private static Button DarkButton(Transform parent, string name, float x, float y, float w, float h,
        string label, UnityEngine.Events.UnityAction onClick, bool active = false, bool danger = false, int fontSize = 18)
    {
        Color fill = danger ? BtnDangerFill : (active ? BtnActiveFill : BtnFill);
        Color border = danger ? BtnDangerBorder : (active ? BtnActiveBorder : BtnBorder);
        string key = danger ? "ke_btn_d" : (active ? "ke_btn_a" : "ke_btn_n");
        var sp = PortUiKit.RoundedSprite(key, fill, border, 64, 12, 2);
        var img = PortUiKit.MakeImage(parent, name, x, y, w, h, sp, Color.white);
        img.raycastTarget = true;
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.12f, 1.16f, 1.20f, 1f);
        colors.pressedColor = new Color(0.80f, 0.86f, 0.94f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.55f, 0.58f, 0.62f, 0.7f);
        btn.colors = colors;
        btn.onClick.AddListener(() => { if (onClick != null) onClick(); });
        PortUiKit.MakeText(img.transform, "Label", 4f, 2f, w - 8f, h - 4f, label, fontSize,
            active ? new Color(0.80f, 0.96f, 1f, 1f)
                : (danger ? new Color(1f, 0.84f, 0.82f, 1f) : new Color(0.86f, 0.93f, 0.99f, 1f)),
            TextAnchor.MiddleCenter, active || danger);
        return btn;
    }

    private static InputField DarkInput(Transform parent, string name, float x, float y, float w, float h, string initial)
    {
        var sp = PortUiKit.RoundedSprite("ke_input", new Color(0.03f, 0.06f, 0.10f, 0.98f),
            new Color(0.35f, 0.55f, 0.72f, 0.92f), 48, 10, 2);
        var img = PortUiKit.MakeImage(parent, name, x, y, w, h, sp, Color.white);
        img.raycastTarget = true;
        var field = img.gameObject.AddComponent<InputField>();
        field.targetGraphic = img;
        var text = PortUiKit.MakeText(img.transform, "Text", 10f, 2f, w - 20f, h - 4f, initial, 16,
            new Color(0.95f, 0.98f, 1f, 1f), TextAnchor.MiddleLeft);
        text.verticalOverflow = VerticalWrapMode.Overflow;
        field.textComponent = text;
        field.text = initial ?? "";
        field.characterLimit = 512;
        field.caretColor = new Color(0.75f, 0.92f, 1f, 1f);
        field.selectionColor = new Color(0.30f, 0.55f, 0.80f, 0.55f);
        return field;
    }
}
