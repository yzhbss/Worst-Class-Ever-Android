#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Android 打包入口。菜单栏「移植」下两项，或无头命令行调用：
///   Unity -batchmode -nographics -quit -projectPath . -executeMethod AndroidBuilder.BuildApk
/// </summary>
public static class AndroidBuilder
{
    private const string PackageName = "com.funcore.worstclassever";
    private const string OutputDir = "Build";
    private const string ApkName = "WorstClassEver.apk";
    private const string EntryScene = "Assets/Scenes/level0.unity";   // 启动场景（GameRoot / SteamManager）

    [MenuItem("移植/1. 应用 Android 配置", false, 1)]
    public static void ApplySettings()
    {
        PlayerSettings.productName = "Worst Class Ever";
        PlayerSettings.companyName = "Funcore Games";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, PackageName);
        PlayerSettings.bundleVersion = "1.5.0";
        PlayerSettings.Android.bundleVersionCode = 154;   // 必须为正整数，工程里原为 0 导致 Gradle 配置失败

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.use32BitDisplayBuffer = true;
        PlayerSettings.resizableWindow = true;

        // ARM64 只能走 IL2CPP（2022.3 的 Android Mono 只支持 ARMv7）。
        // 第三方 DLL 已修补掉两处 IL2CPP 元数据硬伤（见 README_GITHUB_ACTIONS.md）：
        //   0Harmony.dll   移除 IntPtr/UIntPtr 类型字段的 Constant 元数据
        //   Rewired_Core.dll 移除 Axis 中重复覆盖 Element.excludeFromPolling 的显式实现
        // 裁剪保持 Disabled，保住 TouchHud 的反射读取和 mod 加载。
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetManagedStrippingLevel(BuildTargetGroup.Android, ManagedStrippingLevel.Disabled);
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.Android.forceSDCardPermission = true;
        PlayerSettings.Android.blitType = AndroidBlitType.Always;

        // 固定 OpenGL ES 3，禁用 Vulkan：移植工程的 URP 自定义 RendererFeature / 后处理在部分机型
        // 的 Vulkan 驱动下会导致相机输出黑屏（3D 不显示、UI 仍可见），GLES3 兼容性最好。
        try
        {
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,
                new[] { UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            Debug.Log("[Port] Android Graphics API 固定为 OpenGLES3");
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Port] 设置 Graphics API 失败: " + e.Message);
        }

        // 运行时通过 Shader.Find 取用的 URP/内置着色器补进 Always Included Shaders，
        // 避免 AssetBundle 之外的运行时材质拿不到 shader。
        try { EnsureAlwaysIncludedShaders(); }
        catch (Exception e) { Debug.LogWarning("[Port] 补充 Always Included Shaders 失败: " + e.Message); }

        AssetDatabase.SaveAssets();
        Debug.Log("[Port] Android 配置已应用：横屏 / 架构=" + PlayerSettings.Android.targetArchitectures
            + " / 后端=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android)
            + " / minSdk=" + PlayerSettings.Android.minSdkVersion + " / " + PackageName);
    }

    /// <summary>
    /// 1.5.x 移植后出现过 Resources/config 下的 ScriptableObject 配置（SprintSetting / MovementSetting 等）
    /// 没被打进构建的问题：运行期 Resources.Load 返回 null，配置加载抛「Missing setting」导致场景加载失败。
    /// 成因是 AssetRipper 导出时存在大小写重复目录（Assets/resources 与 Assets/Resources），
    /// 去重后 Library 里部分资产仍缓存着旧的（已删除的）小写路径，构建枚举 Resources 时把它们漏掉。
    /// 这里在构建前对这些配置文件逐个强制重导（不改 GUID），并校验它们确实以 Resources 路径存在于
    /// AssetDatabase 且没有被误标为 AssetBundle。
    /// </summary>
    private static void EnsureResourceSettingsImported()
    {
        const string dir = "Assets/Resources/Config";
        try
        {
            if (!Directory.Exists(dir))
            {
                Debug.LogError("[Port] 找不到配置资源目录 " + dir);
                return;
            }
            var expected = new List<string>();
            foreach (string f in Directory.GetFiles(dir))
            {
                if (f.EndsWith(".meta", StringComparison.OrdinalIgnoreCase)) continue;
                expected.Add(f.Replace('\\', '/'));
            }
            expected.Sort(StringComparer.Ordinal);
            int reimported = 0;
            foreach (string rel in expected)
            {
                try
                {
                    AssetDatabase.ImportAsset(rel, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                    reimported++;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("[Port] 重导配置资源失败 " + rel + ": " + e.Message);
                }
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var all = new HashSet<string>(AssetDatabase.GetAllAssetPaths(), StringComparer.Ordinal);
            var notInDb = new List<string>();
            var bundled = new List<string>();
            var unloaded = new List<string>();
            foreach (string rel in expected)
            {
                if (!all.Contains(rel)) { notInDb.Add(rel); continue; }
                string implicitBundle = AssetDatabase.GetImplicitAssetBundleName(rel);
                if (!string.IsNullOrEmpty(implicitBundle)) bundled.Add(rel + " -> " + implicitBundle);
                UnityEngine.Object obj = AssetDatabase.LoadMainAssetAtPath(rel);
                if (obj == null) unloaded.Add(rel);
            }
            Debug.Log("[Port] 配置资源强制重导完成：总数=" + expected.Count + "，重导=" + reimported
                + "，AssetDatabase 未登记=" + notInDb.Count + "，被标入 AssetBundle=" + bundled.Count
                + "，加载为空=" + unloaded.Count);
            if (notInDb.Count > 0)
            {
                Debug.LogError("[Port] 以下配置资源未登记到 AssetDatabase（会被 Resources 构建漏掉）：" + string.Join(", ", notInDb.ToArray()));
            }
            if (bundled.Count > 0)
            {
                Debug.LogError("[Port] 以下配置资源被标进 AssetBundle（Resources.Load 会拿不到）：" + string.Join(", ", bundled.ToArray()));
            }
            if (unloaded.Count > 0)
            {
                Debug.LogError("[Port] 以下配置资源导入后加载为空：", null);
                foreach (string u in unloaded) Debug.LogError("    " + u);
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Port] 配置资源强制重导异常: " + e);
        }
    }

    /// <summary>
    /// 某些冷启动/批量导入路径下 Unity 2022.3 未初始化 EditorCompilation.outputDirectory，
    /// 导致 BuildAssetBundles / BuildPlayer 报 “Must set an output directory through
    /// SetCompileScriptsOutputDirectory before compiling” 并在取兼容程序集时空引用段错误。
    /// 这里通过反射补齐与 Unity 播放器编译一致的目录，避免构建流程中断。
    /// </summary>
    private static void EnsureCompileScriptsOutputDirectory()
    {
        try
        {
            var t = typeof(Editor).Assembly.GetType("UnityEditor.Scripting.ScriptCompilation.EditorCompilationInterface");
            if (t == null) { Debug.LogWarning("[Port] 未找到 EditorCompilationInterface"); return; }
            var flags = System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            var get = t.GetMethod("GetCompileScriptsOutputDirectory", flags);
            var set = t.GetMethod("SetCompileScriptsOutputDirectory", flags);
            if (get == null || set == null) { Debug.LogWarning("[Port] 未找到编译输出目录访问器"); return; }
            string current = null;
            try { current = get.Invoke(null, null) as string; } catch { }
            if (string.IsNullOrEmpty(current))
            {
                const string dir = "Library/PlayerScriptAssemblies";
                Directory.CreateDirectory(dir);
                set.Invoke(null, new object[] { dir });
                Debug.Log("[Port] 初始化脚本编译输出目录: " + dir);
            }
            else
            {
                Debug.Log("[Port] 脚本编译输出目录已就绪: " + current);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Port] 初始化脚本编译输出目录失败: " + e.Message);
        }
    }

    /// <summary>
    /// CI 第一轮预热：完整同步导入 1.5.1 新增资源，避免第二轮 -executeMethod 在初始导入/编译
    /// 尚未收尾时进入，导致域句柄失效（GUI.DoSetSkin / AndroidBuildPostprocessor 空引用）。
    /// </summary>
    public static void Warmup()
    {
        Directory.CreateDirectory(OutputDir);
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            EnsureResourceSettingsImported();
            Debug.Log("[Port] Warmup 完成：资源导入已同步，isCompiling=" + EditorApplication.isCompiling
                + " isUpdating=" + EditorApplication.isUpdating);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Port] Warmup 刷新失败: " + e.Message);
        }
    }

    [MenuItem("移植/2. 构建 APK", false, 2)]
    public static void BuildApk()
    {
        // 冷启动/半成品 Library 缓存时，-executeMethod 可能在后台资源导入尚未结束时进入。
        // 此时直接调用 BuildPipeline 会触发 “SetCompileScriptsOutputDirectory” 异常并导致
        // 播放器脚本编译状态损坏（后续 BuildPlayer 直接段错误）。先同步收尾资源导入再继续。
        var swImport = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Port] 启动同步刷新资源失败: " + e.Message);
        }
        Debug.Log("[Port] 启动资源同步完成，用时 " + swImport.Elapsed.TotalSeconds.ToString("F1") + "s，isCompiling=" + EditorApplication.isCompiling + " isUpdating=" + EditorApplication.isUpdating);
        EnsureCompileScriptsOutputDirectory();
        EnsureResourceSettingsImported();

        // 关键：PlayerSettings.Android.* 写入的是「当前激活平台」对应的配置。
        // CI 里工程刚检出时激活平台是 Standalone，直接设置会导致切到 Android 后
        // AndroidTargetArchitectures 仍为 0（报 Target architecture not specified）。
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Debug.Log("[Port] 切换激活平台到 Android: " + switched + "，当前=" + EditorUserBuildSettings.activeBuildTarget);
        }

        ApplySettings();

        // 二次兜底：若仍为空则强制写入并立即校验
        if ((int)PlayerSettings.Android.targetArchitectures == 0)
        {
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            AssetDatabase.SaveAssets();
        }
        AndroidArchitecture arch = PlayerSettings.Android.targetArchitectures;
        Debug.Log("[Port] 构建前校验：target=" + EditorUserBuildSettings.activeBuildTarget
            + " arch=" + arch + " backend=" + PlayerSettings.GetScriptingBackend(BuildTargetGroup.Android));
        if ((int)arch == 0)
        {
            Debug.LogError("[Port] Android 架构仍为空，终止构建");
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        try
        {
            RebuildAndroidBundles();
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogError("[Port] 重建 Android 资源包失败: " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
            return;
        }

        EnsureScenes();

        if (!Directory.Exists(OutputDir)) Directory.CreateDirectory(OutputDir);
        string path = Path.Combine(OutputDir, ApkName);

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = path,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;

        if (summary.result == BuildResult.Succeeded)
        {
            Debug.Log(string.Format("[Port] 构建成功: {0} ({1:F1} MB, {2:F0}s)",
                path, summary.totalSize / 1048576f, summary.totalTime.TotalSeconds));
            return;
        }

        Debug.LogError("[Port] 构建失败: " + summary.result + "，错误数 " + summary.totalErrors);
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(1);   // 让 CI 拿到失败状态，而不是 -quit 返回 0
        }
    }

    /// <summary>
    /// Build Settings 只放启动场景 level0。
    /// 其余场景（GameLogin / 101_ClassroomScene / GameLevel ...）由 libx 从
    /// StreamingAssets 的 AssetBundle 按 tbscene.json 加载，不需要进 Build Settings；
    /// 把 84 个场景都塞进来只会让 APK 多出几 GB 且毫无用处。
    /// </summary>
    private static void EnsureScenes()
    {
        if (File.Exists(EntryScene))
        {
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(EntryScene, true) };
            Debug.Log("[Port] Build Settings 场景：仅 " + EntryScene);
            return;
        }

        // 兜底：入口场景缺失时，取 Assets/Scenes 下的场景
        string[] guids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        var scenes = guids
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".unity"))
            .OrderBy(p => p)
            .Select(p => new EditorBuildSettingsScene(p, true))
            .ToArray();
        EditorBuildSettings.scenes = scenes;
        Debug.LogWarning("[Port] 未找到 " + EntryScene + "，已退回到 Assets/Scenes 全部场景（" + scenes.Length + " 个）");
    }

    /// <summary>
    /// 原工程 StreamingAssets 里的 *.unity3d 是 Windows 目标平台构建的（Bundle 内部 target_platform=StandaloneWindows64），
    /// Android 无法加载，且 Android 的 StreamingAssets 位于 APK 内无法直接 AssetBundle.LoadFromFile。
    /// 这里在打包前按 Android 目标重新生成全部资源包（资产归属以 Assets/Manifest.asset 为准，未列出的按 .meta 的 assetBundleName 补齐，
    /// 缺失资源的空包用占位资产生成空包，避免运行时依赖链加载失败）。
    /// 运行时由 PortBundleBootstrap 首次启动从 APK 解压到 persistentDataPath 后加载。
    /// </summary>
    private static void RebuildAndroidBundles()
    {
        string manifestPath = "Assets/Manifest.asset";
        if (!File.Exists(manifestPath)) throw new Exception("找不到 " + manifestPath);

        var dirs = new List<string>();
        var mAssets = new List<string[]>();
        var mBundles = new List<string>();
        int section = 0;
        string curName = null; int curBundle = -1; int curDir = -1;
        foreach (string raw in File.ReadAllLines(manifestPath))
        {
            string t = raw.TrimEnd();
            string trim = t.Trim();
            if (trim == "dirs:" || trim == "assets:" || trim == "bundles:")
            {
                if (curName != null)
                {
                    mAssets.Add(new[] { curName, curBundle.ToString(), curDir.ToString() });
                    curName = null; curBundle = -1; curDir = -1;
                }
                section = trim == "dirs:" ? 1 : (trim == "assets:" ? 2 : 3);
                continue;
            }
            if (section == 1)
            {
                if (t.StartsWith("  - "))
                {
                    string d = t.Substring(4).Trim().Trim('"', '\'');
                    dirs.Add(d);
                }
            }
            else if (section == 2)
            {
                if (t.StartsWith("  - name: "))
                {
                    if (curName != null)
                    {
                        mAssets.Add(new[] { curName, curBundle.ToString(), curDir.ToString() });
                        curBundle = -1; curDir = -1;
                    }
                    curName = t.Substring(10);
                }
                else if (t.StartsWith("    bundle: ")) int.TryParse(t.Substring(12).Trim(), out curBundle);
                else if (t.StartsWith("    dir: ")) int.TryParse(t.Substring(9).Trim(), out curDir);
            }
            else if (section == 3)
            {
                if (t.StartsWith("  - name: ")) mBundles.Add(t.Substring(10).Trim());
            }
        }
        if (curName != null)
        {
            mAssets.Add(new[] { curName, curBundle.ToString(), curDir.ToString() });
        }
        UnityEngine.Debug.Log("[Port] 读取 Manifest：dirs=" + dirs.Count + " assets=" + mAssets.Count + " bundles=" + mBundles.Count);

        var actualByLower = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string ap in AssetDatabase.GetAllAssetPaths())
        {
            if (!ap.StartsWith("Assets/")) continue;
            if (AssetDatabase.IsValidFolder(ap)) continue;
            actualByLower[ap.Replace('\\', '/').ToLowerInvariant()] = ap.Replace('\\', '/');
        }

        var bundleAssets = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        foreach (string b in mBundles) if (!bundleAssets.ContainsKey(b)) bundleAssets[b] = new HashSet<string>();
        var assetOwner = new Dictionary<string, string>(StringComparer.Ordinal);

        int unresolved = 0;
        var resolvedRows = new List<KeyValuePair<string, string>>();
        foreach (var row in mAssets)
        {
            int bi, di;
            if (!int.TryParse(row[1], out bi) || !int.TryParse(row[2], out di)) continue;
            if (bi < 0 || bi >= mBundles.Count || di < 0 || di >= dirs.Count) continue;
            string logical = dirs[di] + "/" + row[0];
            string ap = ResolveAssetPath(logical, actualByLower);
            if (ap == null) { unresolved++; continue; }
            resolvedRows.Add(new KeyValuePair<string, string>(ap, mBundles[bi]));
        }

        // Unity 不允许场景与普通资产放进同一个 AssetBundle，因此先标出含场景的包。
        var bundleHasScene = new HashSet<string>(StringComparer.Ordinal);
        foreach (var kv in resolvedRows)
        {
            if (IsEditorOnlyAsset(kv.Key)) continue;
            if (IsSceneAsset(kv.Key)) bundleHasScene.Add(kv.Value);
        }

        int editorSkipped = 0;
        int mixedDeferred = 0;
        var deferredMixed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var kv in resolvedRows)
        {
            string ap = kv.Key;
            string bundle = kv.Value;
            if (IsEditorOnlyAsset(ap)) { editorSkipped++; continue; }
            if (assetOwner.ContainsKey(ap)) continue;
            if (!IsSceneAsset(ap) && bundleHasScene.Contains(bundle))
            {
                // 旧 Manifest 把部分普通资产挂在场景包里；改交给 .meta 的 assetBundleName 决定归属。
                mixedDeferred++;
                deferredMixed.Add(ap);
                continue;
            }
            if (!bundleAssets.ContainsKey(bundle)) bundleAssets[bundle] = new HashSet<string>();
            bundleAssets[bundle].Add(ap);
            assetOwner[ap] = bundle;
        }

        int metaAdded = 0;
        int metaConflictSkipped = 0;
        foreach (string ap in actualByLower.Values)
        {
            if (ap.StartsWith("Assets/StreamingAssets/")) continue;
            if (assetOwner.ContainsKey(ap)) continue;
            if (IsEditorOnlyAsset(ap)) continue;
            string label = AssetDatabase.GetImplicitAssetBundleName(ap);
            if (string.IsNullOrEmpty(label)) continue;
            if (!IsSceneAsset(ap) && bundleHasScene.Contains(label)) { metaConflictSkipped++; continue; }
            if (!bundleAssets.ContainsKey(label)) bundleAssets[label] = new HashSet<string>();
            bundleAssets[label].Add(ap);
            assetOwner[ap] = label;
            metaAdded++;
        }
        int droppedMixed = 0;
        foreach (string ap in deferredMixed)
        {
            if (!assetOwner.ContainsKey(ap)) droppedMixed++;
        }

        // 场景引用的辅助资产（AssetRipper 导出的 Assets/Mesh、Assets/Material、Assets/Texture2D 等）
        // 既不在 Manifest 里、也没有 assetBundleName，之前完全没有进包：运行时 1 万多个
        // MeshRenderer（桌椅/黑板/大巴等）引用的网格全部丢失，只剩合并过的墙体。
        // 这里对已打包的场景做 GUID 引用闭包，把未归属的普通资产统一并入场景依赖包 a5c1e9d3。
        const string SceneExtraBundle = "a5c1e9d3b7f84c2a9e6d0b4f8a2c6e1d.unity3d";
        int sceneExtraAdded = 0;
        try
        {
            sceneExtraAdded = AddSceneReferenceClosure(SceneExtraBundle, actualByLower.Values, assetOwner, bundleAssets);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Port] 场景引用闭包补充失败: " + e);
        }

        try
        {
            EnsureTeacherAnimPack(actualByLower.Values, assetOwner, bundleAssets);
        }
        catch (Exception e)
        {
            Debug.LogError("[Port] 老师动作包完整性校验失败: " + e);
            throw;
        }

        // Android BuildPlayer 只把 Resources/Config 中极少数资产编进 Resources 索引，
        // 其余 Resources.Load 返回 null（强制重导/改目录名均无效）。
        // 把配置资产复制一份到非 Resources 目录，单独打进 portsettings.unity3d，
        // 运行时由 PortConfigBundle 按资产名加载，彻底绕开 Resources 索引缺失。
        string cfgSrcDir = "Assets/Resources/Config";
        string cfgStageDir = "Assets/PortSettingsSource";
        const string ConfigBundle = "portsettings.unity3d";
        if (Directory.Exists(cfgSrcDir))
        {
            if (AssetDatabase.IsValidFolder(cfgStageDir)) AssetDatabase.DeleteAsset(cfgStageDir);
            Directory.CreateDirectory(cfgStageDir);
            if (!bundleAssets.ContainsKey(ConfigBundle)) bundleAssets[ConfigBundle] = new HashSet<string>();
            int cfgCount = 0;
            foreach (string f in Directory.GetFiles(cfgSrcDir, "*.asset"))
            {
                string dst = Path.Combine(cfgStageDir, Path.GetFileName(f)).Replace('\\', '/');
                File.Copy(f, dst, true);
                AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
                bundleAssets[ConfigBundle].Add(dst);
                assetOwner[dst] = ConfigBundle;
                cfgCount++;
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[Port] 配置资产独立打包：" + cfgCount + " 个 -> " + ConfigBundle);
        }

        string stubDir = "Assets/PortBundleStub";
        if (AssetDatabase.IsValidFolder(stubDir)) AssetDatabase.DeleteAsset(stubDir);
        var emptyBundles = bundleAssets.Where(kv => kv.Value.Count == 0).Select(kv => kv.Key).OrderBy(x => x, StringComparer.Ordinal).ToList();
        if (emptyBundles.Count > 0)
        {
            Directory.CreateDirectory(stubDir);
            for (int i = 0; i < emptyBundles.Count; i++)
            {
                string p = stubDir + "/stub_" + i.ToString("D3") + ".txt";
                File.WriteAllText(p, "stub for " + emptyBundles[i]);
                AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
                bundleAssets[emptyBundles[i]].Add(p);
            }
            // 不再调用全量 AssetDatabase.Refresh()：ForceSynchronousImport 已完成登记，
            // 构建 AssetBundle 前触发表面刷新会打断脚本编译状态。
            AssetDatabase.SaveAssets();
        }

        var builds = bundleAssets.OrderBy(kv => kv.Key, StringComparer.Ordinal)
            .Select(kv => new AssetBundleBuild
            {
                assetBundleName = kv.Key,
                assetNames = kv.Value.OrderBy(x => x, StringComparer.Ordinal).ToArray()
            }).ToArray();

        string outDir = Path.Combine(OutputDir, "AndroidBundles");
        if (Directory.Exists(outDir)) Directory.Delete(outDir, true);
        Directory.CreateDirectory(outDir);
        UnityEngine.Debug.Log("[Port] 开始重建 Android AssetBundle：bundles=" + builds.Length + " assets=" + builds.Sum(b => b.assetNames.Length)
            + "（Manifest 未解析=" + unresolved + "，meta 补充资产=" + metaAdded + "，空包占位=" + emptyBundles.Count
            + "，跳过编辑器资产=" + editorSkipped + "，场景包冲突转出=" + mixedDeferred + "，转出未归属=" + droppedMixed + "，meta 冲突跳过=" + metaConflictSkipped + "，场景引用闭包补充=" + sceneExtraAdded + "）");
        var sw = System.Diagnostics.Stopwatch.StartNew();
        AssetBundleManifest abm = BuildPipeline.BuildAssetBundles(outDir, builds, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.Android);
        if (abm == null) throw new Exception("BuildPipeline.BuildAssetBundles 返回 null");
        UnityEngine.Debug.Log("[Port] Android AssetBundle 构建完成，用时 " + sw.Elapsed.TotalSeconds.ToString("F1") + "s");

        string sa = "Assets/StreamingAssets";
        Directory.CreateDirectory(sa);
        foreach (string f in Directory.GetFiles(sa))
        {
            string n = Path.GetFileName(f);
            if (n.EndsWith(".unity3d", StringComparison.OrdinalIgnoreCase) || n.EndsWith(".unity3d.manifest", StringComparison.OrdinalIgnoreCase)
                || n == "Windows" || n == "Windows.manifest")
            {
                File.Delete(f);
                // 连同 .meta 一起删除，避免留下“asset 不存在”的孤儿 meta 让 Refresh 反复报错
                string meta = f + ".meta";
                if (File.Exists(meta)) File.Delete(meta);
            }
        }
        var wanted = new HashSet<string>(bundleAssets.Keys, StringComparer.Ordinal);
        int copied = 0; long bytes = 0;
        foreach (string f in Directory.GetFiles(outDir))
        {
            string n = Path.GetFileName(f);
            if (!wanted.Contains(n)) continue;
            string dst = Path.Combine(sa, n);
            File.Copy(f, dst, true);
            copied++;
            bytes += new FileInfo(dst).Length;
        }
        UnityEngine.Debug.Log("[Port] Android AssetBundle 已替换到 StreamingAssets：文件=" + copied + "，总大小=" + (bytes / 1048576.0).ToString("F1") + " MB");
        // 运行时解压名单必须与本轮构建出的资源包完全一致：名单少一个包，那次启动就会缺资源，
        // 轻则模型丢失，重则场景依赖加载失败停在蓝屏。不一致时直接让构建失败并打印差异。
        ValidateBundleBootstrapNameList(new HashSet<string>(bundleAssets.Keys, StringComparer.Ordinal));
        // 真实依赖以本次构建的 AssetBundleManifest 为准，回写 Manifest.asset 并重建 manifest.unity3d
        RewriteManifestDependencies(abm, mBundles, bundleAssets);

        if (AssetDatabase.IsValidFolder(stubDir)) AssetDatabase.DeleteAsset(stubDir);
        if (AssetDatabase.IsValidFolder(cfgStageDir)) AssetDatabase.DeleteAsset(cfgStageDir);
        // 用同步导入刷新：CI 上异步导入管线在导入数 GB 的 StreamingAssets 包时偶发静默挂死，
        // 强制同步可绕开该问题。
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
    }

    private static void EnsureAlwaysIncludedShaders()
    {
        // 只保留轻量内置着色器。不要把 URP/Lit 等重着色器放进 Always Included：
        // Always Included 会强制编译该着色器在目标平台上的全部变体（数万个），
        // 在资源包阶段会直接把构建拖到超时。URP 着色器由材质引用随包编译即可。
        string[] names =
        {
            "Sprites/Default",
            "Unlit/Texture",
            "Unlit/Color",
            "UI/Default"
        };

        var objs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (objs == null || objs.Length == 0) { Debug.LogWarning("[Port] 找不到 GraphicsSettings.asset"); return; }
        var so = new SerializedObject(objs[0]);
        var arr = so.FindProperty("m_AlwaysIncludedShaders");
        if (arr == null || !arr.isArray) { Debug.LogWarning("[Port] 找不到 m_AlwaysIncludedShaders"); return; }

        var existing = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < arr.arraySize; i++)
        {
            var o = arr.GetArrayElementAtIndex(i).objectReferenceValue;
            if (o == null) continue;
            string gp = AssetDatabase.GetAssetPath(o);
            if (!string.IsNullOrEmpty(gp)) existing.Add(gp);
        }

        int added = 0;
        for (int i = 0; i < names.Length; i++)
        {
            Shader sh = Shader.Find(names[i]);
            if (sh == null) { Debug.LogWarning("[Port] 找不到着色器: " + names[i]); continue; }
            string path = AssetDatabase.GetAssetPath(sh);
            if (string.IsNullOrEmpty(path) || existing.Contains(path)) continue;
            arr.InsertArrayElementAtIndex(arr.arraySize);
            arr.GetArrayElementAtIndex(arr.arraySize - 1).objectReferenceValue = sh;
            existing.Add(path);
            added++;
        }
        if (added > 0)
        {
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }
        Debug.Log("[Port] Always Included Shaders 补充 " + added + " 个");
    }

    private static bool IsSceneAsset(string ap)
    {
        return ap.EndsWith(".unity", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsEditorOnlyAsset(string ap)
    {
        // LightingData.asset / *.lighting 是编辑器专用资产，Unity 不允许打进 AssetBundle；
        // 烘焙光照改为运行时由 PortLightingRestore 按 PortLightmapMap.txt 还原。
        string n = Path.GetFileName(ap);
        return string.Equals(n, "LightingData.asset", StringComparison.OrdinalIgnoreCase)
            || n.EndsWith(".lighting", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// 从已归属（会打包）的场景出发做 GUID 引用闭包，把项目里存在但既不在 Manifest、
    /// 也没有 assetBundleName 的普通资产（网格/材质/贴图/Shader/NavMesh/ScriptableObject 等）
    /// 并入指定的非场景 bundle。脚本/DLL/Editor/Resources/StreamingAssets 等不参与。
    /// </summary>
    private static int AddSceneReferenceClosure(string bundle, IEnumerable<string> allAssets,
        Dictionary<string, string> assetOwner, Dictionary<string, HashSet<string>> bundleAssets)
    {
        var guidToPath = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (string ap in allAssets)
        {
            string g = AssetDatabase.AssetPathToGUID(ap);
            if (!string.IsNullOrEmpty(g)) guidToPath[g] = ap;
        }

        var textExts = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".unity", ".mat", ".prefab", ".asset", ".controller", ".overrideController",
            ".anim", ".mask", ".shadervariants", ".spriteatlas", ".shader"
        };
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        foreach (string ap in allAssets)
        {
            if (!IsSceneAsset(ap) || !assetOwner.ContainsKey(ap)) continue;
            if (seen.Add(ap)) queue.Enqueue(ap);
        }

        if (!bundleAssets.ContainsKey(bundle)) bundleAssets[bundle] = new HashSet<string>();
        var rx = new Regex("guid: ([0-9a-f]{32})", RegexOptions.Compiled);
        int added = 0;
        while (queue.Count > 0)
        {
            string cur = queue.Dequeue();
            string ext = Path.GetExtension(cur);
            if (!textExts.Contains(ext)) continue;
            string text;
            try
            {
                var fi = new FileInfo(cur);
                if (fi.Length > 64L * 1024 * 1024) continue;
                text = File.ReadAllText(cur);
            }
            catch { continue; }
            if (ext != ".shader" && !text.StartsWith("%YAML", StringComparison.Ordinal)) continue;
            foreach (Match m in rx.Matches(text))
            {
                string p;
                if (!guidToPath.TryGetValue(m.Groups[1].Value, out p)) continue;
                if (assetOwner.ContainsKey(p)) continue;
                if (IsExcludedFromSceneClosure(p)) continue;
                assetOwner[p] = bundle;
                bundleAssets[bundle].Add(p);
                added++;
                if (seen.Add(p)) queue.Enqueue(p);
            }
        }
        return added;
    }

    /// <summary>
    /// 老师动作包完整性保障：Teacher01(24) / Teacher02(17) 全部 AnimationClip 必须留在各自的动作包，
    /// 且两个老师控制器与模型 prefab 不能缺失，避免 Android 重建 bundle 时动作被拆散导致老师无动画/动作不全。
    /// </summary>
    private static void EnsureTeacherAnimPack(IEnumerable<string> allAssets,
        Dictionary<string, string> assetOwner, Dictionary<string, HashSet<string>> bundleAssets)
    {
        const string MalePack = "b9c593069bc9a783ce28cdb597bc60f9.unity3d";
        const string FemalePack = "97073dad3e95e6b8419ba96bb9d1677d.unity3d";
        const string ControllerPack = "b67b3dad88224671e4e267be312feab9.unity3d";

        string[] maleClips = Directory.GetFiles("Assets/pack/model/unit/teacher", "*.anim");
        string[] femaleClips = Directory.GetFiles("Assets/pack/model/unit/teacher2", "*.anim");

        int moved = 0;
        MoveClips(maleClips, MalePack, assetOwner, bundleAssets, ref moved);
        MoveClips(femaleClips, FemalePack, assetOwner, bundleAssets, ref moved);

        string[] required =
        {
            "Assets/pack/model/unit/player/TeacherAnim.controller",
            "Assets/pack/model/unit/player/TeacherAnim2.controller",
            "Assets/pack/model/unit/player/Model_Teacher.prefab",
            "Assets/pack/model/unit/player/Model_Teacher2.prefab"
        };
        var known = new HashSet<string>(allAssets, StringComparer.Ordinal);
        for (int i = 0; i < required.Length; i++)
        {
            string ap = required[i].Replace('\\', '/');
            if (!known.Contains(ap)) throw new Exception("老师动作包缺少必需资产: " + ap);
            if (!assetOwner.ContainsKey(ap))
            {
                if (!bundleAssets.ContainsKey(ControllerPack)) bundleAssets[ControllerPack] = new HashSet<string>();
                bundleAssets[ControllerPack].Add(ap);
                assetOwner[ap] = ControllerPack;
            }
        }

        int maleInPack = CountClips(bundleAssets, MalePack);
        int femaleInPack = CountClips(bundleAssets, FemalePack);
        if (maleInPack < maleClips.Length || femaleInPack < femaleClips.Length)
            throw new Exception(string.Format("老师动作包不完整: 男 {0}/{1}, 女 {2}/{3}",
                maleInPack, maleClips.Length, femaleInPack, femaleClips.Length));

        Debug.Log(string.Format("[Port] 老师动作包完整性校验通过：男 {0} 个、女 {1} 个动画，控制器与模型齐全（归位 {2} 个）",
            maleInPack, femaleInPack, moved));
    }

    private static void MoveClips(string[] clips, string targetBundle,
        Dictionary<string, string> assetOwner, Dictionary<string, HashSet<string>> bundleAssets, ref int moved)
    {
        if (!bundleAssets.ContainsKey(targetBundle)) bundleAssets[targetBundle] = new HashSet<string>();
        for (int i = 0; i < clips.Length; i++)
        {
            string ap = clips[i].Replace('\\', '/');
            string old;
            if (assetOwner.TryGetValue(ap, out old) && old != targetBundle)
            {
                HashSet<string> oldSet;
                if (bundleAssets.TryGetValue(old, out oldSet)) oldSet.Remove(ap);
                moved++;
            }
            bundleAssets[targetBundle].Add(ap);
            assetOwner[ap] = targetBundle;
        }
    }

    private static int CountClips(Dictionary<string, HashSet<string>> bundleAssets, string bundle)
    {
        HashSet<string> set;
        if (!bundleAssets.TryGetValue(bundle, out set)) return 0;
        int n = 0;
        foreach (string ap in set) if (ap.EndsWith(".anim", StringComparison.OrdinalIgnoreCase)) n++;
        return n;
    }

    private static bool IsExcludedFromSceneClosure(string ap)
    {
        if (IsSceneAsset(ap) || IsEditorOnlyAsset(ap)) return true;
        string ext = Path.GetExtension(ap);
        if (string.Equals(ext, ".cs", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".dll", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".asmdef", StringComparison.OrdinalIgnoreCase)
            || string.Equals(ext, ".asmref", StringComparison.OrdinalIgnoreCase)) return true;
        if (ap.StartsWith("Assets/Editor/", StringComparison.OrdinalIgnoreCase)) return true;
        if (ap.StartsWith("Assets/Scripts/", StringComparison.OrdinalIgnoreCase)) return true;
        if (ap.StartsWith("Assets/Plugins/", StringComparison.OrdinalIgnoreCase)) return true;
        if (ap.StartsWith("Assets/StreamingAssets/", StringComparison.OrdinalIgnoreCase)) return true;
        if (ap.StartsWith("Assets/Resources/", StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>
    /// 校验 PortBundleBootstrap.NameList 与本次构建出的资源包集合一一对应。
    /// </summary>
    private static void ValidateBundleBootstrapNameList(HashSet<string> expected)
    {
        const string csPath = "Assets/Scripts/PortTouch/PortBundleBootstrap.cs";
        if (!File.Exists(csPath)) throw new Exception("找不到 " + csPath);
        string text = File.ReadAllText(csPath);
        int start = text.IndexOf("private const string NameList", StringComparison.Ordinal);
        if (start < 0) throw new Exception("PortBundleBootstrap.cs 中找不到 NameList");
        int end = text.IndexOf(';', start);
        if (end < 0) throw new Exception("PortBundleBootstrap.cs 中 NameList 缺少结尾分号");
        string block = text.Substring(start, end - start);
        var actual = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match m in Regex.Matches(block, "[0-9A-Za-z_.-]+\\.unity3d")) actual.Add(m.Value);
        var missing = expected.Where(n => !actual.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
        var extra = actual.Where(n => !expected.Contains(n)).OrderBy(n => n, StringComparer.Ordinal).ToList();
        if (missing.Count > 0 || extra.Count > 0)
        {
            throw new Exception("[Port] PortBundleBootstrap.NameList 与本次构建资源包不一致：缺少 " + missing.Count
                + " 个 [" + string.Join(", ", missing.Take(8)) + "]，多出 " + extra.Count + " 个 ["
                + string.Join(", ", extra.Take(8)) + "]，共构建 " + expected.Count + " 个、名单 " + actual.Count + " 个");
        }
        UnityEngine.Debug.Log("[Port] PortBundleBootstrap.NameList 校验通过：" + actual.Count + " 个资源包与构建结果一致");
    }


    /// <summary>
    /// Android 重新打包后 bundle 的资产归属与原始（Windows）打包不同：例如场景引用的合并网格被编入补充包 a5c。
    /// 原始 Manifest 的 deps 是 Windows 版的依赖闭包，运行时只按它加载依赖包，因此会漏载（空场景/丢模型）
    /// 或引用错包（进入场景失败）。这里用本次构建的 AssetBundleManifest 计算每个包的传递依赖闭包（按 id 升序、
    /// 小端 int32 十六进制拼接），回写 Manifest.asset 的 bundles 区段后单独重建 manifest.unity3d。
    /// </summary>
    private static void RewriteManifestDependencies(AssetBundleManifest abm, List<string> mBundles,
        Dictionary<string, HashSet<string>> bundleAssets)
    {
        string manifestPath = "Assets/Manifest.asset";
        const string ManifestBundle = "manifest.unity3d";
        var nameToIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < mBundles.Count; i++) nameToIndex[mBundles[i]] = i;

        var depHex = new Dictionary<string, string>(StringComparer.Ordinal);
        int unknownDeps = 0;
        foreach (string b in mBundles)
        {
            string[] deps = abm.GetAllDependencies(b) ?? new string[0];
            var ids = new List<int>(deps.Length);
            foreach (string d in deps)
            {
                int id;
                if (nameToIndex.TryGetValue(d, out id)) ids.Add(id);
                else unknownDeps++;
            }
            ids.Sort();
            var sb = new System.Text.StringBuilder(ids.Count * 8);
            foreach (int id in ids)
            {
                sb.Append((id & 0xFF).ToString("x2"));
                sb.Append(((id >> 8) & 0xFF).ToString("x2"));
                sb.Append(((id >> 16) & 0xFF).ToString("x2"));
                sb.Append(((id >> 24) & 0xFF).ToString("x2"));
            }
            depHex[b] = sb.ToString();
        }

        string[] lines = File.ReadAllLines(manifestPath);
        var outLines = new List<string>(lines.Length + 4);
        bool inBundles = false;
        string curName = null;
        int written = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            string trim = line.Trim();
            if (trim == "dirs:" || trim == "assets:" || trim == "bundles:")
            {
                inBundles = trim == "bundles:";
                outLines.Add(line);
                continue;
            }
            if (inBundles && line.StartsWith("  - name: "))
            {
                curName = line.Substring(10).Trim();
                outLines.Add(line);
                continue;
            }
            if (inBundles && line.StartsWith("    deps:"))
            {
                string hex;
                if (curName != null && depHex.TryGetValue(curName, out hex))
                {
                    outLines.Add(hex.Length == 0 ? "    deps:" : "    deps: " + hex);
                    written++;
                }
                else
                {
                    outLines.Add(line);
                }
                continue;
            }
            outLines.Add(line);
        }
        if (written != mBundles.Count)
        {
            throw new Exception("[Port] Manifest 依赖回写条数不符：写入 " + written + " / 期望 " + mBundles.Count);
        }
        File.WriteAllLines(manifestPath, outLines, new System.Text.UTF8Encoding(false));
        AssetDatabase.ImportAsset(manifestPath, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.SaveAssets();

        string mdir = Path.Combine(OutputDir, "AndroidBundlesManifest");
        if (Directory.Exists(mdir)) Directory.Delete(mdir, true);
        Directory.CreateDirectory(mdir);
        var mb = new[]
        {
            new AssetBundleBuild
            {
                assetBundleName = ManifestBundle,
                assetNames = new[] { manifestPath.Replace('\\', '/') }
            }
        };
        AssetBundleManifest mabm = BuildPipeline.BuildAssetBundles(mdir, mb, BuildAssetBundleOptions.ChunkBasedCompression, BuildTarget.Android);
        if (mabm == null) throw new Exception("[Port] 重建 manifest.unity3d 返回 null");
        string builtManifest = Path.Combine(mdir, ManifestBundle);
        if (!File.Exists(builtManifest)) throw new Exception("[Port] 未生成 " + builtManifest);
        string dstManifest = Path.Combine("Assets/StreamingAssets", ManifestBundle);
        File.Copy(builtManifest, dstManifest, true);
        Directory.Delete(mdir, true);

        var sceneProbe = new List<string>();
        foreach (string probe in new[] { "64f43fe701ed56beb2cc6c7cfa0d620e.unity3d", "1f9068b6798afd41edcc349e61d372cf.unity3d", "4ea75241d84df055dfd4e352272fdc82.unity3d" })
        {
            string hex;
            if (depHex.TryGetValue(probe, out hex))
            {
                bool hasA5c = false;
                for (int k = 0; k + 8 <= hex.Length; k += 8)
                {
                    if (hex.Substring(k, 8) == "0c030000") { hasA5c = true; break; }
                }
                sceneProbe.Add(probe.Substring(0, 8) + "=" + (hex.Length / 8) + (hasA5c ? "(含780)" : ""));
            }
        }
        UnityEngine.Debug.Log("[Port] Manifest 依赖已按本次构建重写：bundle=" + mBundles.Count
            + "，未识别依赖=" + unknownDeps + "，场景包依赖数 " + string.Join(", ", sceneProbe.ToArray())
            + "；manifest.unity3d 大小=" + new FileInfo(dstManifest).Length);
    }

    private static string ResolveAssetPath(string logical, Dictionary<string, string> actualByLower)
    {
        string k = logical.Replace('\\', '/').ToLowerInvariant();
        string ap;
        if (actualByLower.TryGetValue(k, out ap)) return ap;
        int slash = k.LastIndexOf('/');
        int dot = k.LastIndexOf('.');
        string stem = dot > slash ? k.Substring(0, dot) : k;
        string[] exts = { ".asset", ".prefab", ".mat", ".png", ".mesh", ".shader" };
        foreach (string ext in exts)
        {
            if (actualByLower.TryGetValue(stem + ext, out ap)) return ap;
        }
        return null;
    }
}

#endif
