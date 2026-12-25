using System;
using UnityEngine;

/// <summary>
/// 移植补丁：FMOD 2.03 的 Android 原生库(libfmod.so)在创建 Studio System 之前，
/// 要求 Java 层已执行 org.fmod.FMOD.init(Context)（fmod.jar 中 FMOD.gContext 被写入，
/// 原生层通过它注册耳机/音频设备回调并经 JNI 创建 AudioTrack）。
/// 若未调用，FMOD_Studio_System_Create 会返回 ERR_INTERNAL（日志 "An error occurred in the FMOD system"）。
/// 在进入任何场景前完成初始化，保证早于 AudioManager / StudioListener 的首次 FMOD 访问。
/// </summary>
public static class PortFmodJniInit
{
    private static bool s_done;
    private static bool s_failed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void AutoInit()
    {
        EnsureInitialized();
    }

    public static void EnsureInitialized()
    {
        if (s_done || s_failed) return;
#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject activity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                if (activity == null)
                {
                    Debug.LogWarning("[Port] UnityPlayer.currentActivity 为空，FMOD.init 稍后重试");
                    return;
                }
                using (AndroidJavaClass fmodJava = new AndroidJavaClass("org.fmod.FMOD"))
                {
                    fmodJava.CallStatic("init", activity);
                }
            }
            s_done = true;
            Debug.Log("[Port] org.fmod.FMOD.init(activity) 完成");
        }
        catch (Exception ex)
        {
            s_failed = true;
            Debug.LogError("[Port] org.fmod.FMOD.init 失败（fmod.jar 是否打入 APK？）: " + ex);
        }
#else
        s_done = true;
#endif
    }
}
