using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 老师动作包运行时兜底（Android 1.3.0）：
/// 老师动作分散在 Teacher01(24 clips) / Teacher02(17 clips) 两个动作包，控制器与模型在 b67b3dad 包。
/// 若依赖包加载顺序导致控制器缺失、绑错（例如绑到 PlayerAnim）或当前状态没有动作，
/// 这里在模型绑定时补齐正确的控制器、强制 AlwaysAnimate / Rebind，并让老师回到 Idle 动作，
/// 避免男/女老师 T-pose、站着不动或动作不全。
/// </summary>
public static class PortTeacherAnimPack
{
    private static readonly Dictionary<string, AnimationClip> s_Clips = new Dictionary<string, AnimationClip>();
    private static readonly Dictionary<string, RuntimeAnimatorController> s_Controllers = new Dictionary<string, RuntimeAnimatorController>();
    private static float s_LastCollect = -10f;

    public static void Ensure(Animator animator, GameObject model)
    {
        if (animator == null || model == null) return;
        bool female = model.name.IndexOf("Teacher2", StringComparison.OrdinalIgnoreCase) >= 0;
        bool male = !female && model.name.IndexOf("Teacher", StringComparison.OrdinalIgnoreCase) >= 0;
        if (!female && !male) return;

        string want = female ? "TeacherAnim2" : "TeacherAnim";
        Collect();

        RuntimeAnimatorController ctrl;
        if (!s_Controllers.TryGetValue(want, out ctrl) || ctrl == null)
        {
            ctrl = animator.runtimeAnimatorController;
        }
        if (ctrl != null)
        {
            RuntimeAnimatorController cur = animator.runtimeAnimatorController;
            // 控制器缺失或错绑到别的角色（如 PlayerAnim）时，换回老师专用控制器
            if (cur == null || !string.Equals(cur.name, want, StringComparison.OrdinalIgnoreCase))
            {
                try { animator.runtimeAnimatorController = ctrl; }
                catch { }
            }
        }

        try
        {
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.runtimeAnimatorController != null && !animator.isInitialized)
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
    }

    private static void Collect()
    {
        if (s_Clips.Count > 0 && Time.unscaledTime - s_LastCollect < 1f) return;
        s_LastCollect = Time.unscaledTime;

        try
        {
            AnimationClip[] clips = Resources.FindObjectsOfTypeAll<AnimationClip>();
            for (int i = 0; i < clips.Length; i++)
            {
                if (clips[i] != null && !string.IsNullOrEmpty(clips[i].name))
                    s_Clips[clips[i].name] = clips[i];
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
            AssetBundle[] bundles = AssetBundle.GetAllLoadedAssetBundles();
            for (int i = 0; i < bundles.Length; i++)
            {
                AssetBundle b = bundles[i];
                if (b == null) continue;
                string bn = b.name;
                bool teacherPack = bn.IndexOf("b9c593", StringComparison.OrdinalIgnoreCase) >= 0
                    || bn.IndexOf("97073d", StringComparison.OrdinalIgnoreCase) >= 0
                    || bn.IndexOf("b67b3d", StringComparison.OrdinalIgnoreCase) >= 0;
                if (!teacherPack) continue;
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
