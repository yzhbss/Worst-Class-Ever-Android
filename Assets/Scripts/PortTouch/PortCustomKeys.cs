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
    public int version = 1;
    public List<PortCustomKeyDef> keys = new List<PortCustomKeyDef>();
    public List<PortKeyBinding> bindings = new List<PortKeyBinding>();
}

public static class PortCustomKeys
{
    public const int BindAction = 0;
    public const int BindKeyCode = 1;
    public const int BindMouse = 2;

    public const int CornerRightBottom = 0;
    public const int CornerRightTop = 1;

    public static string ConfigPath => Path.Combine(Application.persistentDataPath, "PortCustomKeys.json");

    public static string BuiltInId(eCmdType cmd, string label, int corner)
    {
        return "b:" + (int)cmd + ":" + label + ":" + corner;
    }

    public static PortCustomKeyConfig Load()
    {
        PortCustomKeyConfig cfg = null;
        try
        {
            if (File.Exists(ConfigPath))
                cfg = JsonUtility.FromJson<PortCustomKeyConfig>(File.ReadAllText(ConfigPath));
        }
        catch { }
        if (cfg == null || cfg.keys == null) cfg = Default();
        if (cfg.bindings == null) cfg.bindings = new List<PortKeyBinding>();
        return cfg;
    }

    public static void Save(PortCustomKeyConfig cfg)
    {
        if (cfg == null) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ConfigPath));
            string tmp = ConfigPath + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(cfg, true));
            if (File.Exists(ConfigPath)) File.Replace(tmp, ConfigPath, null);
            else File.Move(tmp, ConfigPath);
        }
        catch { }
    }

    public static PortCustomKeyConfig Default()
    {
        var cfg = new PortCustomKeyConfig();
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
        cfg.keys.Add(Make(BuiltInId(eCmdType.ThrowItem, "退出", 0), "退出", BindAction, eCmdType.ThrowItem.ToString(), 0, 0, false, 0.450f, 0.415f, 0.044f, 0, 1f));

        // 键码/鼠标 → 游戏动作的默认映射（可在悬浮窗里改）
        cfg.bindings.Clear();
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.W, eCmdType.MoveForward.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.S, eCmdType.MoveBack.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.A, eCmdType.MoveLeft.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.D, eCmdType.MoveRight.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.Space, eCmdType.Jump.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.LeftShift, eCmdType.Sprint.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.C, eCmdType.Crawl.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.E, eCmdType.Interect1.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.R, eCmdType.ThrowItem.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.F, eCmdType.ToggleFlashlight.ToString()));
        cfg.bindings.Add(Bind(BindKeyCode, (int)KeyCode.Escape, eCmdType.UIEscape.ToString()));
        cfg.bindings.Add(Bind(BindMouse, 0, eCmdType.UseItem.ToString()));
        cfg.bindings.Add(Bind(BindMouse, 1, eCmdType.UseItem2.ToString()));
        cfg.bindings.Add(Bind(BindMouse, 2, eCmdType.Interect1.ToString()));
        return cfg;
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
        if (def.bindType == BindKeyCode) return "键:" + ((KeyCode)def.keyCode).ToString();
        if (def.bindType == BindMouse) return "鼠标:" + (def.mouseButton == 0 ? "左键" : (def.mouseButton == 1 ? "右键" : "中键"));
        return "-";
    }

    public static readonly string[] ActionNames = new string[]
    {
        "Jump", "UseItem", "UseItem2", "ThrowItem", "Interect1", "Sprint", "Crawl",
        "ShowAnimations", "ToggleFlashlight", "Menu", "UIEscape", "UISubmit",
        "MoveForward", "MoveBack", "MoveLeft", "MoveRight", "Ctrl", "ShowCursor"
    };

    public static readonly KeyCode[] KeyCodes = new KeyCode[]
    {
        KeyCode.W, KeyCode.A, KeyCode.S, KeyCode.D, KeyCode.Space, KeyCode.LeftShift, KeyCode.RightShift,
        KeyCode.C, KeyCode.LeftControl, KeyCode.E, KeyCode.F, KeyCode.R, KeyCode.Q,
        KeyCode.Escape, KeyCode.Return, KeyCode.Tab, KeyCode.Alpha1, KeyCode.Alpha2, KeyCode.Alpha3,
        KeyCode.UpArrow, KeyCode.DownArrow, KeyCode.LeftArrow, KeyCode.RightArrow
    };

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
