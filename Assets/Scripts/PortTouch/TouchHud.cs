using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时自建触屏 HUD（无需预制体、无需手工摆 UI）。
///
/// 显示规则（按当前 UI 状态自动切换）：
///   · 游戏内 BattleMain 且没有被菜单/设置盖住  → 显示虚拟摇杆 + 动作键
///   · 主菜单（Login 主界面 / 房间内 Menu）      → 只显示可拖动的「名」悬浮窗
///   · 设置 / 暂停 / 房间设置 / 大厅等界面       → 全部隐藏，不抢任何点击
/// </summary>
public class TouchHud : MonoBehaviour
{
    public enum HudMode
    {
        None = 0,
        Game = 1,
        MainMenu = 2
    }

    [Header("手感")]
    [Tooltip("拖动多少像素算一次视角增量，1 = 与鼠标 1:1")]
    public float lookSensitivity = 1f;
    public bool invertLookY = false;

    [Header("注入方式")]
    [Tooltip("通过 MsgCenter(100) 事件总线派发按钮，和真实输入同一条链路")]
    public bool sendMessages = true;
    [Tooltip("同时写入桥接状态，供 ReadActionButton 轮询（跳跃/道具/冲刺等）")]
    public bool pollButtons = true;

    [Header("布局（屏幕比例，左下为 0,0）")]
    public Vector2 stickCenter = new Vector2(0.135f, 0.235f);
    public float stickRadiusRatio = 0.115f;   // 相对屏幕短边
    [Tooltip("「名」悬浮窗默认位置（屏幕比例），拖动后会记住上次位置")]
    public Vector2 floatNamePos = new Vector2(0.075f, 0.520f);
    public float floatNameRadius = 0.050f;    // 相对屏幕短边

    private const string PrefFloatX = "Port.FloatName.X";
    private const string PrefFloatY = "Port.FloatName.Y";

    // 按钮按下后多久确认是「按住」（期间手指移动超过阈值则改判为划屏转视角、不触发按钮）
    private const float PendingConfirmTime = 0.07f;

    private Canvas _canvas;
    private RectTransform _root, _floatRoot;
    private RectTransform _stickBase, _stickKnob;
    private Image _stickBaseImg, _stickKnobImg;
    private Rect _lookArea;
    private float _unit;
    private Sprite _circle, _ring;

    private HudMode _mode = HudMode.None;
    private bool _modeInit;
    private int _lastW, _lastH;
    private int _dbgW = -1, _dbgH = -1;
    private HudMode _dbgMode = (HudMode)(-1);
    public static string RuntimeError = "";
    public static string DebugInfo = "";

    private readonly List<Btn> _buttons = new List<Btn>();
    private readonly Dictionary<int, Vector2> _lookFingers = new Dictionary<int, Vector2>();
    private int _stickFinger = -1;
    private int _exprFinger = -1;   // 按住「表情」键的手指：轮盘期间保持 HUD 与按键不放

    private class Btn
    {
        public eCmdType cmd;
        public string label;
        public bool hold;              // true = 按住生效（冲刺/蹲/蓄力），false = 单击
        public bool floating;          // true = 可拖动悬浮窗（只在主菜单显示，松手未拖动才算点击）
        public System.Action onClick;  // 非空 = 功能键，不映射游戏输入
        public Vector2 pos;            // 屏幕比例
        public float r;                // 半径（相对短边）
        public RectTransform rt;
        public Image img;
        public int finger = -1;
        public bool pressed;
        public float pressTime;

        // 触摸落在按钮上后的「挂起」状态：先不触发，看手指是原地按还是划屏转视角
        public bool pending;
        public float pendingTime;
        public Vector2 pendingStart;
        public Vector2 pendingLast;

        // 悬浮窗拖动状态
        public bool dragged;
        public Vector2 dragStartTouch;
        public Vector2 dragStartPos;

        public bool IsAction { get { return onClick != null; } }
    }

    private void Awake()
    {
        TouchInputBridge.Active = true;
        BuildStatic();
        BuildButtons();
        Rebuild();
    }

    private void OnDestroy()
    {
        TouchInputBridge.Active = false;
        TouchInputBridge.ReleaseAll();
    }

    // ---------------------------------------------------------------- 构建

    private void BuildStatic()
    {
        _circle = MakeCircleSprite(128, false);
        _ring = MakeCircleSprite(128, true);

        // 菜单/设置等界面需要触摸转鼠标来点击 UI；进入游戏后会由 ApplyMode 关闭，
        // 避免触屏被当成鼠标左键触发「使用道具」。Rewired 的鼠标来源视角轴已在 InputManager 中屏蔽，
        // 触屏摇杆/视角统一由本 HUD 注入，避免摇杆拖动被当成鼠标移动旋转视角。
        Input.simulateMouseWithTouches = true;

        var canvasGo = new GameObject("TouchCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 900;
        // 主画布开 Raycaster：只有悬浮窗 Image 设 raycastTarget=true 用来吃掉点击，
        // 其余 HUD 元素均 raycastTarget=false，不拦截下层游戏 UI。
        canvasGo.AddComponent<GraphicRaycaster>();
        _root = canvasGo.GetComponent<RectTransform>();
        _floatRoot = _root;

        _stickBase = NewImage("StickBase", _root, _ring, new Color(1f, 1f, 1f, 0.18f), out _stickBaseImg);
        _stickKnob = NewImage("StickKnob", _root, _circle, new Color(1f, 1f, 1f, 0.42f), out _stickKnobImg);
    }

    private void BuildButtons()
    {
        AddBtn(eCmdType.Jump, "跳", false, new Vector2(0.862f, 0.180f), 0.078f);
        AddBtn(eCmdType.Sprint, "冲刺", true, new Vector2(0.772f, 0.108f), 0.055f);
        AddBtn(eCmdType.Crawl, "蹲", true, new Vector2(0.946f, 0.300f), 0.054f);
        AddBtn(eCmdType.Interect1, "互动", false, new Vector2(0.726f, 0.248f), 0.055f);
        AddBtn(eCmdType.UseItem, "道具", true, new Vector2(0.868f, 0.352f), 0.060f);
        // 鼠标右键动作（使用道具2）：原触屏 HUD 缺失该键，导致右键动作在手机上无法触发
        AddBtn(eCmdType.UseItem2, "道具2", true, new Vector2(0.868f, 0.505f), 0.055f);
        AddBtn(eCmdType.ThrowItem, "投掷", false, new Vector2(0.952f, 0.452f), 0.052f);
        // 表情轮盘：按住 → Down 打开；拖动 = 鼠标位置改方向；松开 → Release 确认选中项
        AddBtn(eCmdType.ShowAnimations, "表情", true, new Vector2(0.752f, 0.420f), 0.050f);
        AddBtn(eCmdType.UIEscape, "菜单", false, new Vector2(0.952f, 0.900f), 0.040f);

        // 「名」：主菜单专属悬浮窗，可拖动，位置记到 PlayerPrefs
        AddFloat("名", NicknamePanel.Open, LoadFloatPos(floatNamePos), floatNameRadius);
    }

    private void AddBtn(eCmdType cmd, string label, bool hold, Vector2 pos, float r)
    {
        Image img;
        var rt = NewImage("Btn_" + cmd, _root, _circle, new Color(1f, 1f, 1f, 0.16f), out img);
        AddLabel(rt, label);
        _buttons.Add(new Btn { cmd = cmd, label = label, hold = hold, pos = pos, r = r, rt = rt, img = img });
    }

    /// <summary>悬浮窗：可拖动、只在主菜单出现的功能键。</summary>
    private void AddFloat(string label, System.Action onClick, Vector2 pos, float r)
    {
        Image img;
        var rt = NewImage("Float_" + label, _root, _ring, new Color(1f, 1f, 1f, 0.22f), out img);
        rt.SetAsLastSibling();
        img.color = new Color(1f, 1f, 1f, 0.30f);
        img.raycastTarget = true;   // 主画布 Raycaster 只让悬浮窗吃掉点击
        AddLabel(rt, label);
        _buttons.Add(new Btn
        {
            label = label,
            onClick = onClick,
            floating = true,
            pos = pos,
            r = r,
            rt = rt,
            img = img
        });
    }

    private static void AddLabel(RectTransform rt, string label)
    {
        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(rt, false);
        var t = textGo.AddComponent<Text>();
        t.text = label;
        t.font = UiFont;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1f, 1f, 1f, 0.9f);
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
    }

    private static Font _uiFont;

    /// <summary>优先用系统 CJK 字体，避免内建 Arial 在部分机型上把中文画成方块。</summary>
    public static Font UiFont
    {
        get
        {
            if (_uiFont != null) return _uiFont;

            string[] prefer = { "Noto Sans CJK SC", "NotoSansCJK-Regular", "Noto Sans SC",
                                "Source Han Sans CN", "Droid Sans Fallback", "sans-serif" };
            try
            {
                string[] installed = Font.GetOSInstalledFontNames();
                if (installed != null && installed.Length > 0)
                {
                    for (int i = 0; i < prefer.Length && _uiFont == null; i++)
                    {
                        for (int j = 0; j < installed.Length; j++)
                        {
                            if (string.Equals(installed[j], prefer[i], System.StringComparison.OrdinalIgnoreCase))
                            {
                                _uiFont = Font.CreateDynamicFontFromOSFont(installed[j], 32);
                                break;
                            }
                        }
                    }
                    if (_uiFont == null) _uiFont = Font.CreateDynamicFontFromOSFont("sans-serif", 32);
                }
            }
            catch { _uiFont = null; }

            if (_uiFont == null) _uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return _uiFont;
        }
    }

    private RectTransform NewImage(string name, Transform parent, Sprite sprite, Color color, out Image img)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = false;
        return go.GetComponent<RectTransform>();
    }

    private static Sprite MakeCircleSprite(int size, bool ring)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f, outer = c, inner = c * (ring ? 0.86f : 0f);
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x, y), new Vector2(c, c));
                float a = Mathf.Clamp01(outer - d);
                if (ring) a *= Mathf.Clamp01(d - inner);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------------------------------------------------------------- 布局

    private void Rebuild()
    {
        _lastW = Screen.width;
        _lastH = Screen.height;
        _unit = Mathf.Min(_lastW, _lastH);

        float sr = _unit * stickRadiusRatio;
        Vector2 sc = new Vector2(stickCenter.x * Screen.width, stickCenter.y * Screen.height);
        Place(_stickBase, sc, sr * 2f);
        Place(_stickKnob, sc, sr * 0.92f);

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            Vector2 c = new Vector2(b.pos.x * Screen.width, b.pos.y * Screen.height);
            Place(b.rt, c, _unit * b.r * 2f);
            if (b.floating)
            {
                ClampFloat(b, c);
                b.pos = new Vector2(b.rt.anchoredPosition.x / Mathf.Max(1, Screen.width),
                                    b.rt.anchoredPosition.y / Mathf.Max(1, Screen.height));
            }

            var label = b.rt.Find("Label") as RectTransform;
            if (label != null) label.sizeDelta = b.rt.sizeDelta;
            var txt = b.rt.GetComponentInChildren<Text>();
            if (txt != null) txt.fontSize = Mathf.RoundToInt(_unit * b.r * 0.66f);
        }

        _lookArea = new Rect(Screen.width * 0.42f, 0f,
                            Screen.width * 0.58f, Screen.height * 0.80f);
    }

    private void Place(RectTransform rt, Vector2 center, float size)
    {
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        rt.anchoredPosition = center;
    }

    // ---------------------------------------------------------------- 悬浮窗位置

    private Vector2 LoadFloatPos(Vector2 def)
    {
        float x = PlayerPrefs.GetFloat(PrefFloatX, def.x);
        float y = PlayerPrefs.GetFloat(PrefFloatY, def.y);
        return new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y));
    }

    private void SaveFloatPos(Btn b)
    {
        b.pos = new Vector2(
            b.rt.anchoredPosition.x / Mathf.Max(1, Screen.width),
            b.rt.anchoredPosition.y / Mathf.Max(1, Screen.height));
        PlayerPrefs.SetFloat(PrefFloatX, b.pos.x);
        PlayerPrefs.SetFloat(PrefFloatY, b.pos.y);
        PlayerPrefs.Save();
    }

    /// <summary>把悬浮窗限制在屏幕内（留出半径 + 一点边距）。</summary>
    private void ClampFloat(Btn b, Vector2 p)
    {
        float margin = _unit * b.r + _unit * 0.012f;
        p.x = Mathf.Clamp(p.x, margin, Screen.width - margin);
        p.y = Mathf.Clamp(p.y, margin, Screen.height - margin);
        b.rt.anchoredPosition = p;
    }

    // ---------------------------------------------------------------- 界面状态判定

    private static UIManager _uiCached;
    private static FieldInfo _uiField;
    private static bool _uiFieldChecked;

    /// <summary>
    /// 只读地拿到已存在的 UIManager 实例。
    /// 不能直接碰 SingletonT&lt;UIManager&gt;.Instance —— 它的 getter 会在实例不存在时
    /// 立刻 new 一个并 OnInit，那会抢在 GameRoot 之前初始化，导致游戏 UI 拿不到 UIRoot。
    /// </summary>
    private static UIManager GetUiManager()
    {
        if (_uiCached != null) return _uiCached;
        try
        {
            if (!_uiFieldChecked)
            {
                _uiFieldChecked = true;
                _uiField = typeof(SingletonT<UIManager>).GetField(
                    "_instance", BindingFlags.Static | BindingFlags.NonPublic);
            }
            if (_uiField != null) _uiCached = _uiField.GetValue(null) as UIManager;
        }
        catch { _uiCached = null; }
        return _uiCached;
    }

    private static FieldInfo _uiListField;
    private static bool _uiListFieldChecked;
    private static UIManager _uiListOwner;
    private static List<UIWindow> _uiListCached;

    private static List<UIWindow> GetOpenWindowList(UIManager ui)
    {
        if (_uiListOwner == ui && _uiListCached != null) return _uiListCached;
        try
        {
            if (!_uiListFieldChecked)
            {
                _uiListFieldChecked = true;
                _uiListField = typeof(UIManager).GetField("m_ShowUIList", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            }
            if (_uiListField != null)
            {
                var list = _uiListField.GetValue(ui) as List<UIWindow>;
                if (list != null) { _uiListOwner = ui; _uiListCached = list; }
                return list;
            }
        }
        catch { }
        return null;
    }

    // UIManager.IsUIOpen 内部用 List.Find(闭包)，每次调用都会分配闭包与委托；
    // HUD 每帧要查十几种窗口，频繁 GC 会导致游戏里周期性卡顿。这里改为无分配遍历。
    private static bool IsUIOpen(UIManager ui, EUIWindowType type)
    {
        if (ui == null) return false;
        var list = GetOpenWindowList(ui);
        if (list != null)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i];
                if (w != null && w.m_WindowType == type) return true;
            }
            return false;
        }
        try { return ui.IsUIOpen(type); }
        catch { return false; }
    }

    // 这些窗口打开时都算「盖在界面上」，HUD 与悬浮窗一律让位
    private static readonly EUIWindowType[] BlockerWindows =
    {
        EUIWindowType.Menu,
        EUIWindowType.Setting,
        EUIWindowType.PopRebind,
        EUIWindowType.CommonPopup,
        EUIWindowType.Question,
        EUIWindowType.ClassFinish,
        EUIWindowType.GiftList,
        EUIWindowType.RoomSetting,
        EUIWindowType.Lobby,
        EUIWindowType.Expression,
        EUIWindowType.ModPanel
    };

    private static bool AnyBlocker(UIManager ui, EUIWindowType ignore)
    {
        for (int i = 0; i < BlockerWindows.Length; i++)
        {
            var t = BlockerWindows[i];
            if (t == ignore) continue;
            if (IsUIOpen(ui, t)) return true;
        }
        return false;
    }

    private HudMode ResolveMode()
    {
        var im = InputManager.Instance;
        bool canPlay = im != null && im.CanReadGameplayInput;

        var ui = GetUiManager();
        if (ui == null) return HudMode.None;   // 游戏 UI 还没起来：什么都不显示

        bool battle = IsUIOpen(ui, EUIWindowType.BattleMain);

        // 游戏内：BattleMain 存在，且没有暂停/设置/弹窗盖在上面
        if (battle)
        {
            // 表情轮盘：打开时游戏会把输入规则切到 Rule_Expression，CanReadGameplayInput 变 false。
            // 但按住表情键的手指还负责「松开确认」，所以轮盘存在（含按住、关闭过渡）期间保持 HUD，
            // 否则会被当成界面遮挡而隐藏按键并取消按压，轮盘刚开就被关掉。
            if (_exprFinger >= 0 || IsUIOpen(ui, EUIWindowType.Expression))
                return !AnyBlocker(ui, EUIWindowType.Expression) ? HudMode.Game : HudMode.None;

            return (canPlay && !AnyBlocker(ui, EUIWindowType.None)) ? HudMode.Game : HudMode.None;
        }

        // 主菜单：Login 主界面；或者房间内打开的 Menu（此时 BattleMain 不存在，不是暂停）
        bool login = IsUIOpen(ui, EUIWindowType.Login);
        if (login && !AnyBlocker(ui, EUIWindowType.None)) return HudMode.MainMenu;

        bool menu = IsUIOpen(ui, EUIWindowType.Menu);
        if (menu && !AnyBlocker(ui, EUIWindowType.Menu)) return HudMode.MainMenu;

        return HudMode.None;
    }

    // ---------------------------------------------------------------- 每帧

    private void Update()
    {
        try
        {
            // 启动/旋转/隐藏系统栏后 Screen 尺寸会变化；必须重新布局，否则按钮缩小且偏移、悬浮窗跑出屏幕。
            if (Screen.width != _lastW || Screen.height != _lastH) Rebuild();

            // 改名面板打开时，整块 HUD 让位，避免误触摇杆/视角/悬浮窗
            if (NicknamePanel.IsOpen)
            {
                ApplyMode(HudMode.None);
                if (TouchInputBridge.MoveVector != Vector2.zero) TouchInputBridge.ReleaseAll();
                RuntimeError = "";
                return;
            }

            HudMode mode = ResolveMode();
            ApplyMode(mode);
            RuntimeError = "";
            // 调试字符串只在变化时重建，避免每帧字符串拼接产生 GC
            if (mode != _dbgMode || Screen.width != _dbgW || Screen.height != _dbgH)
            {
                _dbgMode = mode;
                _dbgW = Screen.width;
                _dbgH = Screen.height;
                DebugInfo = "mode=" + mode + " " + _dbgW + "x" + _dbgH;
            }

            // 游戏中每帧强制关闭「触摸模拟鼠标」：否则划屏移动视角会被 Unity 当成按住鼠标左/右键，
            // 触发使用道具 (UseItem / UseItem2) 等动作。
            bool wantSimMouse = mode != HudMode.Game;
            if (Input.simulateMouseWithTouches != wantSimMouse) Input.simulateMouseWithTouches = wantSimMouse;

            if (mode == HudMode.None) return;

            if (!Application.isMobilePlatform) HandleMouse();
            else HandleTouches();
            ProcessPendingButtons();

            // 摇杆按住期间每帧广播一次移动轴，驱动 InputComponent.GetAxisInput 读取 MoveVector
            if (mode == HudMode.Game && _stickFinger >= 0) BroadcastMove();
        }
        catch (System.Exception e)
        {
            RuntimeError = e.GetType().Name + ": " + e.Message;
            DebugInfo = "mode=ERR " + Screen.width + "x" + Screen.height;
            try { ApplyMode(HudMode.None); } catch { }
        }
    }

    private void ApplyMode(HudMode mode)
    {
        if (_modeInit && mode == _mode) return;
        _modeInit = true;
        _mode = mode;

        // 游戏内关闭触摸转鼠标：否则任意触屏（含摇杆/划屏）都会被当作鼠标左键按下，
        // 与 HUD「道具」按钮叠加成多个动作同时绑定左键；离开游戏画面（菜单/设置）再恢复用于 UI 点击。
        Input.simulateMouseWithTouches = mode != HudMode.Game;

        bool showStick = mode == HudMode.Game;
        bool showActions = mode == HudMode.Game;
        bool showFloat = mode == HudMode.MainMenu;

        if (_canvas != null && !_canvas.enabled) _canvas.enabled = true;

        if (_stickBase != null && _stickBase.gameObject.activeSelf != showStick)
            _stickBase.gameObject.SetActive(showStick);
        if (_stickKnob != null && _stickKnob.gameObject.activeSelf != showStick)
            _stickKnob.gameObject.SetActive(showStick);

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            bool show = b.floating ? showFloat : showActions;
            if (b.rt != null && b.rt.gameObject.activeSelf != show) b.rt.gameObject.SetActive(show);
            if (!show)
            {
                if (b.floating)
                {
                    b.finger = -1;
                    b.dragged = false;
                    SetBtnAlpha(b, 0.30f);
                }
                else
                {
                    Cancel(b);
                }
            }
        }

        if (!showStick)
        {
            _stickFinger = -1;
            _lookFingers.Clear();
            TouchInputBridge.ReleaseAll();
            TouchInputBridge.HasPointerPosition = false;
            BroadcastMove();
            if (_stickKnob != null)
                _stickKnob.anchoredPosition = new Vector2(stickCenter.x * Screen.width, stickCenter.y * Screen.height);
        }
    }

    private void HandleTouches()
    {
        for (int i = 0; i < Input.touchCount; i++)
        {
            var t = Input.GetTouch(i);
            switch (t.phase)
            {
                case TouchPhase.Began: OnBegan(t.fingerId, t.position); break;
                case TouchPhase.Moved:
                case TouchPhase.Stationary: OnMoved(t.fingerId, t.position); break;
                default: OnEnded(t.fingerId); break;
            }
        }
    }

    /// <summary>
    /// 处理挂起的按钮触点：
    ///   · 移动超过阈值（或划出按钮）→ 判为划屏转视角：取消按钮，不再触发任何左右键动作，
    ///     手指转为视角拖动（起手位移一并补进视角，手感不丢）。
    ///   · 原地按住超过 PendingConfirmTime → 确认按下。
    /// </summary>
    private void ProcessPendingButtons()
    {
        float dragThreshold = Mathf.Max(12f, _unit * 0.020f);
        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (!b.pending) continue;

            Vector2 d = b.pendingLast - b.pendingStart;
            float move2 = d.sqrMagnitude;
            bool outside = move2 > (b.rt.sizeDelta.x * 0.75f) * (b.rt.sizeDelta.x * 0.75f);

            if (move2 >= dragThreshold * dragThreshold || outside)
            {
                int id = b.finger;
                b.pending = false;
                b.finger = -1;
                // 只有落在视角区内的起手才转为转视角；其余（例如右上角菜单键）直接取消
                if (_mode == HudMode.Game && _lookArea.Contains(b.pendingStart))
                {
                    _lookFingers[id] = b.pendingLast;
                    PushLook(d);
                }
                continue;
            }

            if (Time.unscaledTime - b.pendingTime >= PendingConfirmTime)
            {
                b.pending = false;
                ConfirmPress(b);
            }
        }
    }

    /// <summary>挂起确认后真正按下按钮（表情轮盘要同时记录按住手指与指针位置）。</summary>
    private void ConfirmPress(Btn b)
    {
        if (b.cmd == eCmdType.ShowAnimations)
        {
            _exprFinger = b.finger;
            TouchInputBridge.PointerPosition = b.pendingLast;
            TouchInputBridge.HasPointerPosition = true;
        }
        Press(b);
    }

    private void HandleMouse()
    {
        if (Input.GetMouseButtonDown(0)) OnBegan(-1, Input.mousePosition);
        else if (Input.GetMouseButton(0)) OnMoved(-1, Input.mousePosition);
        else if (Input.GetMouseButtonUp(0)) OnEnded(-1);
    }

    private void OnBegan(int id, Vector2 pos)
    {
        // 表情轮盘打开/选择期间只认按住「表情」的那根手指，其他触摸一律不响应
        if (_exprFinger >= 0) return;

        // 1) 按钮优先
        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b.finger >= 0) continue;
            if (b.rt == null || !b.rt.gameObject.activeSelf) continue;
            if (Vector2.Distance(pos, b.rt.anchoredPosition) <= b.rt.sizeDelta.x * 0.62f)
            {
                b.finger = id;
                if (b.floating)
                {
                    // 先记录按下位置，移动超过阈值就变成拖动，松手时没动才算点击
                    b.dragged = false;
                    b.dragStartTouch = pos;
                    b.dragStartPos = b.rt.anchoredPosition;
                    SetBtnAlpha(b, 0.48f);
                }
                else
                {
                    // 先挂起：等 70ms 或松手再确认按下。手指一划动超过阈值就判为划屏转视角，
                    // 避免在「道具/道具2」等按钮位置起手转视角时误触发左右键动作。
                    b.pending = true;
                    b.pendingTime = Time.unscaledTime;
                    b.pendingStart = pos;
                    b.pendingLast = pos;
                }
                return;
            }
        }

        // 只有游戏内才继续处理摇杆与视角
        if (_mode != HudMode.Game) return;

        // 2) 摇杆
        Vector2 sc = new Vector2(stickCenter.x * Screen.width, stickCenter.y * Screen.height);
        if (_stickFinger < 0 && Vector2.Distance(pos, sc) <= _unit * stickRadiusRatio * 1.5f)
        {
            _stickFinger = id;
            UpdateStick(pos);
            return;
        }

        // 3) 视角区
        if (_lookArea.Contains(pos)) _lookFingers[id] = pos;
    }

    private void OnMoved(int id, Vector2 pos)
    {
        if (id == _stickFinger) { UpdateStick(pos); return; }

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b.finger != id) continue;

            if (b.pending)
            {
                // 还在判定中：只记录位置，由 ProcessPendingButtons 决定是按下还是转视角
                b.pendingLast = pos;
                return;
            }

            if (b.floating)
            {
                float threshold = Mathf.Max(10f, _unit * 0.018f);
                if (!b.dragged && Vector2.Distance(pos, b.dragStartTouch) > threshold) b.dragged = true;
                if (b.dragged)
                {
                    Vector2 target = b.dragStartPos + (pos - b.dragStartTouch);
                    ClampFloat(b, target);
                }
                return;
            }

            // 表情键按住期间持续更新轮盘指针位置
            if (b.cmd == eCmdType.ShowAnimations && id == _exprFinger)
            {
                TouchInputBridge.PointerPosition = pos;
                TouchInputBridge.HasPointerPosition = true;
            }

            // 手指滑出按钮：按住类保持，单击类取消（取消不触发动作）
            if (!b.hold && Vector2.Distance(pos, b.rt.anchoredPosition) > b.rt.sizeDelta.x * 0.75f)
                Cancel(b);
            return;
        }

        Vector2 last;
        if (_lookFingers.TryGetValue(id, out last))
        {
            Vector2 d = pos - last;
            _lookFingers[id] = pos;
            if (d.sqrMagnitude > 0.04f) PushLook(d);
        }
    }

    private void OnEnded(int id)
    {
        if (id == _stickFinger)
        {
            _stickFinger = -1;
            TouchInputBridge.MoveVector = Vector2.zero;
            _stickKnob.anchoredPosition = new Vector2(stickCenter.x * Screen.width, stickCenter.y * Screen.height);
            BroadcastMove();
        }

        _lookFingers.Remove(id);

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b.finger != id) continue;

            if (b.floating)
            {
                bool wasDrag = b.dragged;
                b.finger = -1;
                b.dragged = false;
                SetBtnAlpha(b, 0.30f);
                if (wasDrag) SaveFloatPos(b);
                else if (b.onClick != null) b.onClick();
                return;
            }

            if (b.pending)
            {
                // 没等到确认时间就松手：按快速点按处理（补一次按下 + 松开）
                b.pending = false;
                ConfirmPress(b);
            }

            Release(b);
        }
    }

    private void UpdateStick(Vector2 pos)
    {
        Vector2 sc = new Vector2(stickCenter.x * Screen.width, stickCenter.y * Screen.height);
        float radius = _unit * stickRadiusRatio;
        Vector2 d = pos - sc;
        if (d.magnitude > radius) d = d.normalized * radius;

        _stickKnob.anchoredPosition = sc + d;
        TouchInputBridge.MoveVector = d / radius;
        BroadcastMove();
    }

    /// <summary>把摇杆方向同步给 InputManager/InputComponent（移动轴需要事件驱动，单写 MoveVector 不会被读取）。</summary>
    private void BroadcastMove()
    {
        var im = InputManager.Instance;
        if (im == null) return;
        im.TouchBroadcastAxis(eCmdType.MoveForward, TouchInputBridge.MoveVector.y);
        im.TouchBroadcastAxis(eCmdType.MoveRight, TouchInputBridge.MoveVector.x);
    }

    private void PushLook(Vector2 delta)
    {
        float y = invertLookY ? -delta.y : delta.y;
        var im = InputManager.Instance;
        if (im == null) return;
        // 手机触屏：按屏幕宽度归一化，整屏横向滑动约转 180°，不再叠加鼠标/手柄灵敏度倍率
        float scale = Mathf.Abs(lookSensitivity) * 180f / Mathf.Max(1, Screen.width);
        im.TouchBroadcastAxis(eCmdType.RotateCameraX, delta.x * scale);
        im.TouchBroadcastAxis(eCmdType.RotateCameraY, y * scale);
    }

    private void SetBtnAlpha(Btn b, float a)
    {
        if (b.img != null) b.img.color = new Color(1f, 1f, 1f, a);
    }

    /// <summary>菜单键在游戏内应派发 eCmdType.Menu（暂停菜单），在界面上应派发 UIEscape（返回）。</summary>
    private eCmdType CmdOf(Btn b)
    {
        if (b.cmd == eCmdType.UIEscape && _mode == HudMode.Game) return eCmdType.Menu;
        return b.cmd;
    }

    private void Press(Btn b)
    {
        b.pressed = true;
        b.pressTime = Time.unscaledTime;
        SetBtnAlpha(b, 0.42f);

        if (b.IsAction) return;   // 功能键不映射游戏输入

        eCmdType cmd = CmdOf(b);
        if (pollButtons) TouchInputBridge.SetButton(cmd.ToString(), true);
        if (sendMessages && InputManager.Instance != null)
            InputManager.Instance.TouchSendMsg(cmd, eClickType.Down, 0f);
    }

    private void Release(Btn b) { EndBtn(b, true); }

    /// <summary>取消：结束按压但不触发（手指滑出、HUD 隐藏时用）。</summary>
    private void Cancel(Btn b) { EndBtn(b, false); }

    private void EndBtn(Btn b, bool fire)
    {
        if (!b.pressed) { b.finger = -1; b.pending = false; return; }

        int fid = b.finger;
        bool action = b.IsAction;
        b.pressed = false;
        b.finger = -1;
        SetBtnAlpha(b, action ? 0.20f : 0.16f);

        if (action)
        {
            if (fire && b.onClick != null) b.onClick();
            return;
        }

        float held = Mathf.Max(0f, Time.unscaledTime - b.pressTime);
        eCmdType cmd = CmdOf(b);
        if (pollButtons) TouchInputBridge.SetButton(cmd.ToString(), false);
        if (sendMessages && InputManager.Instance != null)
        {
            // 轻点也补一次 Hold/Click，保证走「按住」判定的动作能触发
            if (fire && !b.hold)
            {
                InputManager.Instance.TouchSendMsg(cmd, eClickType.Hold, 0.12f);
                InputManager.Instance.TouchSendMsg(cmd, eClickType.Click, held);
            }
            InputManager.Instance.TouchSendMsg(cmd, eClickType.Release, held);
        }

        if (b.cmd == eCmdType.ShowAnimations && _exprFinger == fid)
        {
            _exprFinger = -1;
            TouchInputBridge.HasPointerPosition = false;
        }
    }

}
