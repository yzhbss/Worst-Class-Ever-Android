using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 自定义按键配置：默认按钮位置/大小/透明度/显隐，以及新增的自定义按钮。
/// 支持三类绑定：游戏动作(eCmdType)、键码(KeyCode)、鼠标按键(Mouse0/1/2)。
/// 键码/鼠标通过可编辑的「键位映射表」换算为游戏动作，因此两种绑定都能真正驱动游戏。
/// </summary>
[Serializable]
public class PortCustomKeyDef
{
    public string id = "";
    public string label = "";
    public int bindType;          // 0=游戏动作 1=键码 2=鼠标
    public string action = "";    // bindType=0 时的 eCmdType 名称
    public int keyCode;           // bindType=1 时的 (int)KeyCode
    public int mouseButton;       // bindType=2 时的 0/1/2
    public bool hold;             // 按住类动作
    public bool visible = true;
    public float ox = 0.20f;      // 距所选角的短边倍数
    public float oy = 0.20f;
    public float r = 0.045f;      // 半径（相对短边）
    public int corner = 0;        // 0=右下 1=右上
    public float alpha = 1f;      // 整体透明度
    public bool builtIn = true;
    public int trigger;           // 0=单击 1=长按 2=连发（盖世风格触发方式）
    public float repeatInterval = 0.12f;
    public int shape;             // 0=圆形按键 1=方向键 2=摇杆键
}

[Serializable]
public class PortKeyBinding
{
    public int bindType;          // 1=键码 2=鼠标
    public int code;
    public string action = "";    // eCmdType 名称
}

[Serializable]
public class PortCustomKeyConfig
{
    public int version = 2;
    public List<PortCustomKeyDef> keys = new List<PortCustomKeyDef>();
    public List<PortKeyBinding> bindings = new List<PortKeyBinding>();
    // 盖世风格：移动摇杆与视角摇杆的位置/大小/开关，以及多套配置方案
    public float stickOx = 0.185f;
    public float stickOy = 0.150f;
    public float stickR = 0.112f;
    public float lookStickOx = 0.200f;
    public float lookStickOy = 0.360f;
    public float lookStickR = 0.105f;
    public bool enableLookStick;
    public int profile;
}

public static class PortCustomKeys
{
    public const int BindAction = 0;
    public const int BindKeyCode = 1;
    public const int BindMouse = 2;

    public const int CornerRightBottom = 0;
    public const int CornerRightTop = 1;

    public const int ProfileCount = 3;
    public const string ProfilePrefKey = "Port.CustomKeys.Profile";

    public static int ActiveProfile
    {
        get { return Mathf.Clamp(PlayerPrefs.GetInt(ProfilePrefKey, 0), 0, ProfileCount - 1); }
        set { PlayerPrefs.SetInt(ProfilePrefKey, Mathf.Clamp(value, 0, ProfileCount - 1)); PlayerPrefs.Save(); }
    }

    public static string ConfigPath => ConfigPathFor(0);

    public static string ConfigPathFor(int profile)
    {
        return profile <= 0
            ? Path.Combine(Application.persistentDataPath, "PortCustomKeys.json")
            : Path.Combine(Application.persistentDataPath, "PortCustomKeys_" + profile + ".json");
    }

    public static string BuiltInId(eCmdType cmd, string label, int corner)
    {
        return "b:" + (int)cmd + ":" + label + ":" + corner;
    }

    public static PortCustomKeyConfig Load()
    {
        return Load(ActiveProfile);
    }

    public static PortCustomKeyConfig Load(int profile)
    {
        string path = ConfigPathFor(profile);
        PortCustomKeyConfig cfg = null;
        try
        {
            if (File.Exists(path))
                cfg = JsonUtility.FromJson<PortCustomKeyConfig>(File.ReadAllText(path));
        }
        catch { }
        if (cfg == null || cfg.keys == null || cfg.keys.Count == 0)
            cfg = Default(profile);
        if (cfg.bindings == null || cfg.bindings.Count == 0) cfg.bindings = DefaultBindings();
        if (cfg.stickR < 0.02f || cfg.stickR > 0.30f)
        {
            cfg.stickOx = 0.185f; cfg.stickOy = 0.150f; cfg.stickR = 0.112f;
        }
        if (cfg.lookStickR < 0.02f || cfg.lookStickR > 0.30f)
        {
            cfg.lookStickOx = 0.200f; cfg.lookStickOy = 0.360f; cfg.lookStickR = 0.105f;
        }
        for (int i = 0; i < cfg.keys.Count; i++)
        {
            var d = cfg.keys[i];
            if (d == null) continue;
            if (d.alpha <= 0f) d.alpha = 1f;
            if (d.r < 0.02f) d.r = 0.045f;
            if (d.repeatInterval <= 0f) d.repeatInterval = 0.12f;
        }
        cfg.profile = profile;
        NormalizeBuiltIns(cfg, profile);
        return cfg;
    }

    // 以当前 HUD 实际存在的内置按键为准补全/纠正配置：
    // 旧配置里「退出」记录成了 ThrowItem 且缺少「桌面」，导致编辑器改了位置但 HUD 按 id 找不到、保存后仍是原键位。
    private static void NormalizeBuiltIns(PortCustomKeyConfig cfg, int profile)
    {
        if (cfg == null) return;
        PortCustomKeyConfig expected = Default(profile);
        var existing = new Dictionary<string, PortCustomKeyDef>(StringComparer.Ordinal);
        var legacyByLabel = new Dictionary<string, PortCustomKeyDef>(StringComparer.Ordinal);
        var custom = new List<PortCustomKeyDef>();
        for (int i = 0; i < cfg.keys.Count; i++)
        {
            var d = cfg.keys[i];
            if (d == null) continue;
            if (!d.builtIn)
            {
                if (!string.IsNullOrEmpty(d.id) && d.id.StartsWith("c:", StringComparison.Ordinal)) custom.Add(d);
                continue;
            }
            if (!string.IsNullOrEmpty(d.id) && !existing.ContainsKey(d.id)) existing[d.id] = d;
            if (!string.IsNullOrEmpty(d.label) && !legacyByLabel.ContainsKey(d.label)) legacyByLabel[d.label] = d;
        }
        var used = new HashSet<PortCustomKeyDef>();
        var merged = new List<PortCustomKeyDef>(expected.keys.Count + custom.Count);
        for (int i = 0; i < expected.keys.Count; i++)
        {
            var e = expected.keys[i];
            PortCustomKeyDef cur;
            if (existing.TryGetValue(e.id, out cur))
            {
                used.Add(cur);
                merged.Add(cur);
                continue;
            }
            // 旧版 id 不一致（如「退出」）时按标签迁移位置/大小/透明度等外观设置，但动作与 id 使用正确值
            if (legacyByLabel.TryGetValue(e.label, out cur) && !used.Contains(cur))
            {
                used.Add(cur);
                e.ox = cur.ox; e.oy = cur.oy; e.r = cur.r; e.corner = cur.corner;
                e.alpha = cur.alpha; e.visible = cur.visible; e.hold = cur.hold;
                e.trigger = cur.trigger; e.repeatInterval = cur.repeatInterval;
            }
            merged.Add(e);
        }
        merged.AddRange(custom);
        cfg.keys = merged;
    }

    public static void Save(PortCustomKeyConfig cfg)
    {
        if (cfg == null) return;
        Save(cfg, cfg.profile > 0 ? cfg.profile : ActiveProfile);
    }

    public static void Save(PortCustomKeyConfig cfg, int profile)
    {
        if (cfg == null) return;
        cfg.profile = profile;
        string path = ConfigPathFor(profile);
        string json = JsonUtility.ToJson(cfg, true);
        try
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        }
        catch { }
        // Android 上 File.Replace 会抛 PlatformNotSupportedException，之前被空 catch 吞掉导致永远写不进配置。
        // 这里统一走临时文件 + 删除旧文件 + Move；任何一步失败就退化为直接覆盖写入。
        string tmp = path + ".tmp";
        try
        {
            File.WriteAllText(tmp, json);
            if (File.Exists(path)) File.Delete(path);
            File.Move(tmp, path);
            return;
        }
        catch { }
        try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
        try { File.WriteAllText(path, json); } catch { }
    }

    public static PortCustomKeyConfig Default()
    {
        return Default(0);
    }

    public static PortCustomKeyConfig Default(int profile)
    {
        var cfg = new PortCustomKeyConfig();
        cfg.profile = profile;
        cfg.keys.Add(Make(BuiltInId(eCmdType.Jump, "跳", 0), "跳", BindAction, eCmdType.Jump.ToString(), 0, 0, false, 0.235f, 0.165f, 0.068f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.UseItem, "道具", 0), "道具", BindAction, eCmdType.UseItem.ToString(), 0, 0, true, 0.365f, 0.245f, 0.056f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.ThrowItem, "投掷", 0), "投掷", BindAction, eCmdType.ThrowItem.ToString(), 0, 0, false, 0.090f, 0.260f, 0.050f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.Interect1, "互动", 0), "互动", BindAction, eCmdType.Interect1.ToString(), 0, 0, false, 0.250f, 0.355f, 0.050f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.Sprint, "冲刺", 0), "冲刺", BindAction, eCmdType.Sprint.ToString(), 0, 0, true, 0.470f, 0.140f, 0.046f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.Crawl, "蹲", 0), "蹲", BindAction, eCmdType.Crawl.ToString(), 0, 0, true, 0.435f, 0.380f, 0.044f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.UseItem2, "道具2", 0), "道具2", BindAction, eCmdType.UseItem2.ToString(), 0, 0, true, 0.115f, 0.115f, 0.044f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.ShowAnimations, "表情", 0), "表情", BindAction, eCmdType.ShowAnimations.ToString(), 0, 0, true, 0.105f, 0.415f, 0.044f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.ToggleFlashlight, "手电", 0), "手电", BindAction, eCmdType.ToggleFlashlight.ToString(), 0, 0, false, 0.305f, 0.470f, 0.044f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.UIEscape, "菜单", 1), "菜单", BindAction, eCmdType.UIEscape.ToString(), 0, 0, false, 0.080f, 0.080f, 0.038f, 1, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.MoveForward, "↑", 0), "↑", BindAction, eCmdType.MoveForward.ToString(), 0, 0, true, 0.235f, 0.375f, 0.052f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.MoveBack, "↓", 0), "↓", BindAction, eCmdType.MoveBack.ToString(), 0, 0, true, 0.235f, 0.165f, 0.052f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.MoveLeft, "←", 0), "←", BindAction, eCmdType.MoveLeft.ToString(), 0, 0, true, 0.355f, 0.270f, 0.052f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.MoveRight, "→", 0), "→", BindAction, eCmdType.MoveRight.ToString(), 0, 0, true, 0.115f, 0.270f, 0.052f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.Interect1, "确定", 0), "确定", BindAction, eCmdType.Interect1.ToString(), 0, 0, false, 0.235f, 0.555f, 0.046f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.Jump, "退出", 0), "退出", BindAction, eCmdType.Jump.ToString(), 0, 0, false, 0.450f, 0.415f, 0.044f, 0, 1f));
        cfg.keys.Add(Make(BuiltInId(eCmdType.ThrowItem, "桌面", 0), "桌面", BindAction, eCmdType.ThrowItem.ToString(), 0, 0, false, 0.555f, 0.300f, 0.040f, 0, 1f));

        // 盖世风格三套推荐方案：0=紧凑默认 1=简约大键 2=双手柄（含右侧视角摇杆）
        if (profile == 1)
        {
            for (int i = 0; i < cfg.keys.Count; i++)
                if (cfg.keys[i] != null) cfg.keys[i].r = Mathf.Clamp(cfg.keys[i].r * 1.18f, 0.03f, 0.12f);
            cfg.stickOx = 0.16f; cfg.stickOy = 0.13f; cfg.stickR = 0.13f;
        }
        else if (profile == 2)
        {
            for (int i = 0; i < cfg.keys.Count; i++)
                if (cfg.keys[i] != null) cfg.keys[i].r = Mathf.Clamp(cfg.keys[i].r * 1.10f, 0.03f, 0.12f);
            cfg.stickOx = 0.17f; cfg.stickOy = 0.14f; cfg.stickR = 0.135f;
            cfg.enableLookStick = true;
            cfg.lookStickOx = 0.24f; cfg.lookStickOy = 0.36f; cfg.lookStickR = 0.115f;
        }

        // 键码/鼠标 → 游戏动作的默认映射（可在悬浮窗里改）
        cfg.bindings = DefaultBindings();
        return cfg;
    }

    public static string PresetName(int profile)
    {
        if (profile == 1) return "方案2·简约大键";
        if (profile == 2) return "方案3·双手柄";
        return "方案1·紧凑默认";
    }

    private static List<PortKeyBinding> DefaultBindings()
    {
        var list = new List<PortKeyBinding>();
        list.Add(Bind(BindKeyCode, (int)KeyCode.W, eCmdType.MoveForward.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.S, eCmdType.MoveBack.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.A, eCmdType.MoveLeft.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.D, eCmdType.MoveRight.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.Space, eCmdType.Jump.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.LeftShift, eCmdType.Sprint.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.C, eCmdType.Crawl.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.E, eCmdType.Interect1.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.R, eCmdType.ThrowItem.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.F, eCmdType.ToggleFlashlight.ToString()));
        list.Add(Bind(BindKeyCode, (int)KeyCode.Escape, eCmdType.UIEscape.ToString()));
        list.Add(Bind(BindMouse, 0, eCmdType.UseItem.ToString()));
        list.Add(Bind(BindMouse, 1, eCmdType.UseItem2.ToString()));
        list.Add(Bind(BindMouse, 2, eCmdType.Interect1.ToString()));
        return list;
    }

    private static PortCustomKeyDef Make(string id, string label, int bindType, string action, int keyCode, int mouseButton,
        bool hold, float ox, float oy, float r, int corner, float alpha)
    {
        return new PortCustomKeyDef
        {
            id = id, label = label, bindType = bindType, action = action, keyCode = keyCode, mouseButton = mouseButton,
            hold = hold, ox = ox, oy = oy, r = r, corner = corner, alpha = alpha, visible = true, builtIn = true
        };
    }

    private static PortKeyBinding Bind(int bindType, int code, string action)
    {
        return new PortKeyBinding { bindType = bindType, code = code, action = action };
    }

    /// <summary>把按键定义解析为游戏动作；键码/鼠标先查用户自定义映射，再查默认映射。</summary>
    public static bool Resolve(PortCustomKeyConfig cfg, PortCustomKeyDef def, out eCmdType cmd)
    {
        cmd = eCmdType.Direct;
        if (def == null) return false;
        if (def.bindType == BindAction)
            return Enum.TryParse(def.action, out cmd) && cmd != eCmdType.Direct;

        int type = def.bindType;
        int code = type == BindKeyCode ? def.keyCode : def.mouseButton;
        if (cfg != null && cfg.bindings != null)
        {
            for (int i = cfg.bindings.Count - 1; i >= 0; i--)
            {
                var b = cfg.bindings[i];
                if (b != null && b.bindType == type && b.code == code && Enum.TryParse(b.action, out cmd))
                    return cmd != eCmdType.Direct;
            }
        }
        // 默认键码映射兜底
        if (type == BindMouse)
        {
            if (code == 0) { cmd = eCmdType.UseItem; return true; }
            if (code == 1) { cmd = eCmdType.UseItem2; return true; }
            if (code == 2) { cmd = eCmdType.Interect1; return true; }
            return false;
        }
        if (type == BindKeyCode)
        {
            switch ((KeyCode)code)
            {
                case KeyCode.W: cmd = eCmdType.MoveForward; return true;
                case KeyCode.S: cmd = eCmdType.MoveBack; return true;
                case KeyCode.A: cmd = eCmdType.MoveLeft; return true;
                case KeyCode.D: cmd = eCmdType.MoveRight; return true;
                case KeyCode.Space: cmd = eCmdType.Jump; return true;
                case KeyCode.LeftShift:
                case KeyCode.RightShift: cmd = eCmdType.Sprint; return true;
                case KeyCode.C:
                case KeyCode.LeftControl:
                case KeyCode.RightControl: cmd = eCmdType.Crawl; return true;
                case KeyCode.E:
                case KeyCode.F: cmd = eCmdType.Interect1; return true;
                case KeyCode.R:
                case KeyCode.Q: cmd = eCmdType.ThrowItem; return true;
                case KeyCode.Escape: cmd = eCmdType.UIEscape; return true;
                case KeyCode.Return: cmd = eCmdType.UISubmit; return true;
                default: return false;
            }
        }
        return false;
    }

    public static string Describe(PortCustomKeyDef def)
    {
        if (def == null) return "-";
        if (def.bindType == BindAction) return "动作:" + def.action;
        if (def.bindType == BindKeyCode) return "键:" + KeyLabel(def.keyCode);
        if (def.bindType == BindMouse) return "鼠标:" + (def.mouseButton == 0 ? "左键" : (def.mouseButton == 1 ? "右键" : "中键"));
        return "-";
    }

    public static readonly string[] ActionNames = new string[]
    {
        "Jump", "UseItem", "UseItem2", "ThrowItem", "Interect1", "Sprint", "Crawl",
        "ShowAnimations", "ToggleFlashlight", "Menu", "UIEscape", "UISubmit",
        "MoveForward", "MoveBack", "MoveLeft", "MoveRight", "Ctrl", "ShowCursor"
    };

    // 全部键盘按键（不含鼠标/摇杆），顺序按常用程度排列：字母 → 数字 → 功能键 → 编辑控制键 → 符号 → 小键盘
    public static readonly KeyCode[] KeyCodes = new KeyCode[]
    {
        KeyCode.A, KeyCode.B, KeyCode.C, KeyCode.D, KeyCode.E, KeyCode.F, KeyCode.G, KeyCode.H,
        KeyCode.I, KeyCode.J, KeyCode.K, KeyCode.L, KeyCode.M, KeyCode.N, KeyCode.O, KeyCode.P,
        KeyCode.Q, KeyCode.R, KeyCode.S, KeyCode.T, KeyCode.U, KeyCode.V, KeyCode.W, KeyCode.X,
        KeyCode.Y, KeyCode.Z,
        KeyCode.Alpha0, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3, KeyCode.Alpha4,
        KeyCode.Alpha5, KeyCode.Alpha6, KeyCode.Alpha7, KeyCode.Alpha8, KeyCode.Alpha9,
        KeyCode.F1, KeyCode.F2, KeyCode.F3, KeyCode.F4, KeyCode.F5, KeyCode.F6,
        KeyCode.F7, KeyCode.F8, KeyCode.F9, KeyCode.F10, KeyCode.F11, KeyCode.F12,
        KeyCode.F13, KeyCode.F14, KeyCode.F15,
        KeyCode.Escape, KeyCode.Tab, KeyCode.CapsLock, KeyCode.Backspace, KeyCode.Return,
        KeyCode.Space, KeyCode.Insert, KeyCode.Delete, KeyCode.Home, KeyCode.End,
        KeyCode.PageUp, KeyCode.PageDown, KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow,
        KeyCode.Pause, KeyCode.Print, KeyCode.SysReq, KeyCode.Break, KeyCode.Help, KeyCode.Menu,
        KeyCode.Numlock, KeyCode.ScrollLock, KeyCode.Clear,
        KeyCode.LeftShift, KeyCode.RightShift, KeyCode.LeftControl, KeyCode.RightControl,
        KeyCode.LeftAlt, KeyCode.RightAlt, KeyCode.AltGr, KeyCode.LeftWindows, KeyCode.RightWindows,
        KeyCode.LeftApple, KeyCode.RightApple,
        KeyCode.BackQuote, KeyCode.Minus, KeyCode.Equals, KeyCode.LeftBracket, KeyCode.RightBracket,
        KeyCode.Backslash, KeyCode.Semicolon, KeyCode.Quote, KeyCode.Comma, KeyCode.Period, KeyCode.Slash,
        KeyCode.Exclaim, KeyCode.DoubleQuote, KeyCode.Hash, KeyCode.Dollar, KeyCode.Percent, KeyCode.Ampersand,
        KeyCode.LeftParen, KeyCode.RightParen, KeyCode.Asterisk, KeyCode.Plus, KeyCode.Colon, KeyCode.Less,
        KeyCode.Greater, KeyCode.Question, KeyCode.At, KeyCode.Caret, KeyCode.Underscore,
        KeyCode.LeftCurlyBracket, KeyCode.Pipe, KeyCode.RightCurlyBracket, KeyCode.Tilde,
        KeyCode.Keypad0, KeyCode.Keypad1, KeyCode.Keypad2, KeyCode.Keypad3, KeyCode.Keypad4,
        KeyCode.Keypad5, KeyCode.Keypad6, KeyCode.Keypad7, KeyCode.Keypad8, KeyCode.Keypad9,
        KeyCode.KeypadPeriod, KeyCode.KeypadDivide, KeyCode.KeypadMultiply, KeyCode.KeypadMinus,
        KeyCode.KeypadPlus, KeyCode.KeypadEnter, KeyCode.KeypadEquals
    };

    public static string KeyLabel(KeyCode code)
    {
        switch (code)
        {
            case KeyCode.Alpha0: return "0";
            case KeyCode.Alpha1: return "1";
            case KeyCode.Alpha2: return "2";
            case KeyCode.Alpha3: return "3";
            case KeyCode.Alpha4: return "4";
            case KeyCode.Alpha5: return "5";
            case KeyCode.Alpha6: return "6";
            case KeyCode.Alpha7: return "7";
            case KeyCode.Alpha8: return "8";
            case KeyCode.Alpha9: return "9";
            case KeyCode.Space: return "空格";
            case KeyCode.Return: return "回车";
            case KeyCode.Backspace: return "退格";
            case KeyCode.Escape: return "Esc";
            case KeyCode.Delete: return "Del";
            case KeyCode.Insert: return "Ins";
            case KeyCode.UpArrow: return "↑";
            case KeyCode.DownArrow: return "↓";
            case KeyCode.LeftArrow: return "←";
            case KeyCode.RightArrow: return "→";
            case KeyCode.LeftShift: return "左Shift";
            case KeyCode.RightShift: return "右Shift";
            case KeyCode.LeftControl: return "左Ctrl";
            case KeyCode.RightControl: return "右Ctrl";
            case KeyCode.LeftAlt: return "左Alt";
            case KeyCode.RightAlt: return "右Alt";
            case KeyCode.LeftWindows: return "左Win";
            case KeyCode.RightWindows: return "右Win";
            case KeyCode.LeftApple: return "左Cmd";
            case KeyCode.RightApple: return "右Cmd";
            case KeyCode.Quote: return "'";
            case KeyCode.Comma: return ",";
            case KeyCode.Minus: return "-";
            case KeyCode.Period: return ".";
            case KeyCode.Slash: return "/";
            case KeyCode.Semicolon: return ";";
            case KeyCode.Equals: return "=";
            case KeyCode.LeftBracket: return "[";
            case KeyCode.Backslash: return "\\";
            case KeyCode.RightBracket: return "]";
            case KeyCode.BackQuote: return "`";
            case KeyCode.KeypadPeriod: return "小键盘.";
            case KeyCode.KeypadDivide: return "小键盘/";
            case KeyCode.KeypadMultiply: return "小键盘*";
            case KeyCode.KeypadMinus: return "小键盘-";
            case KeyCode.KeypadPlus: return "小键盘+";
            case KeyCode.KeypadEnter: return "小键盘回车";
            case KeyCode.KeypadEquals: return "小键盘=";
            default:
                if (code >= KeyCode.Keypad0 && code <= KeyCode.Keypad9)
                    return "小键盘" + (code - KeyCode.Keypad0);
                return code.ToString();
        }
    }

    public static string KeyLabel(int code)
    {
        return KeyLabel((KeyCode)code);
    }

    public static string ActionChinese(string name)
    {
        switch (name)
        {
            case "Jump": return "跳跃";
            case "UseItem": return "使用道具(左键)";
            case "UseItem2": return "使用道具2(右键)";
            case "ThrowItem": return "投掷";
            case "Interect1": return "互动/确定";
            case "Sprint": return "冲刺(按住)";
            case "Crawl": return "蹲下(按住)";
            case "ShowAnimations": return "表情轮盘(按住)";
            case "ToggleFlashlight": return "手电筒";
            case "Menu": return "暂停菜单";
            case "UIEscape": return "返回";
            case "UISubmit": return "确定";
            case "MoveForward": return "前进 W";
            case "MoveBack": return "后退 S";
            case "MoveLeft": return "左移 A";
            case "MoveRight": return "右移 D";
            case "Ctrl": return "Ctrl";
            case "ShowCursor": return "显示光标";
            default: return name;
        }
    }
}
