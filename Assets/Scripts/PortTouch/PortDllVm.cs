using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Text;
using Newtonsoft.Json.Linq;
using UnityEngine;
using WorstClassEver.Modding;

/// <summary>
/// 安卓 IL2CPP 下的通用 DLL 模组逻辑执行器。
/// 不加载电脑版 DLL、不需要 JIT/Harmony：执行转换器从 Harmony Prefix/Postfix
/// 导出的 port-il.json 指令序列。游戏源码关键入口在编译期预埋 HasHook 守卫，
/// 无模组时仅一次静态布尔查询，几乎零开销。
/// </summary>
public class PortDllVm : MonoBehaviour
{
    private const string IlFileName = "port-il.json";
    private const int MaxPatches = 256;
    private const int MaxSteps = 20000;

    private sealed class Ins
    {
        public int offset;
        public string op;
        public string arg;
        public int targetIndex = -1;
    }

    private sealed class RefSlot
    {
        public object Value;
        public RefSlot(object value) { Value = value; }
    }

    private sealed class Patch
    {
        public string source;
        public string kind;
        public string targetType;
        public string targetMethod;
        public string[] paramTypes = new string[0];
        public string[] paramNames = new string[0];
        public string[] localTypes = new string[0];
        public int[] argMap = new int[0];         // 补丁参数索引 -> 原方法参数索引（-1 表示 Harmony 注入参数）
        public string[] argRefTypes = new string[0];
        public readonly List<Ins> code = new List<Ins>();
        public readonly Dictionary<int, int> offsetToIndex = new Dictionary<int, int>();
    }

    private sealed class Context
    {
        public Patch patch;
        public object instance;
        public object[] args;
        public object[] locals;
        public object result;
        public RefSlot resultRef;
        public RefSlot[] argRefs;
        public bool resultSet;
    }

    private static PortDllVm s_Instance;
    private static readonly Dictionary<string, List<Patch>> s_Hooks = new Dictionary<string, List<Patch>>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> s_HookKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> s_HookMethods = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    private static readonly Dictionary<string, Type> s_TypeCache = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
    private static bool s_TypesBuilt;
    private float _nextScan;
    private static int s_LoadedHash;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (s_Instance != null) return;
        var go = new GameObject("PortDllVm");
        UnityEngine.Object.DontDestroyOnLoad(go);
        s_Instance = go.AddComponent<PortDllVm>();
    }

    private void OnEnable()
    {
        s_Instance = this;
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
        Reload();
    }

    private void OnDisable()
    {
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
        if (s_Instance == this) s_Instance = null;
    }

    private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
    {
        Reload();
    }

    private void Update()
    {
        // 不再每 3 秒重扫目录与反序列化 port-il.json：固定间隔的大 JSON 解析会造成周期性卡顿。
        // 游戏内导入/删除模组时由 PortModFloatWindow 调用 NotifyModsChanged() 立即重载；
        // 这里仅每 60 秒做一次不读文件的目录时间戳检查，用于感知外部直接放入的文件。
        if (Time.unscaledTime < _nextScan) return;
        _nextScan = Time.unscaledTime + 60f;
        int hash;
        FindIlFiles(out hash);
        if (hash != s_LoadedHash) Reload();
    }

    /// <summary>模组导入/删除后立即刷新 IL 补丁，避免轮询带来的固定间隔卡顿。</summary>
    public static void NotifyModsChanged()
    {
        EnsureCreated();
        Reload();
    }

    /// <summary>预埋 hook 的零开销守卫：没有任何已安装 IL 补丁时直接返回 false。</summary>
    public static bool HasHook(string hookKey)
    {
        if (s_Hooks.Count == 0) return false;
        return s_HookKeys.Contains(hookKey);
    }

    public static bool HasHookMethod(string methodName)
    {
        if (s_Hooks.Count == 0) return false;
        return s_HookMethods.Contains(methodName);
    }

    public static void Prefix(string hookKey, object instance, object[] args)
    {
        Invoke(hookKey, "Prefix", instance, args, null);
    }

    public static void Postfix(string hookKey, object instance, object[] args, object result)
    {
        Invoke(hookKey, "Postfix", instance, args, result);
    }

    /// <summary>编译期预埋入口：按方法名查找匹配的 IL 补丁，并用实例类型二次确认目标类。</summary>
    public static void PrefixByMethod(string methodName, object instance, object[] args)
    {
        InvokeMethod(methodName, "Prefix", instance, args, null);
    }

    public static object PostfixByMethod(string methodName, object instance, object[] args, object result)
    {
        return InvokeMethod(methodName, "Postfix", instance, args, result);
    }

    private static object InvokeMethod(string methodName, string kind, object instance, object[] args, object result)
    {
        if (s_Hooks.Count == 0 || !s_HookMethods.Contains(methodName)) return result;
        string instType = instance != null ? instance.GetType().Name : "";
        object current = result;
        foreach (var kv in s_Hooks)
        {
            if (!string.Equals(ShortName(kv.Key.Split(':')[0]), instType, StringComparison.OrdinalIgnoreCase)) continue;
            var list = kv.Value;
            for (int i = 0; i < list.Count; i++)
            {
                Patch p = list[i];
                if (p.kind != kind || !string.Equals(p.targetMethod, methodName, StringComparison.OrdinalIgnoreCase)) continue;
                try { current = Run(p, instance, args, current); }
                catch (Exception e) { Debug.LogWarning("[PortDllVm] " + p.source + ": " + e.Message); }
            }
        }
        return current;
    }

    private static void Invoke(string hookKey, string kind, object instance, object[] args, object result)
    {
        List<Patch> list;
        if (s_Hooks.Count == 0 || !s_Hooks.TryGetValue(hookKey, out list) || list == null) return;
        for (int i = 0; i < list.Count; i++)
        {
            Patch p = list[i];
            if (p.kind != kind) continue;
            try { Run(p, instance, args, result); }
            catch (Exception e) { Debug.LogWarning("[PortDllVm] " + p.source + ": " + e.Message); }
        }
    }

    private static void Reload()
    {
        int hash;
        var files = FindIlFiles(out hash);
        if (hash == s_LoadedHash && s_Hooks.Count > 0) return;
        s_LoadedHash = hash;
        s_Hooks.Clear();
        s_HookKeys.Clear();
        s_HookMethods.Clear();
        if (files.Count == 0) return;

        for (int i = 0; i < files.Count && s_HookKeys.Count < MaxPatches; i++)
        {
            try
            {
                JArray arr = JArray.Parse(File.ReadAllText(files[i]));
                for (int k = 0; k < arr.Count && s_HookKeys.Count < MaxPatches; k++)
                {
                    JObject o = arr[k] as JObject;
                    if (o == null) continue;
                    Patch p = ParsePatch(o);
                    if (p == null || p.code.Count == 0 || string.IsNullOrEmpty(p.targetMethod)) continue;
                    string key = p.targetType + "::" + p.targetMethod;
                    List<Patch> list;
                    if (!s_Hooks.TryGetValue(key, out list))
                    {
                        list = new List<Patch>();
                        s_Hooks[key] = list;
                        s_HookKeys.Add(key);
                        string shortType = ShortName(p.targetType);
                        if (!string.IsNullOrEmpty(shortType) && !string.Equals(shortType, p.targetType, StringComparison.OrdinalIgnoreCase))
                            s_HookKeys.Add(shortType + "::" + p.targetMethod);
                    }
                    s_HookMethods.Add(p.targetMethod);
                    list.Add(p);
                }
            }
            catch { }
        }
    }

    private static List<string> FindIlFiles(out int hash)
    {
        hash = 0;
        var files = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            var roots = new List<string>();
            roots.Add(ModRuntime.InstalledDirectory);
            string shared = ModRuntime.SharedModDirectory;
            if (!string.IsNullOrEmpty(shared)) roots.Add(shared);
            roots.Add(Path.Combine(ModRuntime.StateDirectory, "Installed"));
            for (int r = 0; r < roots.Count; r++)
            {
                string root = roots[r];
                if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) continue;
                string[] dirs = Directory.GetDirectories(root);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string p = Path.Combine(dirs[i], IlFileName);
                    if (!File.Exists(p)) continue;
                    string full = Path.GetFullPath(p);
                    if (!seen.Add(full)) continue;
                    files.Add(full);
                    hash ^= full.GetHashCode() ^ (int)File.GetLastWriteTimeUtc(full).Ticks;
                }
            }
        }
        catch { }
        return files;
    }

    private static Patch ParsePatch(JObject o)
    {
        var p = new Patch();
        p.source = Str(o, "source");
        p.kind = Str(o, "kind");
        p.targetType = Str(o, "targetType");
        p.targetMethod = Str(o, "targetMethod");
        p.paramTypes = StrArray(o, "paramTypes");
        p.paramNames = StrArray(o, "paramNames");
        p.localTypes = StrArray(o, "localTypes");
        JArray code = o["code"] as JArray;
        if (code == null) return null;
        for (int i = 0; i < code.Count && p.code.Count < MaxSteps; i++)
        {
            JObject ci = code[i] as JObject;
            if (ci == null) continue;
            var ins = new Ins
            {
                offset = ci["offset"] != null ? ci["offset"].Value<int>() : i,
                op = Str(ci, "op"),
                arg = Str(ci, "arg")
            };
            p.code.Add(ins);
            p.offsetToIndex[ins.offset] = p.code.Count - 1;
        }
        for (int i = 0; i < p.code.Count; i++)
        {
            if (p.code[i].arg.StartsWith("il:", StringComparison.Ordinal))
            {
                string[] parts = p.code[i].arg.Substring(3).Split(',');
                int idx;
                int.TryParse(parts[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out idx);
                p.code[i].targetIndex = p.offsetToIndex.ContainsKey(idx) ? p.offsetToIndex[idx] : -1;
            }
        }
        // Harmony 注入参数（__instance / __result / __state / __N）不占用原方法参数索引。
        // 建立映射，避免真实参数整体错位（例如 Prefix(Player __instance, float dt) 的 dt 必须取 args[0]）。
        p.argMap = new int[p.paramNames.Length];
        p.argRefTypes = new string[p.paramNames.Length];
        int original = 0;
        for (int i = 0; i < p.paramNames.Length; i++)
        {
            string n = p.paramNames[i] ?? "";
            string pt = i < p.paramTypes.Length ? p.paramTypes[i] ?? "" : "";
            p.argRefTypes[i] = pt.EndsWith("&", StringComparison.Ordinal) ? StripByRef(pt) : "";
            if (n.StartsWith("__", StringComparison.Ordinal)) p.argMap[i] = -1;
            else p.argMap[i] = original++;
        }
        return p;
    }

    private static string Str(JObject o, string key)
    {
        JToken v;
        return o != null && o.TryGetValue(key, out v) && v != null && v.Type != JTokenType.Null ? v.Value<string>() : "";
    }

    private static string[] StrArray(JObject o, string key)
    {
        JArray a = o != null ? o[key] as JArray : null;
        if (a == null) return new string[0];
        var list = new List<string>(a.Count);
        for (int i = 0; i < a.Count; i++) list.Add(a[i] != null ? a[i].Value<string>() : "");
        return list.ToArray();
    }

    private static string ShortName(string full)
    {
        if (string.IsNullOrEmpty(full)) return "";
        int p = full.LastIndexOf('.');
        return p >= 0 && p < full.Length - 1 ? full.Substring(p + 1) : full;
    }

    private static string StripByRef(string name)
    {
        if (!string.IsNullOrEmpty(name) && name.EndsWith("&", StringComparison.Ordinal))
            return name.Substring(0, name.Length - 1);
        return name ?? "";
    }

    private static void BuildTypeCache()
    {
        if (s_TypesBuilt) return;
        s_TypesBuilt = true;
        Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < assemblies.Length; i++)
        {
            Type[] types;
            try { types = assemblies[i].GetTypes(); }
            catch { continue; }
            for (int k = 0; k < types.Length; k++)
            {
                Type t = types[k];
                if (t == null || string.IsNullOrEmpty(t.FullName)) continue;
                if (!s_TypeCache.ContainsKey(t.FullName)) s_TypeCache[t.FullName] = t;
            }
        }
    }

    private static Type ResolveType(string name)
    {
        if (string.IsNullOrEmpty(name)) return null;
        BuildTypeCache();
        Type t;
        if (s_TypeCache.TryGetValue(name, out t)) return t;
        for (int i = 0; i < name.Length; i++)
        {
            if (name[i] != '.' && name[i] != '+') continue;
            string shortName = name.Substring(i + 1);
            if (s_TypeCache.TryGetValue(shortName, out t)) return t;
        }
        return null;
    }

    private static FieldInfo ResolveField(string arg, out string fieldType)
    {
        fieldType = "";
        if (!arg.StartsWith("field:", StringComparison.Ordinal)) return null;
        int bar = arg.IndexOf('|');
        if (bar > 0)
        {
            string meta = arg.Substring(bar + 1);
            if (meta.StartsWith("type:", StringComparison.Ordinal)) fieldType = meta.Substring(5);
            arg = arg.Substring(0, bar);
        }
        int sep = arg.IndexOf("::", 6, StringComparison.Ordinal);
        if (sep < 0) return null;
        Type t = ResolveType(arg.Substring(6, sep - 6));
        string name = arg.Substring(sep + 2);
        if (t == null) return null;
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        while (t != null)
        {
            FieldInfo f = t.GetField(name, flags);
            if (f != null) return f;
            t = t.BaseType;
        }
        return null;
    }

    private static MethodInfo ResolveMethod(string arg, int argCount, out bool isCtor, out Type ctorType)
    {
        isCtor = false;
        ctorType = null;
        if (!arg.StartsWith("call:", StringComparison.Ordinal)) return null;
        string sig = "";
        int bar = arg.IndexOf('|');
        if (bar > 0)
        {
            string meta = arg.Substring(bar + 1);
            if (meta.StartsWith("sig:", StringComparison.Ordinal)) sig = meta.Substring(4);
            arg = arg.Substring(0, bar);
        }
        int sep = arg.IndexOf("::", 5, StringComparison.Ordinal);
        if (sep < 0) return null;
        Type t = ResolveType(arg.Substring(5, sep - 5));
        string name = arg.Substring(sep + 2);
        if (t == null) return null;
        var flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.FlattenHierarchy;
        if (string.Equals(name, ".ctor", StringComparison.Ordinal))
        {
            isCtor = true;
            ctorType = t;
            return null;
        }
        MethodInfo best = null;
        MethodInfo[] methods = t.GetMethods(flags);
        // 优先按转换器导出的参数类型签名精确匹配重载，避免同名重载选错
        if (!string.IsNullOrEmpty(sig))
        {
            string[] sigTypes = sig.Split(',');
            for (int i = 0; i < methods.Length; i++)
            {
                MethodInfo m = methods[i];
                if (!string.Equals(m.Name, name, StringComparison.Ordinal)) continue;
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != sigTypes.Length) continue;
                bool ok = true;
                for (int k = 0; k < ps.Length; k++)
                {
                    string want = ShortName(StripByRef(sigTypes[k]));
                    string have = ShortName(StripByRef(ps[k].ParameterType.FullName));
                    if (!string.Equals(want, have, StringComparison.OrdinalIgnoreCase)) { ok = false; break; }
                }
                if (ok) return m;
            }
        }
        for (int i = 0; i < methods.Length; i++)
        {
            MethodInfo m = methods[i];
            if (!string.Equals(m.Name, name, StringComparison.Ordinal)) continue;
            ParameterInfo[] ps = m.GetParameters();
            int need = ps.Length + (m.IsStatic ? 0 : 1);
            if (argCount >= 0 && (need == argCount || ps.Length == argCount)) return m;
            if (best == null || ps.Length < best.GetParameters().Length) best = m;
        }
        return best;
    }

    private static object[] PopN(List<object> stack, int n)
    {
        var arr = new object[n];
        int start = stack.Count - n;
        if (start < 0) start = 0;
        for (int i = 0; i < n; i++)
        {
            int idx = start + i;
            arr[i] = idx < stack.Count ? stack[idx] : null;
        }
        stack.RemoveRange(start, stack.Count - start);
        return arr;
    }

    private static object Pop(List<object> stack)
    {
        if (stack.Count == 0) return null;
        object v = stack[stack.Count - 1];
        stack.RemoveAt(stack.Count - 1);
        return v;
    }

    private static long ToLong(object v)
    {
        if (v == null) return 0;
        if (v is Enum) return System.Convert.ToInt64(v, CultureInfo.InvariantCulture);
        if (v is string) { long r; return long.TryParse((string)v, out r) ? r : 0; }
        try { return System.Convert.ToInt64(v, CultureInfo.InvariantCulture); }
        catch { return 0; }
    }

    private static double ToDouble(object v)
    {
        if (v == null) return 0;
        if (v is string) { double r; return double.TryParse((string)v, NumberStyles.Float, CultureInfo.InvariantCulture, out r) ? r : 0; }
        try { return System.Convert.ToDouble(v, CultureInfo.InvariantCulture); }
        catch { return 0; }
    }

    private static object ConvertNumeric(object v, string typeName)
    {
        if (v == null || string.IsNullOrEmpty(typeName)) return v;
        Type t = ResolveType(typeName);
        if (t == null) return v;
        try
        {
            if (t == typeof(string)) return v as string ?? System.Convert.ToString(v, CultureInfo.InvariantCulture);
            if (t == typeof(float)) return (float)ToDouble(v);
            if (t == typeof(double)) return ToDouble(v);
            if (t == typeof(long) || t == typeof(ulong)) return ToLong(v);
            if (t == typeof(int) || t == typeof(uint) || t == typeof(short) || t == typeof(ushort)
                || t == typeof(byte) || t == typeof(sbyte) || t.IsEnum)
                return Enum.ToObject(t, ToLong(v));
            if (t == typeof(bool)) return ToLong(v) != 0;
        }
        catch { }
        return v;
    }

    private static object Conv(object v, string op)
    {
        if (v == null) return null;
        if (op.StartsWith("conv.r", StringComparison.Ordinal)) return ToDouble(v);
        long n = ToLong(v);
        if (op == "conv.u1") return (byte)(n & 0xff);
        if (op == "conv.u2") return (ushort)(n & 0xffff);
        if (op == "conv.i2") return (short)(n & 0xffff);
        if (op == "conv.u4" || op == "conv.u") return (uint)(n & 0xffffffffL);
        if (op == "conv.i8" || op == "conv.u8") return n;
        return (int)n;
    }

    private static bool Compare(object a, object b, string op)
    {
        bool uns = op.IndexOf(".un", StringComparison.Ordinal) >= 0;
        bool eq = op.StartsWith("ceq", StringComparison.Ordinal);
        if (eq) return Equals(a, b);
        if (a == null || b == null) return false;
        double da = ToDouble(a), db = ToDouble(b);
        if (op.StartsWith("cgt", StringComparison.Ordinal)) return da > db;
        if (op.StartsWith("clt", StringComparison.Ordinal)) return da < db;
        return !uns && ToLong(a) == ToLong(b);
    }

    private static object Run(Patch p, object instance, object[] args, object result)
    {
        var ctx = new Context
        {
            patch = p,
            instance = instance,
            args = args ?? new object[0],
            result = result,
            resultSet = false,
            locals = new object[p.localTypes.Length]
        };
        ctx.resultRef = new RefSlot(result);
        ctx.argRefs = new RefSlot[ctx.args.Length];
        for (int i = 0; i < ctx.locals.Length; i++)
        {
            Type lt = ResolveType(p.localTypes[i]);
            if (lt != null && lt.IsValueType)
            {
                try { ctx.locals[i] = Activator.CreateInstance(lt); }
                catch { ctx.locals[i] = null; }
            }
        }

        var stack = new List<object>(32);
        int pc = 0;
        int steps = 0;
        while (pc >= 0 && pc < p.code.Count && steps++ < MaxSteps)
        {
            Ins ins = p.code[pc];
            string op = ins.op;
            string arg = ins.arg;
            int next = pc + 1;
            switch (op)
            {
                case "nop": case "break": case "volatile.": case "readonly.": case "tail.":
                    break;
                case "ldnull": stack.Add(null); break;
                case "ldc.i4.m1": case "ldc.i4.M1": stack.Add(-1); break;
                case "ldc.i4.0": stack.Add(0); break;
                case "ldc.i4.1": stack.Add(1); break;
                case "ldc.i4.2": stack.Add(2); break;
                case "ldc.i4.3": stack.Add(3); break;
                case "ldc.i4.4": stack.Add(4); break;
                case "ldc.i4.5": stack.Add(5); break;
                case "ldc.i4.6": stack.Add(6); break;
                case "ldc.i4.7": stack.Add(7); break;
                case "ldc.i4.8": stack.Add(8); break;
                case "ldc.i4.s": case "ldc.i4": case "ldc.i8":
                    stack.Add(ParseNum(arg)); break;
                case "ldc.r4": case "ldc.r8":
                    stack.Add(ParseDbl(arg)); break;
                case "ldstr":
                    stack.Add(arg.StartsWith("str:", StringComparison.Ordinal) ? arg.Substring(4) : arg);
                    break;
                case "dup": stack.Add(stack.Count > 0 ? stack[stack.Count - 1] : null); break;
                case "pop": Pop(stack); break;

                case "ldarg.0": case "ldarg.1": case "ldarg.2": case "ldarg.3":
                case "ldarg.s": case "ldarg":
                case "ldarga.s": case "ldarga":
                    stack.Add(LoadArg(ctx, ArgIndex(op, arg))); break;
                case "starg.s": case "starg":
                    StoreArg(ctx, ArgIndex(op, arg), Pop(stack)); break;
                case "ldloc.0": case "ldloc.1": case "ldloc.2": case "ldloc.3":
                case "ldloc.s": case "ldloc":
                case "ldloca.s": case "ldloca":
                {
                    int li = LocalIndex(op, arg);
                    stack.Add(li >= 0 && li < ctx.locals.Length ? ctx.locals[li] : null);
                    break;
                }
                case "stloc.0": case "stloc.1": case "stloc.2": case "stloc.3":
                case "stloc.s": case "stloc":
                {
                    int li = LocalIndex(op, arg);
                    if (li >= 0 && li < ctx.locals.Length) ctx.locals[li] = Pop(stack);
                    else Pop(stack);
                    break;
                }

                case "ldfld": case "ldflda":
                {
                    object obj = Pop(stack);
                    string ft;
                    FieldInfo f = ResolveField(arg, out ft);
                    stack.Add(f != null && obj != null ? f.GetValue(obj) : null);
                    break;
                }
                case "stfld":
                {
                    object val = Pop(stack);
                    object obj = Pop(stack);
                    string ft;
                    FieldInfo f = ResolveField(arg, out ft);
                    if (f != null && obj != null)
                    {
                        try { f.SetValue(obj, ConvertNumeric(val, string.IsNullOrEmpty(ft) ? f.FieldType.FullName : ft)); } catch { }
                    }
                    break;
                }
                case "ldsfld": case "ldsflda":
                {
                    string ft;
                    FieldInfo f = ResolveField(arg, out ft);
                    stack.Add(f != null ? f.GetValue(null) : null);
                    break;
                }
                case "stsfld":
                {
                    object val = Pop(stack);
                    string ft;
                    FieldInfo f = ResolveField(arg, out ft);
                    if (f != null)
                    {
                        try { f.SetValue(null, ConvertNumeric(val, string.IsNullOrEmpty(ft) ? f.FieldType.FullName : ft)); } catch { }
                    }
                    break;
                }

                case "call": case "callvirt":
                {
                    bool isCtor; Type ctorType;
                    MethodInfo m = ResolveMethod(arg, stack.Count, out isCtor, out ctorType);
                    if (m == null) { stack.Clear(); return ctx.result; }
                    int need = m.GetParameters().Length + (m.IsStatic ? 0 : 1);
                    object[] vals = PopN(stack, need);
                    object recv = null;
                    object[] callArgs;
                    if (m.IsStatic) callArgs = vals;
                    else
                    {
                        recv = vals.Length > 0 ? vals[0] : null;
                        callArgs = new object[Math.Max(0, vals.Length - 1)];
                        Array.Copy(vals, 1, callArgs, 0, callArgs.Length);
                    }
                    ParameterInfo[] ps = m.GetParameters();
                    for (int i = 0; i < ps.Length && i < callArgs.Length; i++)
                        callArgs[i] = ConvertNumeric(callArgs[i], ps[i].ParameterType.FullName);
                    object ret = m.Invoke(recv, callArgs);
                    if (m.ReturnType != typeof(void)) stack.Add(ret);
                    break;
                }
                case "newobj":
                {
                    int sep = arg.IndexOf("::", StringComparison.Ordinal);
                    Type t = sep > 0 ? ResolveType(arg.Substring(0, sep)) : null;
                    if (t == null) { stack.Clear(); return ctx.result; }
                    ConstructorInfo[] ctors = t.GetConstructors(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    ConstructorInfo best = null;
                    for (int i = 0; i < ctors.Length; i++)
                        if (best == null || ctors[i].GetParameters().Length > best.GetParameters().Length) best = ctors[i];
                    object[] vals = PopN(stack, best != null ? best.GetParameters().Length : 0);
                    if (best != null)
                    {
                        ParameterInfo[] ps = best.GetParameters();
                        for (int i = 0; i < ps.Length && i < vals.Length; i++)
                            vals[i] = ConvertNumeric(vals[i], ps[i].ParameterType.FullName);
                    }
                    stack.Add(best != null ? best.Invoke(vals) : Activator.CreateInstance(t));
                    break;
                }

                case "add": case "add.ovf": case "add.ovf.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(IsFloating(a, b) ? (object)(ToDouble(a) + ToDouble(b)) : (object)(ToLong(a) + ToLong(b)));
                    break;
                }
                case "sub": case "sub.ovf": case "sub.ovf.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(IsFloating(a, b) ? (object)(ToDouble(a) - ToDouble(b)) : (object)(ToLong(a) - ToLong(b)));
                    break;
                }
                case "mul": case "mul.ovf": case "mul.ovf.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(IsFloating(a, b) ? (object)(ToDouble(a) * ToDouble(b)) : (object)(ToLong(a) * ToLong(b)));
                    break;
                }
                case "div": case "div.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(IsFloating(a, b) ? (object)(ToDouble(a) / ToDouble(b)) : (object)(ToLong(a) / (ToLong(b) == 0 ? 1 : ToLong(b))));
                    break;
                }
                case "rem": case "rem.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(IsFloating(a, b) ? (object)(ToDouble(a) % ToDouble(b)) : (object)(ToLong(a) % (ToLong(b) == 0 ? 1 : ToLong(b))));
                    break;
                }
                case "neg": stack.Add(-ToDouble(Pop(stack))); break;
                case "and": stack.Add(ToLong(Pop(stack)) & ToLong(Pop(stack))); break;
                case "or": stack.Add(ToLong(Pop(stack)) | ToLong(Pop(stack))); break;
                case "xor": stack.Add(ToLong(Pop(stack)) ^ ToLong(Pop(stack))); break;
                case "shl": { int s = (int)ToLong(Pop(stack)); stack.Add(ToLong(Pop(stack)) << s); break; }
                case "shr": { int s = (int)ToLong(Pop(stack)); stack.Add(ToLong(Pop(stack)) >> s); break; }
                case "shr.un": { int s = (int)ToLong(Pop(stack)); stack.Add((long)((ulong)ToLong(Pop(stack)) >> s)); break; }
                case "not": stack.Add(~ToLong(Pop(stack))); break;
                case "ceq": case "cgt": case "cgt.un": case "clt": case "clt.un":
                {
                    object b = Pop(stack), a = Pop(stack);
                    stack.Add(Compare(a, b, op) ? 1 : 0);
                    break;
                }

                case "br": case "br.s":
                    next = ins.targetIndex; break;
                case "brtrue": case "brtrue.s":
                    if (Truthy(Pop(stack))) next = ins.targetIndex; break;
                case "brfalse": case "brfalse.s":
                    if (!Truthy(Pop(stack))) next = ins.targetIndex; break;
                case "beq": case "beq.s": case "bne.un": case "bne.un.s":
                case "bge": case "bge.s": case "bge.un": case "bge.un.s":
                case "bgt": case "bgt.s": case "bgt.un": case "bgt.un.s":
                case "ble": case "ble.s": case "ble.un": case "ble.un.s":
                case "blt": case "blt.s": case "blt.un": case "blt.un.s":
                {
                    object b = Pop(stack), a = Pop(stack);
                    bool take = BranchTake(op, a, b);
                    if (take) next = ins.targetIndex;
                    break;
                }
                case "switch":
                {
                    object idx = Pop(stack);
                    string[] parts = arg.StartsWith("il:", StringComparison.Ordinal) ? arg.Substring(3).Split(',') : new string[0];
                    int n = (int)ToLong(idx);
                    if (n >= 0 && n < parts.Length)
                    {
                        int off;
                        if (int.TryParse(parts[n], out off) && p.offsetToIndex.ContainsKey(off))
                            next = p.offsetToIndex[off];
                    }
                    break;
                }

                case "isinst":
                {
                    object v = Pop(stack);
                    Type t = ResolveType(arg.StartsWith("type:", StringComparison.Ordinal) ? arg.Substring(5) : arg);
                    stack.Add(t != null && t.IsInstanceOfType(v) ? v : null);
                    break;
                }
                case "castclass":
                {
                    object v = Pop(stack);
                    Type t = ResolveType(arg.StartsWith("type:", StringComparison.Ordinal) ? arg.Substring(5) : arg);
                    stack.Add(t != null && t.IsInstanceOfType(v) ? v : null);
                    break;
                }
                case "box":
                    stack.Add(Pop(stack)); break;
                case "unbox": case "unbox.any":
                {
                    object v = Pop(stack);
                    Type t = ResolveType(arg.StartsWith("type:", StringComparison.Ordinal) ? arg.Substring(5) : arg);
                    stack.Add(ConvertNumeric(v, t != null ? t.FullName : ""));
                    break;
                }
                case "newarr":
                {
                    int len = (int)ToLong(Pop(stack));
                    if (len < 0 || len > 4096) len = 0;
                    Type et = ResolveType(arg.StartsWith("type:", StringComparison.Ordinal) ? arg.Substring(5) : arg);
                    stack.Add(et != null ? Array.CreateInstance(et, len) : new object[len]);
                    break;
                }
                case "ldlen":
                {
                    object v = Pop(stack);
                    Array a = v as Array;
                    stack.Add(a != null ? a.Length : 0);
                    break;
                }
                case "ldelem": case "ldelem.i": case "ldelem.i1": case "ldelem.i2": case "ldelem.i4":
                case "ldelem.i8": case "ldelem.u1": case "ldelem.u2": case "ldelem.u4":
                case "ldelem.r4": case "ldelem.r8": case "ldelem.ref":
                {
                    int i = (int)ToLong(Pop(stack));
                    Array a = Pop(stack) as Array;
                    stack.Add(a != null && i >= 0 && i < a.Length ? a.GetValue(i) : null);
                    break;
                }
                case "stelem": case "stelem.i": case "stelem.i1": case "stelem.i2": case "stelem.i4":
                case "stelem.i8": case "stelem.r4": case "stelem.r8": case "stelem.ref":
                {
                    object v = Pop(stack);
                    int i = (int)ToLong(Pop(stack));
                    Array a = Pop(stack) as Array;
                    if (a != null && i >= 0 && i < a.Length)
                    {
                        try { a.SetValue(ConvertNumeric(v, a.GetType().GetElementType().FullName), i); } catch { }
                    }
                    break;
                }
                case "stind.ref": case "stind.i1": case "stind.i2": case "stind.i4": case "stind.i8":
                case "stind.u1": case "stind.u2": case "stind.u4": case "stind.r4": case "stind.r8":
                {
                    object val = Pop(stack);
                    object addr = Pop(stack);
                    RefSlot slot = addr as RefSlot;
                    if (slot != null) slot.Value = ConvertIndirect(val, op);
                    break;
                }
                case "ldind.ref": case "ldind.i1": case "ldind.i2": case "ldind.i4": case "ldind.i8":
                case "ldind.u1": case "ldind.u2": case "ldind.u4": case "ldind.r4": case "ldind.r8":
                {
                    object addr = Pop(stack);
                    RefSlot slot = addr as RefSlot;
                    stack.Add(slot != null ? ConvertIndirect(slot.Value, op) : addr);
                    break;
                }
                case "initobj": Pop(stack); break;
                case "throw":
                    Pop(stack);
                    return ctx.result;
                case "ret":
                    // Harmony Postfix 修改 ref __result 后，把引用槽的最终值交还预埋 hook
                    if (ctx.resultRef != null && ctx.resultRef.Value != null) ctx.result = ctx.resultRef.Value;
                    return ctx.result;
                default:
                    // 未知指令：保守中止当前补丁执行，避免破坏游戏状态
                    return ctx.result;
            }
            pc = next;
        }
        return ctx.result;
    }

    private static bool IsFloating(object a, object b)
    {
        return a is float || a is double || b is float || b is double;
    }

    private static bool Truthy(object v)
    {
        if (v == null) return false;
        if (v is bool) return (bool)v;
        if (v is string) return !string.IsNullOrEmpty((string)v);
        return ToLong(v) != 0;
    }

    private static bool BranchTake(string op, object a, object b)
    {
        bool uns = op.IndexOf(".un", StringComparison.Ordinal) >= 0;
        if (op.StartsWith("beq", StringComparison.Ordinal)) return Equals(a, b);
        if (op.StartsWith("bne.un", StringComparison.Ordinal)) return !Equals(a, b);
        double da = ToDouble(a), db = ToDouble(b);
        if (op.StartsWith("bge", StringComparison.Ordinal)) return uns ? (ulong)ToLong(a) >= (ulong)ToLong(b) : da >= db;
        if (op.StartsWith("bgt", StringComparison.Ordinal)) return uns ? (ulong)ToLong(a) > (ulong)ToLong(b) : da > db;
        if (op.StartsWith("ble", StringComparison.Ordinal)) return uns ? (ulong)ToLong(a) <= (ulong)ToLong(b) : da <= db;
        if (op.StartsWith("blt", StringComparison.Ordinal)) return uns ? (ulong)ToLong(a) < (ulong)ToLong(b) : da < db;
        return false;
    }

    private static int ArgIndex(string op, string arg)
    {
        if (op.Length > 6 && op[5] == '.')
        {
            int n;
            if (int.TryParse(op.Substring(6), out n)) return n;
        }
        if (arg.StartsWith("arg:", StringComparison.Ordinal))
        {
            int n;
            if (int.TryParse(arg.Substring(4), out n)) return n;
        }
        return 0;
    }

    private static int LocalIndex(string op, string arg)
    {
        if (op.Length > 6 && op[5] == '.')
        {
            int n;
            if (int.TryParse(op.Substring(6), out n)) return n;
        }
        if (arg.StartsWith("local:", StringComparison.Ordinal))
        {
            int n;
            if (int.TryParse(arg.Substring(6), out n)) return n;
        }
        return 0;
    }

    private static object ConvertIndirect(object v, string op)
    {
        if (v == null) return null;
        if (op == "ldind.r4" || op == "stind.r4") return (float)ToDouble(v);
        if (op == "ldind.r8" || op == "stind.r8") return ToDouble(v);
        if (op == "ldind.i8" || op == "stind.i8") return ToLong(v);
        if (op == "ldind.u1" || op == "stind.u1") return (byte)(ToLong(v) & 0xff);
        if (op == "ldind.u2" || op == "stind.u2") return (ushort)(ToLong(v) & 0xffff);
        if (op == "ldind.i2" || op == "stind.i2") return (short)(ToLong(v) & 0xffff);
        if (op == "ldind.i1" || op == "stind.i1") return (sbyte)(ToLong(v) & 0xff);
        if (op == "ldind.u4" || op == "stind.u4") return (uint)(ToLong(v) & 0xffffffffL);
        if (op == "ldind.i4" || op == "stind.i4") return (int)ToLong(v);
        return v;
    }

    private static object LoadArg(Context ctx, int index)
    {
        if (index < 0) return null;
        string name = index < ctx.patch.paramNames.Length ? ctx.patch.paramNames[index] ?? "" : "";
        if (string.Equals(name, "__instance", StringComparison.Ordinal)) return ctx.instance;
        if (string.Equals(name, "__result", StringComparison.Ordinal)) return ctx.resultRef;
        if (string.Equals(name, "__state", StringComparison.Ordinal)) return null;
        if (name.StartsWith("__", StringComparison.Ordinal))
        {
            int p;
            if (name.Length > 2 && int.TryParse(name.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out p)
                && p >= 0 && p < ctx.args.Length)
                return ctx.argRefs[p] ?? (ctx.argRefs[p] = new RefSlot(ctx.args[p]));
            return null;
        }
        int argIdx = index < ctx.patch.argMap.Length ? ctx.patch.argMap[index] : index;
        if (argIdx < 0 || argIdx >= ctx.args.Length) return null;
        bool byRef = index < ctx.patch.argRefTypes.Length && !string.IsNullOrEmpty(ctx.patch.argRefTypes[index]);
        if (byRef && ctx.argRefs != null)
            return ctx.argRefs[argIdx] ?? (ctx.argRefs[argIdx] = new RefSlot(ctx.args[argIdx]));
        return ctx.argRefs != null && ctx.argRefs[argIdx] != null ? (object)ctx.argRefs[argIdx] : ctx.args[argIdx];
    }

    private static void StoreArg(Context ctx, int index, object value)
    {
        if (index < 0) return;
        string name = index < ctx.patch.paramNames.Length ? ctx.patch.paramNames[index] ?? "" : "";
        if (string.Equals(name, "__result", StringComparison.Ordinal))
        {
            if (ctx.resultRef != null) ctx.resultRef.Value = value;
            ctx.result = value;
            ctx.resultSet = true;
            return;
        }
        int argIdx;
        if (name.StartsWith("__", StringComparison.Ordinal))
        {
            int p;
            if (name.Length <= 2 || !int.TryParse(name.Substring(2), NumberStyles.Integer, CultureInfo.InvariantCulture, out p)) return;
            argIdx = p;
        }
        else argIdx = index < ctx.patch.argMap.Length ? ctx.patch.argMap[index] : index;
        if (argIdx < 0 || argIdx >= ctx.args.Length) return;
        if (ctx.argRefs != null && ctx.argRefs[argIdx] != null) ctx.argRefs[argIdx].Value = value;
        else ctx.args[argIdx] = value;
    }

    private static object ParseNum(string arg)
    {
        long l;
        if (long.TryParse(arg, NumberStyles.Integer, CultureInfo.InvariantCulture, out l)) return l;
        return 0;
    }

    private static double ParseDbl(string arg)
    {
        double d;
        return double.TryParse(arg, NumberStyles.Float, CultureInfo.InvariantCulture, out d) ? d : 0d;
    }
}
