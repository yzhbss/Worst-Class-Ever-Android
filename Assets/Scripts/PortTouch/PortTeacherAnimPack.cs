using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// 老师动作包运行时兜底（Android 1.3.0）：
/// 老师动作分散在 Teacher01(24 clips, b9c593) / Teacher02(17 clips, 97073d) 两个动作包，
/// 控制器、模型与空动作在 b67b3dad / 5b184d49 包。
/// libx 依赖加载顺序或路径解析不稳定时，控制器里的 clip 引用会解析为 null，
/// 或男老师被错绑到 TeacherAnim2（骨骼路径 Teacher02/Root 与男老师 Teacher01/Root 不匹配 → 完全不动）。
/// 注意：绝不能在资源解压完成/场景加载前主动 LoadFromFile 这些包，否则资源系统后续加载同名
/// AssetBundle 会被判定为重复加载而抛错，导致「进入场景失败」。
/// 这里只在模型绑定阶段（Ensure）按需补齐 clip 包、按层级名判定性别、修复空 motion、
/// 强制 AlwaysAnimate / Rebind，保证男/女老师动作全部可用。
/// </summary>
public static class PortTeacherAnimPack
{
    // 仅这两个纯动画 clip 包允许在没有被资源系统加载过时主动补齐；它们不被场景/预制体直接依赖。
    private static readonly string[] ClipBundles =
    {
        "b9c593069bc9a783ce28cdb597bc60f9.unity3d", // 男老师 Teacher01 24 clips
        "97073dad3e95e6b8419ba96bb9d1677d.unity3d"  // 女老师 Teacher02 17 clips
    };

    // 控制器/模型包与公共空状态包由资源系统管理：只复用已加载的，绝不主动 LoadFromFile。
    private static readonly string[] SharedBundles =
    {
        "5b184d49416378218eacfc3fe8ba6b2c.unity3d", // empty.anim 等公共空状态
        "b67b3dad88224671e4e267be312feab9.unity3d"  // TeacherAnim / TeacherAnim2 控制器与模型
    };

    private static readonly Dictionary<string, AssetBundle> s_OwnedBundles = new Dictionary<string, AssetBundle>();
    private static readonly Dictionary<string, AnimationClip> s_Clips = new Dictionary<string, AnimationClip>();
    private static readonly Dictionary<string, RuntimeAnimatorController> s_Controllers = new Dictionary<string, RuntimeAnimatorController>();
    private static float s_LastCollect = -10f;
    private static bool s_AllBundlesChecked;

    /// <summary>
    /// 资源解压完成时调用：只收集内存中/已加载包里的动画资源，不主动 LoadFromFile。
    /// 提前加载老师包会让资源系统在后续场景加载时重复加载同名 AssetBundle，直接导致进入场景失败。
    /// </summary>
    public static void Preload()
    {
        CollectLoaded();
    }

    private static void CollectLoaded()
    {
        try
        {
            AnimationClip[] clips = Resources.FindObjectsOfTypeAll<AnimationClip>();
            for (int i = 0; i < clips.Length; i++)
            {
                string clipName = clips[i] != null ? clips[i].name : null;
                // 只缓存老师动作 clip，避免静态字典长期持有场景/其他角色动画导致内存无法回收
                if (!string.IsNullOrEmpty(clipName)
                    && (clipName.StartsWith("Teacher01|", StringComparison.Ordinal)
                        || clipName.StartsWith("Teacher02|", StringComparison.Ordinal)))
                    s_Clips[clipName] = clips[i];
            }
            RuntimeAnimatorController[] ctrls = Resources.FindObjectsOfTypeAll<RuntimeAnimatorController>();
            for (int i = 0; i < ctrls.Length; i++)
            {
                if (ctrls[i] != null && !string.IsNullOrEmpty(ctrls[i].name))
                    s_Controllers[ctrls[i].name] = ctrls[i];
            }
        }
        catch { }
        try
        {
            foreach (AssetBundle b in AssetBundle.GetAllLoadedAssetBundles())
                CollectFrom(b, true);
        }
        catch { }
    }

    public static void Ensure(Animator animator, GameObject model)
    {
        if (animator == null || model == null) return;

        string ctrlName = animator.runtimeAnimatorController != null ? animator.runtimeAnimatorController.name : "";
        bool female = IsFemaleHierarchy(animator.transform) || IsFemaleHierarchy(model.transform)
            || model.name.IndexOf("Teacher2", StringComparison.OrdinalIgnoreCase) >= 0
            || ctrlName.IndexOf("TeacherAnim2", StringComparison.OrdinalIgnoreCase) >= 0;
        bool male = !female && (IsMaleHierarchy(animator.transform) || IsMaleHierarchy(model.transform)
            || model.name.IndexOf("Teacher", StringComparison.OrdinalIgnoreCase) >= 0
            || ctrlName.IndexOf("TeacherAnim", StringComparison.OrdinalIgnoreCase) >= 0);
        if (!female && !male) return;

        string want = female ? "TeacherAnim2" : "TeacherAnim";
        if (!s_AllBundlesChecked) Collect();

        RuntimeAnimatorController ctrl;
        if (!s_Controllers.TryGetValue(want, out ctrl) || ctrl == null)
        {
            ctrl = animator.runtimeAnimatorController;
        }
        RuntimeAnimatorController cur = animator.runtimeAnimatorController;
        bool controllerChanged = false;
        // 控制器缺失、绑到别的角色、或男女控制器错绑时强制纠正
        if (ctrl != null && (cur == null || !string.Equals(cur.name, want, StringComparison.OrdinalIgnoreCase)))
        {
            try
            {
                animator.runtimeAnimatorController = ctrl;
                controllerChanged = true;
            }
            catch { }
        }

        // 修复控制器里解析失败的空 motion（OverrideController 按原 clip 名回填）
        try
        {
            RuntimeAnimatorController baseCtrl = animator.runtimeAnimatorController;
            if (baseCtrl != null && s_Clips.Count > 0)
            {
                AnimatorOverrideController ov = animator.runtimeAnimatorController as AnimatorOverrideController;
                if (ov == null) ov = new AnimatorOverrideController(baseCtrl);
                AnimationClipPair[] pairs = ov.clips;
                bool fixedAny = false;
                for (int i = 0; i < pairs.Length; i++)
                {
                    AnimationClip from = pairs[i].originalClip;
                    AnimationClip to = pairs[i].overrideClip;
                    if (from == null) continue;
                    AnimationClip fix;
                    // 不仅补空 motion：控制器引用的同名 clip 若来自未正确解析的依赖包，
                    // 也要换成运行时已加载clip包里的实例，避免 Walk/Run 状态 motion 失效导致「平移」。
                    if (s_Clips.TryGetValue(from.name, out fix) && (to == null || !ReferenceEquals(to, fix)))
                    {
                        ov[from] = fix;
                        fixedAny = true;
                    }
                }
                if (fixedAny)
                {
                    animator.runtimeAnimatorController = ov;
                    controllerChanged = true;
                }
            }
        }
        catch { }

        try
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            bool emptyNow = false;
            try
            {
                AnimatorClipInfo[] infos = animator.isInitialized ? animator.GetCurrentAnimatorClipInfo(0) : null;
                emptyNow = infos == null || infos.Length == 0 || infos[0].clip == null;
            }
            catch { emptyNow = true; }
            if (controllerChanged || !animator.isInitialized || emptyNow)
            {
                animator.Rebind();
                animator.Update(0f);
            }
        }
        catch { }

        // 若当前层没有任何动作（空状态/未绑定动画），主动切到 Idle，防止 T-pose 静止
        try
        {
            if (animator.isInitialized && animator.runtimeAnimatorController != null && !animator.IsInTransition(0))
            {
                AnimatorClipInfo[] infos = animator.GetCurrentAnimatorClipInfo(0);
                if (infos == null || infos.Length == 0 || infos[0].clip == null)
                {
                    int idle = Animator.StringToHash("Idle");
                    if (animator.HasState(0, idle)) animator.Play(idle, 0, 0f);
                }
            }
        }
        catch { }

        // 行走/奔跑兜底：IsMoving 为真但状态机停在 Idle（或空 motion）时，
        // 强制切到 Walk/Run 状态，避免老师「脚不动、整体平移」。
        try
        {
            if (!animator.isInitialized || animator.runtimeAnimatorController == null) return;
            int moving = Animator.StringToHash("IsMoving");
            bool isMoving = false;
            try { isMoving = animator.GetBool(moving); } catch { }
            if (!isMoving) return;
            AnimatorClipInfo[] infos = animator.GetCurrentAnimatorClipInfo(0);
            string clipName = infos != null && infos.Length > 0 && infos[0].clip != null ? (infos[0].clip.name ?? "") : "";
            if (clipName.IndexOf("Move", StringComparison.OrdinalIgnoreCase) >= 0) return;
            // 只有确实处于 Idle/空动作时才纠正，避免打断 Reading/Writing/Catching 等动作状态
            if (clipName.Length > 0 && clipName.IndexOf("Idle", StringComparison.OrdinalIgnoreCase) < 0) return;
            bool sprint = false;
            try { sprint = animator.GetBool(Animator.StringToHash("Sprint")); } catch { }
            int state = Animator.StringToHash(sprint ? "Run" : "Walk");
            if (animator.HasState(0, state)) animator.Play(state, 0, 0f);
        }
        catch { }
    }

    private static bool IsFemaleHierarchy(Transform t)
    {
        for (int i = 0; t != null && i < 4; i++, t = t.parent)
        {
            string n = t.name;
            if (n.IndexOf("Teacher2", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Teacher02", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    private static bool IsMaleHierarchy(Transform t)
    {
        for (int i = 0; t != null && i < 4; i++, t = t.parent)
        {
            string n = t.name;
            if (n.IndexOf("Teacher1", StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("Teacher01", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        }
        return false;
    }

    private static AssetBundle FindOrLoadBundle(string fileName, bool allowLoad)
    {
        string noExt = Path.GetFileNameWithoutExtension(fileName);
        try
        {
            foreach (AssetBundle b in AssetBundle.GetAllLoadedAssetBundles())
            {
                if (b == null) continue;
                if (string.Equals(b.name, fileName, StringComparison.OrdinalIgnoreCase)
                    || string.Equals(b.name, noExt, StringComparison.OrdinalIgnoreCase)) return b;
            }
        }
        catch { }

        AssetBundle cached;
        if (s_OwnedBundles.TryGetValue(fileName, out cached) && cached != null) return cached;
        if (!allowLoad) return null;

        string root = "";
        try { root = PortBundleBootstrap.RootDir; } catch { }
        string path = string.IsNullOrEmpty(root) ? null : Path.Combine(root, fileName);
        if (string.IsNullOrEmpty(path) || !File.Exists(path)) return null;
        try
        {
            AssetBundle bundle = AssetBundle.LoadFromFile(path);
            if (bundle != null) s_OwnedBundles[fileName] = bundle;
            return bundle;
        }
        catch { return null; }
    }

    private static void CollectFrom(AssetBundle b, bool teacherPackOnly)
    {
        if (b == null) return;
        if (teacherPackOnly)
        {
            string bn = b.name ?? "";
            bool teacherPack = bn.IndexOf("b9c593", StringComparison.OrdinalIgnoreCase) >= 0
                || bn.IndexOf("97073d", StringComparison.OrdinalIgnoreCase) >= 0
                || bn.IndexOf("b67b3d", StringComparison.OrdinalIgnoreCase) >= 0
                || bn.IndexOf("5b184d", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!teacherPack) return;
        }
        try
        {
            AnimationClip[] cs = b.LoadAllAssets<AnimationClip>();
            for (int j = 0; j < cs.Length; j++)
                if (cs[j] != null && !string.IsNullOrEmpty(cs[j].name)) s_Clips[cs[j].name] = cs[j];
            RuntimeAnimatorController[] rs = b.LoadAllAssets<RuntimeAnimatorController>();
            for (int j = 0; j < rs.Length; j++)
                if (rs[j] != null && !string.IsNullOrEmpty(rs[j].name)) s_Controllers[rs[j].name] = rs[j];
        }
        catch { }
    }

    private static void Collect()
    {
        if (Time.unscaledTime - s_LastCollect < 1f) return;
        s_LastCollect = Time.unscaledTime;

        CollectLoaded();

        // 所有老师相关包（含 clip 包）实际都在场景依赖内，由资源系统负责加载。
        // 这里只复用已加载的包，绝不主动 LoadFromFile：一旦提前加载，资源系统随后加载同名包会被判定
        // 为重复加载（bundle == null / unable to load assetBundle），直接导致「进入场景失败」。
        bool allPresent = true;
        for (int i = 0; i < ClipBundles.Length; i++)
        {
            AssetBundle b = FindOrLoadBundle(ClipBundles[i], false);
            if (b == null) { allPresent = false; continue; }
            CollectFrom(b, false);
        }
        for (int i = 0; i < SharedBundles.Length; i++)
        {
            AssetBundle b = FindOrLoadBundle(SharedBundles[i], false);
            if (b != null) CollectFrom(b, false);
        }
        s_AllBundlesChecked = allPresent;

        try
        {
            foreach (AssetBundle b in AssetBundle.GetAllLoadedAssetBundles())
                CollectFrom(b, true);
        }
        catch { }
    }

    /// <summary>返回已加载的老师动画数量（男 Teacher01 + 女 Teacher02），供运行时自检。</summary>
    public static int LoadedTeacherClipCount()
    {
        Collect();
        int n = 0;
        foreach (KeyValuePair<string, AnimationClip> kv in s_Clips)
        {
            if (kv.Key.StartsWith("Teacher01|", StringComparison.Ordinal)
                || kv.Key.StartsWith("Teacher02|", StringComparison.Ordinal)) n++;
        }
        return n;
    }
}
