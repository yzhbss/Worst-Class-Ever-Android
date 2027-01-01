using UnityEngine;

/// <summary>
/// 移动端自动装配触屏 HUD，不需要改任何场景。
/// 桌面端不生效，避免影响原有键鼠玩法。
/// </summary>
public static class TouchBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        if (!Application.isMobilePlatform) return;

        Application.targetFrameRate = 60;
        Screen.sleepTimeout = SleepTimeout.NeverSleep;

        Create();
    }

    /// <summary>手动创建（可在自己的启动脚本里调用）。</summary>
    public static void Create()
    {
        if (Object.FindObjectOfType<TouchHud>() == null)
        {
            var go = new GameObject("TouchHud");
            Object.DontDestroyOnLoad(go);
            go.AddComponent<TouchHud>();
        }

        NicknamePanel.EnsureCreated();
        PortLanDiscovery.EnsureCreated();
        PortAudioListener.EnsureCreated();
        try { PortModFloatWindow.EnsureCreated(); } catch (System.Exception) { }
        try { PortDllPatchRunner.EnsureCreated(); } catch (System.Exception) { }
    }
}
