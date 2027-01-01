using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 从 AssetBundle 加载的场景不包含 editor-only 的 LightingData.asset：
/// 烘焙光照贴图引用以及每个渲染器的 lightmapIndex / lightmapScaleOffset 都会丢失
/// （墙面、天花板全黑）。这里在场景加载后按构建期导出的映射表还原：
///   1) 主场景（13 层）：Resources/PortLightmapMap.txt + 依赖包 f2339e97 的 3 张光照贴图；
///   2) 布局场景（LightmapScene/101~133，桌椅/教具）：Resources/PortLayoutLightmapMap.txt，
///      从各自光照贴图包加载 1 张贴图并追加到 LightmapSettings.lightmaps（主场景 3 张之后），
///      渲染器索引做同样的偏移；
///   3) 同时恢复 LightProbes 与烘焙环境光探针 RenderSettings.ambientProbe。
/// </summary>
public static class PortLightingRestore
{
    private const string MapResourceName = "PortLightmapMap";
    private const string LayoutMapResourceName = "PortLayoutLightmapMap";
    private const string LightmapBundlePrefix = "f2339e97";
    private const string ExtraBundlePrefix = "a5c1e9d3";
    private const int MainLightmapCount = 3;

    private struct Entry
    {
        public int index;
        public Vector4 st;
    }

    private sealed class LayoutSceneData
    {
        public string bundleName;
        public bool hasAmbient;
        public UnityEngine.Rendering.SphericalHarmonicsL2 ambient;
        public readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
    }

    private static bool s_hooked;
    private static Dictionary<string, Entry> s_map;
    private static bool s_parsed;
    private static bool s_hasAmbient;
    private static UnityEngine.Rendering.SphericalHarmonicsL2 s_ambient;
    private static Dictionary<string, LayoutSceneData> s_layoutMap;
    private static bool s_layoutParsed;
    private static Texture2D[] s_mainLightmaps;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        if (s_hooked) return;
        s_hooked = true;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        try
        {
            var go = new GameObject("PortLightingRestoreRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            var runner = go.AddComponent<Runner>();
            runner.scene = scene;
        }
        catch (Exception ex)
        {
        }
    }

    private sealed class Runner : MonoBehaviour
    {
        public Scene scene;

        private IEnumerator Start()
        {
            // 等场景对象与依赖包都就绪
            yield return null;
            yield return null;

            // 布局场景的光照贴图包由资源系统异步加载，只等 2 帧会拿不到贴图，
            // 导致桌椅/宿舍家具 lightmapIndex 丢失：黑暗场景里墙正常变暗，椅子却不受影响。
            // 最多等 8 秒，直到对应光照贴图进入已加载包列表。
            int layoutState = 0;
            float layoutDeadline = Time.realtimeSinceStartup + 8f;
            while (true)
            {
                try { layoutState = TryApplyLayout(scene); }
                catch (Exception ex) { layoutState = 0; }
                if (layoutState != 2 || Time.realtimeSinceStartup >= layoutDeadline) break;
                yield return null;
            }
            if (layoutState == 1 || layoutState == 2)
            {
                Destroy(gameObject);
                yield break;
            }

            List<KeyValuePair<Renderer, Entry>> matched = null;
            try { matched = MatchMainRenderers(scene); }
            catch (Exception ex) { }
            if (matched == null || matched.Count == 0)
            {
                // 菜单/非 13 层场景，无需光照恢复
                Destroy(gameObject);
                yield break;
            }

            Texture2D[] lms = s_mainLightmaps;
            float deadline = Time.realtimeSinceStartup + 5f;
            while ((lms == null || lms[0] == null || lms[1] == null || lms[2] == null)
                && Time.realtimeSinceStartup < deadline)
            {
                try { lms = FindMainLightmaps(); }
                catch { lms = null; }
                if (lms == null) yield return null;
            }
            if (lms == null || lms[0] == null || lms[1] == null || lms[2] == null)
            {
                Destroy(gameObject);
                yield break;
            }
            s_mainLightmaps = lms;
            try { ApplyMain(matched, lms); }
            catch (Exception ex) { }
            Destroy(gameObject);
        }
    }

    private static List<KeyValuePair<Renderer, Entry>> MatchMainRenderers(Scene scene)
    {
        var result = new List<KeyValuePair<Renderer, Entry>>(256);
        Dictionary<string, Entry> map = LoadMainMap();
        if (map == null || map.Count == 0) return result;

        foreach (Renderer r in CollectRenderers(scene))
        {
            if (r == null) continue;
            Entry e;
            if (!map.TryGetValue(PathOf(r.transform), out e)) continue;
            if (e.index < 0 || e.index >= 65000) continue;
            result.Add(new KeyValuePair<Renderer, Entry>(r, e));
        }
        return result;
    }

    private static IEnumerable<Renderer> CollectRenderers(Scene scene)
    {
        if (scene.IsValid() && scene.isLoaded)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Renderer[] arr = roots[i].GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < arr.Length; j++) yield return arr[j];
            }
        }
    }

    private static void ApplyMain(List<KeyValuePair<Renderer, Entry>> matched, Texture2D[] lms)
    {
        var data = new LightmapData[MainLightmapCount];
        for (int i = 0; i < MainLightmapCount; i++)
        {
            data[i] = new LightmapData();
            data[i].lightmapColor = lms[i];
            data[i].lightmapDir = null;
            data[i].shadowMask = null;
        }
        LightmapSettings.lightmaps = data;

        // 烘焙环境光探针（LightingData.m_BakedAmbientProbeInLinear）：缺少 LightingData 时
        // 运行时环境光为黑，未受光照贴图覆盖的角落/动态物体也会发黑。
        if (s_hasAmbient)
        {
            try { RenderSettings.ambientProbe = s_ambient; }
            catch (Exception ex) { }
        }

        int applied = 0;
        for (int i = 0; i < matched.Count; i++)
        {
            Renderer r = matched[i].Key;
            Entry e = matched[i].Value;
            if (r == null) continue;
            r.lightmapIndex = e.index;
            r.lightmapScaleOffset = e.st;
            r.realtimeLightmapIndex = -1;
            applied++;
        }

        try
        {
            LightProbes lp = null;
            LightProbes[] loadedProbes = Resources.FindObjectsOfTypeAll<LightProbes>();
            for (int i = 0; i < loadedProbes.Length; i++)
            {
                if (loadedProbes[i] != null) { lp = loadedProbes[i]; break; }
            }
            if (lp == null)
            {
                AssetBundle[] bundles = AssetBundle.GetAllLoadedAssetBundles().ToArray();
                for (int i = 0; i < bundles.Length && lp == null; i++)
                {
                    AssetBundle b = bundles[i];
                    if (b == null || b.name == null) continue;
                    if (b.name.IndexOf(ExtraBundlePrefix, StringComparison.OrdinalIgnoreCase) != 0) continue;
                    LightProbes[] arr = b.LoadAllAssets<LightProbes>();
                    if (arr != null && arr.Length > 0) lp = arr[0];
                }
            }
            if (lp != null) LightmapSettings.lightProbes = lp;
        }
        catch (Exception ex)
        {
        }

        LiftDeadBlackMaterials(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        CalmRealtimeShadows();
    }

    // 最高画质「阴影很深」：场景本身有烘焙光照贴图，同时主方向光还开着实时阴影；
    // 移动端 1024 阴影贴图 + 2 级联（28m）下，自阴影/实时阴影叠加会把暗部压到死黑。
    // 限制主方向光的实时阴影浓度（保留阴影形状），并保证最小 bias，避免自阴影条纹。
    private static void CalmRealtimeShadows()
    {
        try
        {
            Light[] lights = UnityEngine.Object.FindObjectsOfType<Light>();
            for (int i = 0; i < lights.Length; i++)
            {
                Light l = lights[i];
                if (l == null || l.type != LightType.Directional || l.shadows == LightShadows.None) continue;
                if (l.shadowStrength > 0.62f) l.shadowStrength = 0.62f;
                if (l.shadowBias < 0.05f) l.shadowBias = 0.05f;
                if (l.shadowNormalBias < 0.4f) l.shadowNormalBias = 0.4f;
            }
        }
        catch { }
    }

    // ---------------------------------------------------------------- 布局场景
    // 返回：0=非布局场景，1=已应用光照贴图，2=布局场景但贴图包尚未加载（需要等待重试）

    private static int TryApplyLayout(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return 0;
        Dictionary<string, LayoutSceneData> layoutMap = LoadLayoutMap();
        if (layoutMap == null || layoutMap.Count == 0) return 0;
        LayoutSceneData info;
        if (string.IsNullOrEmpty(scene.name) || !layoutMap.TryGetValue(scene.name, out info)) return 0;

        // 先把布局场景烘焙环境光探针设好，即使贴图包晚到也不会整片死黑
        if (info.hasAmbient)
        {
            try { RenderSettings.ambientProbe = info.ambient; }
            catch (Exception ex) { }
        }

        // 从布局场景自己的光照贴图包中取贴图（与其它布局场景同名，必须按包区分）
        string hash = info.bundleName;
        if (hash.EndsWith(".unity3d", StringComparison.OrdinalIgnoreCase))
            hash = hash.Substring(0, hash.Length - 8);

        Texture2D[] layoutLms = FindTexturesInBundle(hash, "Lightmap-");
        if (layoutLms == null || layoutLms.Length == 0)
        {
            return 2;
        }

        Texture2D[] main = s_mainLightmaps;
        if (main == null)
        {
            main = FindMainLightmaps();
            if (main != null) s_mainLightmaps = main;
        }
        bool hasMain = main != null && main[0] != null && main[1] != null && main[2] != null;
        int offset = hasMain ? MainLightmapCount : 0;

        var data = new LightmapData[offset + layoutLms.Length];
        for (int i = 0; i < offset; i++)
        {
            data[i] = new LightmapData();
            data[i].lightmapColor = main[i];
        }
        for (int i = 0; i < layoutLms.Length; i++)
        {
            if (layoutLms[i] == null) { data[offset + i] = new LightmapData(); continue; }
            data[offset + i] = new LightmapData();
            data[offset + i].lightmapColor = layoutLms[i];
        }
        LightmapSettings.lightmaps = data;

        // 布局场景的 RenderSettings.m_AmbientMode=Custom 依赖 LightingData 里的烘焙环境光探针；
        // 缺 LightingData 时未覆盖到的角落会发黑，这里从 @scene 行恢复其 27 个 SH 系数。
        if (info.hasAmbient)
        {
            try { RenderSettings.ambientProbe = info.ambient; }
            catch (Exception ex) { }
        }

        int matched = 0;
        int total = 0;
        foreach (Renderer r in CollectRenderers(scene))
        {
            if (r == null) continue;
            total++;
            Entry e;
            if (!info.entries.TryGetValue(PathOf(r.transform), out e)) continue;
            int idx = offset + e.index;
            if (idx < 0 || idx >= data.Length) continue;
            r.lightmapIndex = idx;
            r.lightmapScaleOffset = e.st;
            r.realtimeLightmapIndex = -1;
            matched++;
        }
        CalmRealtimeShadows();
        LiftDeadBlackMaterials(scene);
        return 1;
    }

    // 操场/室外部分建筑、栏杆、黑板等使用纯黑 _BaseColor 的不透明材质；
    // 缺烘焙光照时这些面会变成死黑一片，这里仅对纯黑不透明材质给出最低可见度（透明玻璃不动）。
    private static readonly HashSet<string> s_liftedScenes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static void LiftDeadBlackMaterials(Scene scene)
    {
        if (!scene.IsValid()) return;
        if (!s_liftedScenes.Add(scene.name ?? "")) return;
        try
        {
            var done = new HashSet<int>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] == null) continue;
                Renderer[] arr = roots[i].GetComponentsInChildren<Renderer>(true);
                for (int j = 0; j < arr.Length; j++)
                {
                    if (arr[j] == null) continue;
                    Material[] mats = arr[j].sharedMaterials;
                    if (mats == null) continue;
                    for (int k = 0; k < mats.Length; k++)
                    {
                        Material m = mats[k];
                        if (m == null || !done.Add(m.GetInstanceID())) continue;
                        if (m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f) continue;
                        if (!m.HasProperty("_BaseColor")) continue;
                        Color c = m.GetColor("_BaseColor");
                        if (c.r <= 0.005f && c.g <= 0.005f && c.b <= 0.005f)
                        {
                            m.SetColor("_BaseColor", new Color(0.18f, 0.18f, 0.18f, c.a));
                            if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.18f, 0.18f, 0.18f, c.a));
                        }
                    }
                }
            }
        }
        catch { }
    }

    private static Texture2D[] FindTexturesInBundle(string bundlePrefix, string namePrefix)
    {
        var found = new List<Texture2D>(4);
        AssetBundle[] bundles;
        try { bundles = AssetBundle.GetAllLoadedAssetBundles().ToArray(); }
        catch { return null; }
        for (int i = 0; i < bundles.Length; i++)
        {
            AssetBundle b = bundles[i];
            if (b == null || b.name == null) continue;
            if (b.name.IndexOf(bundlePrefix, StringComparison.OrdinalIgnoreCase) != 0) continue;
            Texture2D[] all;
            try { all = b.LoadAllAssets<Texture2D>(); }
            catch { all = null; }
            if (all == null) continue;
            var dict = new Dictionary<string, Texture2D>(StringComparer.Ordinal);
            for (int j = 0; j < all.Length; j++)
            {
                Texture2D t = all[j];
                if (t != null && !string.IsNullOrEmpty(t.name)) dict[t.name] = t;
            }
            for (int k = 0; k < 8; k++)
            {
                Texture2D t;
                if (dict.TryGetValue("Lightmap-" + k.ToString(CultureInfo.InvariantCulture) + "_comp_light", out t))
                    found.Add(t);
                else if (k == 0 && found.Count == 0)
                {
                    // 名称对齐兜底：取该包内任意 Lightmap-* 贴图
                    foreach (var kv in dict)
                    {
                        if (kv.Key.StartsWith(namePrefix, StringComparison.OrdinalIgnoreCase) && kv.Key.IndexOf("_comp_light", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            found.Add(kv.Value);
                            break;
                        }
                    }
                }
            }
            break;
        }
        return found.ToArray();
    }

    // ---------------------------------------------------------------- 主场景光照贴图

    private static Texture2D[] FindMainLightmaps()
    {
        var texs = new Texture2D[MainLightmapCount];
        AssetBundle[] bundles;
        try { bundles = AssetBundle.GetAllLoadedAssetBundles().ToArray(); }
        catch { bundles = new AssetBundle[0]; }

        for (int bi = 0; bi < bundles.Length; bi++)
        {
            AssetBundle b = bundles[bi];
            if (b == null) continue;
            if (b.name == null || b.name.IndexOf(LightmapBundlePrefix, StringComparison.OrdinalIgnoreCase) != 0) continue;
            Texture2D[] all;
            try { all = b.LoadAllAssets<Texture2D>(); }
            catch { all = null; }
            if (all == null) continue;
            for (int i = 0; i < all.Length; i++)
            {
                Texture2D t = all[i];
                if (t == null) continue;
                if (t.name == "Lightmap-0_comp_light") texs[0] = t;
                else if (t.name == "Lightmap-1_comp_light") texs[1] = t;
                else if (t.name == "Lightmap-2_comp_light") texs[2] = t;
            }
        }

        if (texs[0] == null || texs[1] == null || texs[2] == null)
        {
            // 兜底：从已加载到内存的 Texture2D 里找（仅当包里只加载了主场景光照贴图时可靠）
            Texture2D[] loaded = Resources.FindObjectsOfTypeAll<Texture2D>();
            for (int i = 0; i < loaded.Length; i++)
            {
                Texture2D t = loaded[i];
                if (t == null) continue;
                if (texs[0] == null && t.name == "Lightmap-0_comp_light") texs[0] = t;
                else if (texs[1] == null && t.name == "Lightmap-1_comp_light") texs[1] = t;
                else if (texs[2] == null && t.name == "Lightmap-2_comp_light") texs[2] = t;
            }
        }
        if (texs[0] != null && texs[1] != null && texs[2] != null) return texs;
        return null;
    }

    // ---------------------------------------------------------------- 路径与映射解析

    private static string PathOf(Transform t)
    {
        var chain = new List<string>(12);
        int guard = 0;
        while (t != null && guard++ < 128)
        {
            int idx = t.parent == null ? -1 : t.GetSiblingIndex();
            chain.Add(t.name + "#" + idx.ToString(CultureInfo.InvariantCulture));
            t = t.parent;
        }
        var sb = new StringBuilder(256);
        for (int i = chain.Count - 1; i >= 0; i--)
        {
            if (sb.Length > 0) sb.Append('/');
            sb.Append(chain[i]);
        }
        return sb.ToString();
    }

    private static Vector4 ParseSt(string[] p, int start)
    {
        float x, y, z, w;
        if (!float.TryParse(p[start], NumberStyles.Float, CultureInfo.InvariantCulture, out x)) return new Vector4(1, 1, 0, 0);
        if (!float.TryParse(p[start + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out y)) return new Vector4(1, 1, 0, 0);
        if (!float.TryParse(p[start + 2], NumberStyles.Float, CultureInfo.InvariantCulture, out z)) return new Vector4(1, 1, 0, 0);
        if (!float.TryParse(p[start + 3], NumberStyles.Float, CultureInfo.InvariantCulture, out w)) return new Vector4(1, 1, 0, 0);
        return new Vector4(x, y, z, w);
    }

    private static UnityEngine.Rendering.SphericalHarmonicsL2 ParseAmbient(string[] p, int start, out bool ok)
    {
        var sh = new UnityEngine.Rendering.SphericalHarmonicsL2();
        ok = false;
        if (p.Length < start + 27) return sh;
        for (int c = 0; c < 3; c++)
        {
            for (int k = 0; k < 9; k++)
            {
                float v;
                if (!float.TryParse(p[start + c * 9 + k], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return sh;
                sh[c, k] = v;
            }
        }
        ok = true;
        return sh;
    }

    private static Dictionary<string, Entry> LoadMainMap()
    {
        if (s_parsed) return s_map;
        s_parsed = true;
        TextAsset asset = Resources.Load<TextAsset>(MapResourceName);
        if (asset == null)
        {
            return null;
        }
        var dict = new Dictionary<string, Entry>(8192, StringComparer.Ordinal);
        string[] lines = asset.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            if (line.StartsWith("@ambient", StringComparison.Ordinal))
            {
                string[] a = line.Split('\t');
                bool ok;
                var sh = ParseAmbient(a, 1, out ok);
                if (ok) { s_ambient = sh; s_hasAmbient = true; }
                continue;
            }
            string[] p = line.Split('\t');
            if (p.Length < 6) continue;
            int idx;
            if (!int.TryParse(p[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)) continue;
            Entry e;
            e.index = idx;
            e.st = ParseSt(p, 2);
            dict[p[0]] = e;
        }
        s_map = dict;
        return s_map;
    }

    private static Dictionary<string, LayoutSceneData> LoadLayoutMap()
    {
        if (s_layoutParsed) return s_layoutMap;
        s_layoutParsed = true;
        TextAsset asset = Resources.Load<TextAsset>(LayoutMapResourceName);
        if (asset == null)
        {
            return null;
        }
        var map = new Dictionary<string, LayoutSceneData>(StringComparer.OrdinalIgnoreCase);
        string[] lines = asset.text.Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].TrimEnd('\r');
            if (line.Length == 0 || line[0] == '#') continue;
            string[] p = line.Split('\t');
            if (p[0] == "@scene")
            {
                if (p.Length < 3) continue;
                var info = new LayoutSceneData();
                info.bundleName = p[2];
                if (p.Length >= 30)
                {
                    bool ok;
                    var sh = ParseAmbient(p, 3, out ok);
                    if (ok) { info.ambient = sh; info.hasAmbient = true; }
                }
                map[p[1]] = info;
                continue;
            }
            // scene \t path \t index \t x \t y \t z \t w
            if (p.Length < 7) continue;
            LayoutSceneData data;
            if (!map.TryGetValue(p[0], out data)) continue;
            int idx;
            if (!int.TryParse(p[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out idx)) continue;
            Entry e;
            e.index = idx;
            e.st = ParseSt(p, 3);
            data.entries[p[1]] = e;
        }
        s_layoutMap = map;
        return s_layoutMap;
    }
}
