using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时自建触屏 HUD（无需预制体、无需手工摆 UI）。
///
/// 显示规则（按当前 UI 状态自动切换）：
///   · 游戏内 BattleMain（或正在考试答题）且没有被菜单/设置盖住 → 显示虚拟摇杆 + 动作键
///   · 主菜单（Login 主界面 / 房间内 Menu）                    → 只显示可拖动的「名」悬浮窗
///   · 设置 / 暂停 / 房间设置 / 大厅等界面                      → 全部隐藏，不抢任何点击
///
/// 外观：深色半透明玻璃圆 + 按功能分组的彩色描边 + 白色标签（带投影）。
/// 布局：左下摇杆，右下/右侧拇指区按大小分层排列；全部用短边单位定位，任意宽高比不重叠。
/// </summary>
public class TouchHud : MonoBehaviour
{
    public enum HudMode
    {
        None = 0,
        Game = 1,
        MainMenu = 2
    }

    private const int CornerRightBottom = 0;
    private const int CornerRightTop = 1;

    [Header("手感")]
    [Tooltip("拖动多少像素算一次视角增量，1 = 与鼠标 1:1")]
    public float lookSensitivity = 1f;
    public bool invertLookY = false;

    [Header("注入方式")]
    [Tooltip("通过 MsgCenter(100) 事件总线派发按钮，和真实输入同一条链路")]
    public bool sendMessages = true;
    [Tooltip("同时写入桥接状态，供 ReadActionButton 轮询（跳跃/道具/冲刺等）")]
    public bool pollButtons = true;

    [Header("布局（摇杆中心 = 短边倍数；按钮位置 = 距所选角的短边倍数）")]
    public Vector2 stickCenter = new Vector2(0.185f, 0.240f);
    public float stickRadiusRatio = 0.112f;
    [Tooltip("「名」悬浮窗默认位置（屏幕比例），拖动后会记住上次位置")]
    public Vector2 floatNamePos = new Vector2(0.075f, 0.520f);
    public float floatNameRadius = 0.050f;    // 相对屏幕短边

    private const string PrefFloatX = "Port.FloatName.X";
    private const string PrefFloatY = "Port.FloatName.Y";

    // 按钮按下后多久确认是「按住」（期间手指移动超过阈值则改判为划屏转视角、不触发按钮）
    private const float PendingConfirmTime = 0.07f;

    // 配色：按功能分组，一眼区分
    private static readonly Color AccentPrimary = new Color(1.00f, 0.64f, 0.34f);   // 跳 —— 暖橙
    private static readonly Color AccentAction = new Color(0.42f, 0.82f, 1.00f);    // 道具 / 投掷 / 互动 —— 天蓝
    private static readonly Color AccentMove = new Color(0.56f, 0.95f, 0.72f);      // 冲刺 / 蹲 —— 薄荷绿
    private static readonly Color AccentExtra = new Color(0.78f, 0.70f, 1.00f);     // 道具2 / 表情 —— 淡紫
    private static readonly Color AccentTool = new Color(1.00f, 0.88f, 0.42f);      // 手电 —— 暖黄
    private static readonly Color AccentMenu = new Color(0.86f, 0.90f, 0.96f);      // 菜单 —— 灰白

    private Canvas _canvas;
    private RectTransform _root, _floatRoot;
    private RectTransform _stickBase, _stickKnob;
    private Image _stickBaseImg, _stickKnobImg;
    private RectTransform _lookStickBase, _lookStickKnob;
    private int _lookStickFinger = -1;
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
    /// <summary>盖世风格键位编辑层打开时屏蔽 HUD 输入，避免编辑拖动误触游戏动作。</summary>
    public static bool EditorActive;
    private static TouchHud s_Instance;

    /// <summary>键位编辑保存后立即刷新游戏内 HUD 布局与绑定。</summary>
    public static void ReloadCustomKeys()
    {
        if (s_Instance == null) return;
        try
        {
            s_Instance.ApplyCustomConfig();
            s_Instance.Rebuild();
        }
        catch { }
    }

    private bool _isTeacher;
    private float _teacherCheckAt;
    private bool _atComputer;
    private float _computerCheckAt;
    private static FieldInfo _umField;
    private static bool _umFieldChecked;

    private readonly List<Btn> _buttons = new List<Btn>();
    private PortCustomKeyConfig _cfg;
    private readonly Dictionary<int, Vector2> _lookFingers = new Dictionary<int, Vector2>();
    private int _stickFinger = -1;
    private int _exprFinger = -1;   // 按住「表情」键的手指：轮盘期间保持 HUD 与按键不放

    private class Btn
    {
        public string id;
        public PortCustomKeyDef customDef;   // 非空 = 悬浮窗自定义的按键
        public float alpha = 1f;
        public bool disabled;                // 用户在悬浮窗里隐藏了该键
        public bool axisActive;              // 按住期间持续注入移动轴
        public eCmdType cmd;
        public string label;
        public bool hold;              // true = 按住生效（冲刺/蹲/蓄力），false = 单击
        public bool floating;          // true = 可拖动悬浮窗（只在主菜单显示，松手未拖动才算点击）
        public System.Action onClick;  // 非空 = 功能键，不映射游戏输入
        public Vector2 pos;            // 普通按钮：距角落的短边倍数；悬浮窗：屏幕比例
        public float r;                // 半径（相对短边）
        public int corner;             // 0=右下角 1=右上角
        public bool teacherOnly;       // 仅本地玩家是老师时显示（手电）
        public bool computerOnly;      // 仅坐在微机室电脑前显示（方向键/确定/退出）
        public eCmdType axisCmd;       // 非 Direct 时按住持续注入该移动轴（等价键盘 WASD）
        public Color accent;
        public RectTransform rt;
        public RectTransform fillRt;
        public Image ring;
        public Image fill;
        public Text text;
        public int finger = -1;
        public bool pressed;
        public float pressTime;
        public int trigger;             // 0=单击 1=长按 2=连发
        public float repeatInterval = 0.12f;
        public float nextRepeat;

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
        s_Instance = this;
        TouchInputBridge.Active = true;
        BuildStatic();
        BuildButtons();
        ApplyCustomConfig();
        Rebuild();
    }

    /// <summary>悬浮窗保存自定义按键后调用，热更新 HUD 而不必重启游戏。</summary>
    public void ReloadCustomConfig()
    {
        ApplyCustomConfig();
        _modeInit = false;
        Rebuild();
        ApplyMode(_mode);
    }

    private void OnDestroy()
    {
        if (s_Instance == this) s_Instance = null;
        EditorActive = false;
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

        // 摇杆：淡蓝描边 + 深色内底 + 亮色摇杆帽
        _stickBase = NewImage("StickBase", _root, _ring, new Color(0.55f, 0.82f, 1f, 0.46f), out _stickBaseImg);
        Image stickPad;
        var padRt = NewImage("StickPad", _stickBase, _circle, new Color(0.05f, 0.09f, 0.15f, 0.30f), out stickPad);
        padRt.anchorMin = padRt.anchorMax = new Vector2(0.5f, 0.5f);
        padRt.pivot = new Vector2(0.5f, 0.5f);
        padRt.anchoredPosition = Vector2.zero;
        padRt.sizeDelta = new Vector2(100f, 100f);   // Rebuild 里按底板尺寸缩放
        stickPad.name = "StickPad";
        _stickKnob = NewImage("StickKnob", _root, _circle, new Color(0.90f, 0.97f, 1f, 0.62f), out _stickKnobImg);

        // 盖世风格右侧视角摇杆（方案3默认开启，也可在键位编辑里手动打开）
        Image lookBaseImg, lookKnobImg;
        _lookStickBase = NewImage("LookStickBase", _root, _ring, new Color(0.78f, 0.70f, 1f, 0.42f), out lookBaseImg);
        Image lookPad;
        var lookPadRt = NewImage("LookStickPad", _lookStickBase, _circle, new Color(0.05f, 0.09f, 0.15f, 0.26f), out lookPad);
        lookPadRt.anchorMin = lookPadRt.anchorMax = new Vector2(0.5f, 0.5f);
        lookPadRt.pivot = new Vector2(0.5f, 0.5f);
        lookPadRt.anchoredPosition = Vector2.zero;
        lookPadRt.sizeDelta = new Vector2(100f, 100f);
        lookPad.name = "LookStickPad";
        _lookStickKnob = NewImage("LookStickKnob", _root, _circle, new Color(0.92f, 0.86f, 1f, 0.58f), out lookKnobImg);
    }

    private void BuildButtons()
    {
        // 右下主操作区（收紧为紧凑的拇指扇形）：大键靠拇指、小键紧凑环绕
        AddBtn(eCmdType.Jump, "跳", false, 0.235f, 0.165f, 0.068f, AccentPrimary, CornerRightBottom, false, false, eCmdType.Direct);
        AddBtn(eCmdType.UseItem, "道具", true, 0.365f, 0.245f, 0.056f, AccentAction, CornerRightBottom, false, false, eCmdType.Direct);
        AddBtn(eCmdType.ThrowItem, "投掷", false, 0.090f, 0.260f, 0.050f, AccentAction, CornerRightBottom, false, false, eCmdType.Direct);
        AddBtn(eCmdType.Interect1, "互动", false, 0.250f, 0.355f, 0.050f, AccentAction, CornerRightBottom, false, false, eCmdType.Direct);
        AddBtn(eCmdType.Sprint, "冲刺", true, 0.470f, 0.140f, 0.046f, AccentMove, CornerRightBottom, false, false, eCmdType.Direct);
        AddBtn(eCmdType.Crawl, "蹲", true, 0.435f, 0.380f, 0.044f, AccentMove, CornerRightBottom, false, false, eCmdType.Direct);
        // 鼠标右键动作（使用道具2）：原触屏 HUD 缺失该键，导致右键动作在手机上无法触发
        AddBtn(eCmdType.UseItem2, "道具2", true, 0.115f, 0.115f, 0.044f, AccentExtra, CornerRightBottom, false, false, eCmdType.Direct);
        // 表情轮盘：按住 → Down 打开；拖动 = 鼠标位置改方向；松开 → Release 确认选中项
        AddBtn(eCmdType.ShowAnimations, "表情", true, 0.105f, 0.415f, 0.044f, AccentExtra, CornerRightBottom, false, false, eCmdType.Direct);
        // 手电筒（仅老师可见）：老师长按/点击切换手电开关
        AddBtn(eCmdType.ToggleFlashlight, "手电", false, 0.305f, 0.470f, 0.044f, AccentTool, CornerRightBottom, true, false, eCmdType.Direct);
        AddBtn(eCmdType.UIEscape, "菜单", false, 0.080f, 0.080f, 0.038f, AccentMenu, CornerRightTop, false, false, eCmdType.Direct);

        // 微机室电脑专用方向键（坐下操作电脑时显示）：直接注入 Move* 轴，等价于键盘 WASD
        AddBtn(eCmdType.MoveForward, "↑", true, 0.235f, 0.375f, 0.052f, AccentAction, CornerRightBottom, false, true, eCmdType.MoveForward);
        AddBtn(eCmdType.MoveBack, "↓", true, 0.235f, 0.165f, 0.052f, AccentAction, CornerRightBottom, false, true, eCmdType.MoveBack);
        AddBtn(eCmdType.MoveLeft, "←", true, 0.355f, 0.270f, 0.052f, AccentAction, CornerRightBottom, false, true, eCmdType.MoveLeft);
        AddBtn(eCmdType.MoveRight, "→", true, 0.115f, 0.270f, 0.052f, AccentAction, CornerRightBottom, false, true, eCmdType.MoveRight);
        AddBtn(eCmdType.Interect1, "确定", false, 0.235f, 0.555f, 0.046f, AccentPrimary, CornerRightBottom, false, true, eCmdType.Direct);
        // 电脑模式「退出」必须发出 Jump 的 Down+Release：StudentComputerControlComponent 只在
        // eCmdType.Jump Release 时调用 ClearComputerState() 离开电脑；ThrowItem 只返回桌面，下不了座位。
        AddBtn(eCmdType.Jump, "退出", false, 0.450f, 0.415f, 0.046f, AccentMenu, CornerRightBottom, false, true, eCmdType.Direct);
        AddBtn(eCmdType.ThrowItem, "桌面", false, 0.555f, 0.300f, 0.040f, AccentExtra, CornerRightBottom, false, true, eCmdType.Direct);

        // 「名」：主菜单专属悬浮窗，可拖动，位置记到 PlayerPrefs
        AddFloat("名", NicknamePanel.Open, LoadFloatPos(floatNamePos), floatNameRadius);
    }

    private void AddBtn(eCmdType cmd, string label, bool hold, float ox, float oy, float r, Color accent, int corner,
                        bool teacherOnly, bool computerOnly, eCmdType axisCmd)
    {
        RectTransform fillRt;
        Image ringImg, fillImg;
        var rt = NewBtnVisual("Btn_" + label + "_" + cmd, _ring, accent, out ringImg, out fillImg, out fillRt);
        var txt = AddLabel(rt, label);
        _buttons.Add(new Btn
        {
            id = PortCustomKeys.BuiltInId(cmd, label, corner),
            cmd = cmd, label = label, hold = hold, pos = new Vector2(ox, oy), r = r, corner = corner,
            teacherOnly = teacherOnly, computerOnly = computerOnly, axisCmd = axisCmd,
            accent = accent, rt = rt, fillRt = fillRt, ring = ringImg, fill = fillImg, text = txt
        });
        SetBtnVisual(_buttons[_buttons.Count - 1], false);
    }

    /// <summary>按 PortCustomKeys.json 覆盖内置按键的位置/大小/透明度/显隐，并生成自定义按键。</summary>
    private void ApplyCustomConfig()
    {
        _cfg = PortCustomKeys.Load();
        var byId = new Dictionary<string, PortCustomKeyDef>(System.StringComparer.Ordinal);
        for (int i = 0; i < _cfg.keys.Count; i++)
        {
            var d = _cfg.keys[i];
            if (d != null && !string.IsNullOrEmpty(d.id)) byId[d.id] = d;
        }

        // 移除上一次生成的自定义按钮
        for (int i = _buttons.Count - 1; i >= 0; i--)
        {
            var b = _buttons[i];
            if (b.customDef == null) continue;
            if (b.rt != null) Destroy(b.rt.gameObject);
            _buttons.RemoveAt(i);
        }

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b.floating || string.IsNullOrEmpty(b.id)) continue;
            PortCustomKeyDef d;
            if (!byId.TryGetValue(b.id, out d)) continue;
            b.pos = new Vector2(d.ox, d.oy);
            b.r = Mathf.Clamp(d.r, 0.020f, 0.160f);
            b.corner = d.corner == 1 ? CornerRightTop : CornerRightBottom;
            b.hold = d.hold;
            b.alpha = Mathf.Clamp01(d.alpha <= 0f ? 1f : d.alpha);
            b.disabled = !d.visible;
            b.trigger = d.trigger;
            b.repeatInterval = d.repeatInterval > 0f ? d.repeatInterval : 0.12f;
            if (!string.IsNullOrEmpty(d.label) && b.label != d.label)
            {
                b.label = d.label;
                if (b.text != null) b.text.text = d.label;
            }
            if (d.bindType == PortCustomKeys.BindAction)
            {
                eCmdType actionCmd;
                if (System.Enum.TryParse(d.action, out actionCmd) && actionCmd != eCmdType.Direct)
                    b.cmd = actionCmd;
            }
            SetBtnVisual(b, false);
        }

        for (int i = 0; i < _cfg.keys.Count; i++)
        {
            var d = _cfg.keys[i];
            if (d == null || d.builtIn || string.IsNullOrEmpty(d.id) || !d.id.StartsWith("c:", System.StringComparison.Ordinal)) continue;
            AddCustomBtn(d);
        }
    }

    private void AddCustomBtn(PortCustomKeyDef d)
    {
        eCmdType cmd;
        Color accent = AccentExtra;
        if (d.bindType == PortCustomKeys.BindAction && System.Enum.TryParse(d.action, out cmd))
        {
            if (cmd == eCmdType.Sprint || cmd == eCmdType.Crawl) accent = AccentMove;
            else if (cmd == eCmdType.ToggleFlashlight) accent = AccentTool;
            else if (cmd == eCmdType.UIEscape || cmd == eCmdType.Menu) accent = AccentMenu;
            else if (cmd == eCmdType.Jump) accent = AccentPrimary;
        }
        else accent = AccentAction;

        RectTransform fillRt;
        Image ringImg, fillImg;
        var rt = NewBtnVisual("Btn_Custom_" + d.id, _ring, accent, out ringImg, out fillImg, out fillRt);
        var txt = AddLabel(rt, string.IsNullOrEmpty(d.label) ? "键" : d.label);
        _buttons.Add(new Btn
        {
            id = d.id, customDef = d, cmd = eCmdType.Direct,
            label = string.IsNullOrEmpty(d.label) ? "键" : d.label,
            hold = d.hold, pos = new Vector2(d.ox, d.oy), r = Mathf.Clamp(d.r, 0.020f, 0.160f),
            corner = d.corner == 1 ? CornerRightTop : CornerRightBottom,
            axisCmd = eCmdType.Direct, accent = accent,
            rt = rt, fillRt = fillRt, ring = ringImg, fill = fillImg, text = txt,
            alpha = Mathf.Clamp01(d.alpha <= 0f ? 1f : d.alpha), disabled = !d.visible,
            trigger = d.trigger, repeatInterval = d.repeatInterval > 0f ? d.repeatInterval : 0.12f
        });
        SetBtnVisual(_buttons[_buttons.Count - 1], false);
    }

    /// <summary>悬浮窗：可拖动、只在主菜单出现的功能键。</summary>
    private void AddFloat(string label, System.Action onClick, Vector2 pos, float r)
    {
        RectTransform fillRt;
        Image ringImg, fillImg;
        var rt = NewBtnVisual("Float_" + label, _ring, Color.white, out ringImg, out fillImg, out fillRt);
        rt.SetAsLastSibling();
        ringImg.raycastTarget = true;   // 主画布 Raycaster 只让悬浮窗吃掉点击
        var txt = AddLabel(rt, label);
        var b = new Btn
        {
            id = "f:" + label, label = label, onClick = onClick, floating = true, pos = pos, r = r,
            rt = rt, fillRt = fillRt, ring = ringImg, fill = fillImg, text = txt, accent = Color.white
        };
        _buttons.Add(b);
        SetBtnVisual(b, false);
    }

    private RectTransform NewBtnVisual(string name, Sprite ringSprite, Color accent, out Image ringImg, out Image fillImg, out RectTransform fillRt)
    {
        var rt = NewImage(name, _root, ringSprite, accent, out ringImg);
        fillRt = NewImage(name + "_fill", rt, _circle, new Color(0.06f, 0.08f, 0.12f, 0.56f), out fillImg);
        fillRt.anchorMin = fillRt.anchorMax = new Vector2(0.5f, 0.5f);
        fillRt.pivot = new Vector2(0.5f, 0.5f);
        fillRt.anchoredPosition = Vector2.zero;
        fillRt.sizeDelta = new Vector2(84f, 84f);   // Rebuild 里按按钮尺寸缩放
        return rt;
    }

    private static Text AddLabel(RectTransform rt, string label)
    {
        var textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(rt, false);
        var lrt = textGo.GetComponent<RectTransform>();
        lrt.anchorMin = lrt.anchorMax = new Vector2(0.5f, 0.5f);
        lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.anchoredPosition = Vector2.zero;
        lrt.sizeDelta = new Vector2(100f, 100f);
        var t = textGo.AddComponent<Text>();
        t.text = label;
        t.font = UiFont;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = new Color(1f, 1f, 1f, 0.94f);
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = textGo.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.65f);
        sh.effectDistance = new Vector2(0f, -2f);
        return t;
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
                // 描边稍微提亮外缘，圆环更有立体感
                float shade = ring ? Mathf.Lerp(0.82f, 1f, Mathf.InverseLerp(inner, outer, d)) : 1f;
                byte v = (byte)(shade * 255f);
                px[y * size + x] = new Color32(v, v, v, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    // ---------------------------------------------------------------- 布局

    private Vector2 StickCenter
    {
        get
        {
            if (_cfg != null) return new Vector2(_unit * _cfg.stickOx, _unit * _cfg.stickOy);
            return new Vector2(_unit * stickCenter.x, _unit * stickCenter.y);
        }
    }

    private float StickRadius()
    {
        return _unit * (_cfg != null ? _cfg.stickR : stickRadiusRatio);
    }

    private Vector2 LookStickCenter
    {
        get { return new Vector2(_unit * (_cfg != null ? _cfg.lookStickOx : 0.20f), _unit * (_cfg != null ? _cfg.lookStickOy : 0.36f)); }
    }

    private float LookStickRadius
    {
        get { return _unit * (_cfg != null ? _cfg.lookStickR : 0.105f); }
    }

    private void Rebuild()
    {
        _lastW = Screen.width;
        _lastH = Screen.height;
        _unit = Mathf.Min(_lastW, _lastH);

        float sr = StickRadius();
        Vector2 sc = StickCenter;
        Place(_stickBase, sc, sr * 2f);
        Place(_stickKnob, sc, sr * 0.92f);
        var pad = _stickBase.Find("StickPad") as RectTransform;
        if (pad != null) pad.sizeDelta = new Vector2(sr * 2f * 0.88f, sr * 2f * 0.88f);

        if (_lookStickBase != null)
        {
            float lr = LookStickRadius;
            Vector2 lc = LookStickCenter;
            Place(_lookStickBase, lc, lr * 2f);
            Place(_lookStickKnob, lc, lr * 0.92f);
            var lpad = _lookStickBase.Find("LookStickPad") as RectTransform;
            if (lpad != null) lpad.sizeDelta = new Vector2(lr * 2f * 0.88f, lr * 2f * 0.88f);
        }

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            if (b.disabled) continue;
            Vector2 c;
            if (b.floating)
            {
                c = new Vector2(b.pos.x * Screen.width, b.pos.y * Screen.height);
            }
            else if (b.corner == CornerRightTop)
            {
                c = new Vector2(Screen.width - b.pos.x * _unit, Screen.height - b.pos.y * _unit);
            }
            else
            {
                c = new Vector2(Screen.width - b.pos.x * _unit, b.pos.y * _unit);
            }
            float size = _unit * b.r * 2f;
            Place(b.rt, c, size);
            if (b.floating)
            {
                ClampFloat(b, c);
                b.pos = new Vector2(b.rt.anchoredPosition.x / Mathf.Max(1, Screen.width),
                                    b.rt.anchoredPosition.y / Mathf.Max(1, Screen.height));
            }

            if (b.fillRt != null) b.fillRt.sizeDelta = new Vector2(size * 0.86f, size * 0.86f);
            var label = b.rt.Find("Label") as RectTransform;
            if (label != null) label.sizeDelta = new Vector2(size, size);
            if (b.text != null)
            {
                int len = b.label != null ? b.label.Length : 1;
                float k = len >= 3 ? 0.45f : (len == 2 ? 0.64f : 0.72f);
                b.text.fontSize = Mathf.Max(10, Mathf.RoundToInt(_unit * b.r * k));
            }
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

        // 微机室电脑：坐到电脑前时即使 gm 规则切到 UI，也必须保持方向键 HUD 可见
        if (_atComputer && !AnyBlocker(ui, EUIWindowType.None))
            return HudMode.Game;

        // 考试答题：正在看试卷/写字时游戏会 SetPlayerInputFrozen(true)（CanReadGameplayInput=false），
        // 但答题本身要用道具(写)/投掷/跳/蹲/菜单这些按键（ExamPaperView.Tick 读 TouchInputBridge）。
        // 所以答题期间无视输入冻结，保持 HUD 与按键显示、可触摸。
        if (ExamPaperView.IsViewingPaper && !AnyBlocker(ui, EUIWindowType.None))
            return HudMode.Game;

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

    /// <summary>只读方式拿 UnitManager，避免触发 MonoSingletonT 的懒创建。</summary>
    private Unit GetLocalPlayerSafe()
    {
        try
        {
            if (!_umFieldChecked)
            {
                _umFieldChecked = true;
                _umField = typeof(MonoSingletonT<UnitManager>).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            }
            var um = (_umField != null) ? _umField.GetValue(null) as UnitManager : null;
            return (um != null) ? um.localPlayer : null;
        }
        catch { return null; }
    }

    private void RefreshTeacherState()
    {
        if (Time.unscaledTime < _teacherCheckAt) return;
        _teacherCheckAt = Time.unscaledTime + 0.35f;
        var lp = GetLocalPlayerSafe();
        bool teacher = lp != null && lp.IsTeacher;
        if (teacher != _isTeacher)
        {
            _isTeacher = teacher;
            _modeInit = false;   // 让 ApplyMode 重新应用按钮可见性
        }
    }

    /// <summary>本地学生坐到微机室电脑前时切换到方向键键位，输入直接注入 Move* 轴。</summary>
    private void RefreshComputerState()
    {
        if (Time.unscaledTime < _computerCheckAt) return;
        _computerCheckAt = Time.unscaledTime + 0.25f;
        bool atComputer = false;
        var lp = GetLocalPlayerSafe();
        if (lp != null)
        {
            try
            {
                var comp = lp.GetComponent<StudentComputerControlComponent>();
                atComputer = comp != null && comp.currentComputer != null;
            }
            catch { atComputer = false; }
        }
        if (atComputer != _atComputer)
        {
            _atComputer = atComputer;
            _modeInit = false;
        }
    }

    // ---------------------------------------------------------------- 每帧

    private void Update()
    {
        try
        {
            if (EditorActive)
            {
                if (_mode != HudMode.None) ApplyMode(HudMode.None);
                return;
            }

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

            RefreshTeacherState();
            RefreshComputerState();
            HudMode mode = ResolveMode();
            ApplyMode(mode);
            RuntimeError = "";
            // 调试字符串只在变化时重建，避免每帧字符串拼接产生 GC
            if (mode != _dbgMode || Screen.width != _dbgW || Screen.height != _dbgH || _lastTeacherDbg != _isTeacher)
            {
                _dbgMode = mode;
                _dbgW = Screen.width;
                _dbgH = Screen.height;
                _lastTeacherDbg = _isTeacher;
                DebugInfo = "mode=" + mode + " " + _dbgW + "x" + _dbgH + " teacher=" + _isTeacher;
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
            // 方向键/键码 W/A/S/D 按住期间每帧注入对应 Move* 轴，等价于键盘 WASD
            if (mode == HudMode.Game)
            {
                var imAxis = InputManager.Instance;
                if (imAxis != null)
                {
                    for (int i = 0; i < _buttons.Count; i++)
                    {
                        var b = _buttons[i];
                        if (b.pressed && b.axisActive && b.axisCmd != eCmdType.Direct)
                            imAxis.TouchBroadcastAxis(b.axisCmd, 1f);
                        // 盖世风格「连发」：按住期间按设定间隔重复触发点击
                        if (b.pressed && b.trigger == 2 && !b.IsAction && !b.axisActive
                            && Time.unscaledTime >= b.nextRepeat)
                        {
                            b.nextRepeat = Time.unscaledTime + Mathf.Max(0.05f, b.repeatInterval);
                            eCmdType cmd = CmdOf(b);
                            if (sendMessages && InputManager.Instance != null)
                                InputManager.Instance.TouchSendMsg(cmd, eClickType.Click, b.repeatInterval);
                        }
                    }
                }
            }
        }
        catch (System.Exception e)
        {
            RuntimeError = e.GetType().Name + ": " + e.Message;
            DebugInfo = "mode=ERR " + Screen.width + "x" + Screen.height;
            try { ApplyMode(HudMode.None); } catch { }
        }
    }

    private bool _lastTeacherDbg;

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

        bool showLookStick = showStick && _cfg != null && _cfg.enableLookStick;
        if (_lookStickBase != null && _lookStickBase.gameObject.activeSelf != showLookStick)
            _lookStickBase.gameObject.SetActive(showLookStick);
        if (_lookStickKnob != null && _lookStickKnob.gameObject.activeSelf != showLookStick)
            _lookStickKnob.gameObject.SetActive(showLookStick);
        if (!showLookStick) _lookStickFinger = -1;

        for (int i = 0; i < _buttons.Count; i++)
        {
            var b = _buttons[i];
            bool show = !b.disabled && (b.floating ? showFloat
                : (showActions && (!b.teacherOnly || _isTeacher) && (b.computerOnly ? _atComputer : !_atComputer)));
            if (b.rt != null && b.rt.gameObject.activeSelf != show) b.rt.gameObject.SetActive(show);
            if (!show)
            {
                if (b.floating)
                {
                    b.finger = -1;
                    b.dragged = false;
                    SetBtnVisual(b, false);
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
            if (_stickKnob != null) _stickKnob.anchoredPosition = StickCenter;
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
                    SetBtnVisual(b, true);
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
        Vector2 sc = StickCenter;
        if (_stickFinger < 0 && Vector2.Distance(pos, sc) <= StickRadius() * 1.5f)
        {
            _stickFinger = id;
            UpdateStick(pos);
            return;
        }

        // 2b) 盖世风格右侧视角摇杆
        if (_cfg != null && _cfg.enableLookStick && _lookStickBase != null && _lookStickBase.gameObject.activeSelf
            && _lookStickFinger < 0 && Vector2.Distance(pos, LookStickCenter) <= LookStickRadius * 1.5f)
        {
            _lookStickFinger = id;
            UpdateLookStick(pos, Vector2.zero);
            return;
        }

        // 3) 视角区
        if (_lookArea.Contains(pos)) _lookFingers[id] = pos;
    }

    private void OnMoved(int id, Vector2 pos)
    {
        if (id == _stickFinger) { UpdateStick(pos); return; }
        if (id == _lookStickFinger)
        {
            Vector2 prev = _lookStickKnob != null ? _lookStickKnob.anchoredPosition - LookStickCenter : Vector2.zero;
            UpdateLookStick(pos, prev);
            return;
        }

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
            _stickKnob.anchoredPosition = StickCenter;
            BroadcastMove();
        }

        if (id == _lookStickFinger)
        {
            _lookStickFinger = -1;
            if (_lookStickKnob != null) _lookStickKnob.anchoredPosition = LookStickCenter;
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
                SetBtnVisual(b, false);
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
        Vector2 sc = StickCenter;
        float radius = StickRadius();
        Vector2 d = pos - sc;
        if (d.magnitude > radius) d = d.normalized * radius;

        _stickKnob.anchoredPosition = sc + d;
        TouchInputBridge.MoveVector = d / radius;
        BroadcastMove();
    }

    private void UpdateLookStick(Vector2 pos, Vector2 prevOffset)
    {
        Vector2 lc = LookStickCenter;
        float radius = LookStickRadius;
        Vector2 d = pos - lc;
        if (d.magnitude > radius) d = d.normalized * radius;
        if (_lookStickKnob != null) _lookStickKnob.anchoredPosition = lc + d;
        PushLook(d - prevOffset);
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

    /// <summary>按钮视觉状态：常态深色玻璃 + 彩色描边；按下整键提亮、描边加满。</summary>
    private void SetBtnVisual(Btn b, bool pressed)
    {
        if (b == null) return;
        Color accent = b.floating ? Color.white : b.accent;
        float k = Mathf.Clamp01(b.alpha);
        float ringA = (pressed ? 0.98f : (b.floating ? 0.50f : 0.72f)) * k;
        float fillA = (pressed ? 0.86f : (b.floating ? 0.40f : 0.58f)) * k;
        if (b.ring != null) b.ring.color = new Color(accent.r, accent.g, accent.b, ringA);
        if (b.fill != null)
        {
            Color fillBase = pressed
                ? Color.Lerp(new Color(0.08f, 0.10f, 0.14f), accent, 0.58f)
                : new Color(0.055f, 0.075f, 0.11f);
            b.fill.color = new Color(fillBase.r, fillBase.g, fillBase.b, fillA);
        }
        if (b.text != null) b.text.color = new Color(1f, 1f, 1f, (pressed ? 1f : 0.94f) * k);
    }

    private static bool IsMoveAxis(eCmdType c)
    {
        return c == eCmdType.MoveForward || c == eCmdType.MoveBack
            || c == eCmdType.MoveLeft || c == eCmdType.MoveRight;
    }

    /// <summary>优先按自定义按键配置解析（动作/键码/鼠标）；菜单键在游戏内派发 Menu，界面上派发 UIEscape。</summary>
    private eCmdType CmdOf(Btn b)
    {
        eCmdType resolved;
        if (b.customDef != null && PortCustomKeys.Resolve(_cfg, b.customDef, out resolved))
            return resolved == eCmdType.UIEscape && _mode == HudMode.Game ? eCmdType.Menu : resolved;
        if (_cfg != null && !string.IsNullOrEmpty(b.id))
        {
            for (int i = 0; i < _cfg.keys.Count; i++)
            {
                var d = _cfg.keys[i];
                if (d != null && d.id == b.id && d.bindType != PortCustomKeys.BindAction
                    && PortCustomKeys.Resolve(_cfg, d, out resolved))
                    return resolved == eCmdType.UIEscape && _mode == HudMode.Game ? eCmdType.Menu : resolved;
            }
        }
        if (b.cmd == eCmdType.UIEscape && _mode == HudMode.Game) return eCmdType.Menu;
        return b.cmd;
    }

    private void Press(Btn b)
    {
        b.pressed = true;
        b.pressTime = Time.unscaledTime;
        if (b.trigger == 2) b.nextRepeat = Time.unscaledTime + Mathf.Max(0.05f, b.repeatInterval);
        SetBtnVisual(b, true);

        if (b.IsAction) return;   // 功能键不映射游戏输入

        eCmdType cmd = CmdOf(b);
        if (IsMoveAxis(cmd) && InputManager.Instance != null)
        {
            b.axisCmd = cmd;
            b.axisActive = true;
            InputManager.Instance.TouchBroadcastAxis(cmd, 1f);
            return;
        }
        if (b.axisCmd != eCmdType.Direct && InputManager.Instance != null)
        {
            InputManager.Instance.TouchBroadcastAxis(b.axisCmd, 1f);
            return;
        }

        if (pollButtons) TouchInputBridge.SetButton(cmd.ToString(), true);
        if (sendMessages && InputManager.Instance != null)
            InputManager.Instance.TouchSendMsg(cmd, eClickType.Down, 0f);
    }

    private void Release(Btn b) { EndBtn(b, true); }

    /// <summary>取消：结束按压但不触发（手指滑出、HUD 隐藏时用）。</summary>
    private void Cancel(Btn b) { EndBtn(b, false); }

    private void EndBtn(Btn b, bool fire)
    {
        if (!b.pressed) { b.finger = -1; b.pending = false; b.axisActive = false; return; }

        int fid = b.finger;
        bool action = b.IsAction;
        b.pressed = false;
        b.finger = -1;
        SetBtnVisual(b, false);

        if (action)
        {
            if (fire && b.onClick != null) b.onClick();
            return;
        }

        if (b.axisActive)
        {
            b.axisActive = false;
            eCmdType axis = b.axisCmd != eCmdType.Direct ? b.axisCmd : CmdOf(b);
            if (sendMessages && InputManager.Instance != null && IsMoveAxis(axis))
                InputManager.Instance.TouchBroadcastAxis(axis, 0f);
            return;
        }

        if (b.axisCmd != eCmdType.Direct)
        {
            if (sendMessages && InputManager.Instance != null)
                InputManager.Instance.TouchBroadcastAxis(b.axisCmd, 0f);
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
