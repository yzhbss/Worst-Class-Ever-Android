using UnityEngine;

/// <summary>
/// Android 移植：原场景没有挂 FMOD StudioListener，导致 3D 音频听不到。
/// 这里在运行时把监听器挂到主相机上，并随相机切换自动迁移。
/// </summary>
public class PortAudioListener : MonoBehaviour
{
    private static PortAudioListener s_inst;
    private Camera s_camera;
    private FMODUnity.StudioListener s_listener;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        if (Application.platform != RuntimePlatform.Android) return;
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (s_inst != null) return;
        var go = new GameObject("PortAudioListener");
        DontDestroyOnLoad(go);
        s_inst = go.AddComponent<PortAudioListener>();
    }

    private void Update()
    {
        Camera cam = null;
        if (MonoSingletonT<SceneManager>.IsSingletonActive())
        {
            cam = MonoSingletonT<SceneManager>.Instance.MainCamera;
        }
        if (cam == null) cam = Camera.main;
        if (cam == null || cam == s_camera) return;

        if (s_listener != null && s_listener.gameObject != cam.gameObject)
        {
            Object.Destroy(s_listener);
        }
        s_camera = cam;
        s_listener = cam.GetComponent<FMODUnity.StudioListener>();
        if (s_listener == null)
        {
            s_listener = cam.gameObject.AddComponent<FMODUnity.StudioListener>();
            Debug.Log("[Port] 已为主相机添加 FMOD StudioListener: " + cam.name);
        }
    }
}
