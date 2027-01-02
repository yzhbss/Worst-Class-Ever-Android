using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Android 移植版配置资源兜底包。
///
/// 1.5.x 工程的 Resources/Config/*.asset 在 Android BuildPlayer 时仅有一小部分被编入
/// Resources 索引（其余 Resources.Load 返回 null，导致 Missing setting / 场景加载失败），
/// 强制重导、改目录名均无效。构建期改为把这些配置资产复制打包成独立的
/// portsettings.unity3d（由 PortBundleBootstrap 一并解压到 persistentDataPath），
/// 运行时由本类按资产名加载，供 ConfigManager 在 Resources.Load 为空时取用。
/// </summary>
public static class PortConfigBundle
{
    public const string FolderName = "PortBundles";
    public const string BundleVersion = "v150-android-4";
    private const string BundleName = "portsettings.unity3d";

    private static AssetBundle s_bundle;
    private static Dictionary<string, UnityEngine.Object> s_assets;
    private static bool s_initialized;

    public static string BundlePath
    {
        get { return Path.Combine(Application.persistentDataPath, Path.Combine(FolderName, BundleVersion, BundleName)); }
    }

    public static T Load<T>(string assetName) where T : UnityEngine.Object
    {
        try
        {
            if (!s_initialized) Initialize();
            UnityEngine.Object obj;
            if (s_assets != null && s_assets.TryGetValue(assetName, out obj) && obj is T)
            {
                return (T)obj;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Port] 从配置包读取 " + assetName + " 失败: " + e.Message);
        }
        return null;
    }

    private static void Initialize()
    {
        s_initialized = true;
        string path = BundlePath;
        if (!File.Exists(path))
        {
            Debug.LogWarning("[Port] 配置包未解压: " + path);
            return;
        }
        s_bundle = AssetBundle.LoadFromFile(path);
        if (s_bundle == null)
        {
            Debug.LogError("[Port] 无法打开配置包: " + path);
            return;
        }
        s_assets = new Dictionary<string, UnityEngine.Object>(StringComparer.OrdinalIgnoreCase);
        UnityEngine.Object[] all = s_bundle.LoadAllAssets<UnityEngine.Object>();
        for (int i = 0; i < all.Length; i++)
        {
            UnityEngine.Object o = all[i];
            if (o == null) continue;
            s_assets[o.name] = o;
        }
        Debug.Log("[Port] 配置包已加载：" + s_assets.Count + " 个资产，" + path);
    }
}
