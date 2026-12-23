using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 触屏输入桥：TouchHud 每帧写入，InputManager 补丁读取。
/// 未接管的按钮/轴会回落给 Rewired（键鼠、手柄仍可用），不会破坏原有输入。
/// </summary>
public static class TouchInputBridge
{
    /// <summary>由 TouchBootstrap 在移动平台自动置 true。</summary>
    public static bool Active;

    /// <summary>摇杆方向：x = 右为正，y = 前为正，长度 0~1。</summary>
    public static Vector2 MoveVector;

    /// <summary>InputManager.ReadMovementDirection 的替代值。</summary>
    public static Vector3 MoveDirection => new Vector3(MoveVector.x, 0f, MoveVector.y);

    /// <summary>表情轮盘按住手指的屏幕位置（禁用触摸转鼠标后，轮盘靠它判断方向）。</summary>
    public static Vector2 PointerPosition;
    public static bool HasPointerPosition;

    /// <summary>按住类按钮的当前状态（供 ReadActionButton 轮询）。</summary>
    private static readonly Dictionary<string, bool> Held = new Dictionary<string, bool>();
    /// <summary>按下/抬起的帧号，用于精确的 Down/Up 边沿。</summary>
    private static readonly Dictionary<string, int> DownFrame = new Dictionary<string, int>();
    private static readonly Dictionary<string, int> UpFrame = new Dictionary<string, int>();

    public static void SetButton(string action, bool pressed)
    {
        if (string.IsNullOrEmpty(action)) return;

        bool was;
        Held.TryGetValue(action, out was);
        if (pressed == was) return;

        Held[action] = pressed;
        if (pressed) DownFrame[action] = Time.frameCount;
        else UpFrame[action] = Time.frameCount;
    }

    public static void ReleaseAll()
    {
        var keys = new List<string>(Held.Keys);
        for (int i = 0; i < keys.Count; i++) SetButton(keys[i], false);
        MoveVector = Vector2.zero;
    }

    public static bool TryGetButton(string action, out bool value)
    {
        value = false;
        if (!Active || string.IsNullOrEmpty(action)) return false;
        return Held.TryGetValue(action, out value);
    }

    public static bool TryGetButtonDown(string action, out bool value)
    {
        value = false;
        if (!Active || string.IsNullOrEmpty(action)) return false;
        int frame;
        if (!DownFrame.TryGetValue(action, out frame)) return false;
        value = Held.TryGetValue(action, out var now) && now && frame == Time.frameCount;
        return true;
    }

    public static bool TryGetButtonUp(string action, out bool value)
    {
        value = false;
        if (!Active || string.IsNullOrEmpty(action)) return false;
        int frame;
        if (!UpFrame.TryGetValue(action, out frame)) return false;
        value = frame == Time.frameCount;
        return true;
    }
}
