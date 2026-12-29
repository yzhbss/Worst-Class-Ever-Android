using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;
using Newtonsoft.Json.Linq;
using WorstClassEver.Modding;

/// <summary>
/// 在安卓 IL2CPP 下执行 DLL 模组转换器产出的 port-patches.json 常量补丁规则。
/// 只做反射字段/属性赋值，不加载任何电脑版 DLL，不需要 JIT / Harmony。
/// </summary>
public class PortDllPatchRunner : MonoBehaviour
{
    private const string PatchesFileName = "port-patches.json";
    private const int MaxRules = 256;

    private sealed class Rule
    {
        public string Assembly;
        public string Type;
        public string Member;
        public string MemberKind;
        public bool IsStatic;
        public string ValueType;
        public string Value;
        public Type ResolvedType;
        public System.Reflection.FieldInfo Field;
        public System.Reflection.PropertyInfo Property;
        public object ParsedValue;
        public bool Resolved;
        public readonly HashSet<int> AppliedObjects = new HashSet<int>();
        public bool StaticApplied;
    }

    private static PortDllPatchRunner s_Instance;
    private readonly List<Rule> _rules = new List<Rule>();
    private float _nextScan;
    private int _loadedHash;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void AutoInit()
    {
        EnsureCreated();
    }

    public static void EnsureCreated()
    {
        if (s_Instance != null) return;
        var go = new GameObject("PortDllPatchRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        s_Instance = go.AddComponent<PortDllPatchRunner>();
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
        ApplyAll();
    }

    private void Start()
    {
        ApplyAll();
        _nextScan = Time.unscaledTime + 1f;
    }

    private void Update()
    {
        if (Time.unscaledTime < _nextScan) return;
        _nextScan = Time.unscaledTime + 3f;
        Reload();
        ApplyAll();
    }

    private void Reload()
    {
        string dir = ModRuntime.InstalledDirectory;
        int hash = 0;
        var files = new List<string>();
        try
        {
            if (Directory.Exists(dir))
            {
                string[] dirs = Directory.GetDirectories(dir);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string p = Path.Combine(dirs[i], PatchesFileName);
                    if (File.Exists(p)) { files.Add(p); hash ^= p.GetHashCode() ^ (int)File.GetLastWriteTimeUtc(p).Ticks; }
                }
            }
        }
        catch { return; }
        if (hash == _loadedHash && _rules.Count > 0) return;
        _loadedHash = hash;
        _rules.Clear();

        System.Reflection.Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
        for (int i = 0; i < files.Count; i++)
        {
            try
            {
                string text = File.ReadAllText(files[i]);
                JArray arr = JArray.Parse(text);
                for (int k = 0; k < arr.Count && _rules.Count < MaxRules; k++)
                {
                    var obj = arr[k] as JObject;
                    if (obj == null) continue;
                    var r = new Rule
                    {
                        Assembly = Str(obj, "assembly"),
                        Type = Str(obj, "type"),
                        Member = Str(obj, "member"),
                        MemberKind = Str(obj, "memberKind"),
                        IsStatic = Bool(obj, "isStatic"),
                        ValueType = Str(obj, "valueType"),
                        Value = Str(obj, "value")
                    };
                    if (string.IsNullOrEmpty(r.Type) || string.IsNullOrEmpty(r.Member)) continue;
                    Resolve(r, assemblies);
                    if (r.Resolved) _rules.Add(r);
                }
            }
            catch { }
        }
    }

    private static string Str(JObject o, string key)
    {
        JToken v;
        return o.TryGetValue(key, out v) && v != null && v.Type != JTokenType.Null ? v.Value<string>() : "";
    }

    private static bool Bool(JObject o, string key)
    {
        JToken v;
        return o.TryGetValue(key, out v) && v != null && v.Type == JTokenType.Boolean && v.Value<bool>();
    }

    private static void Resolve(Rule r, Assembly[] assemblies)
    {
        Type t = null;
        for (int i = 0; i < assemblies.Length; i++)
        {
            try
            {
                var candidate = assemblies[i].GetType(r.Type, false);
                if (candidate == null) continue;
                if (t == null) t = candidate;
                if (string.Equals(assemblies[i].GetName().Name, r.Assembly, StringComparison.OrdinalIgnoreCase))
                {
                    t = candidate;
                    break;
                }
            }
            catch { }
        }
        if (t == null)
        {
            try { t = Type.GetType(r.Type, false); } catch { }
        }
        if (t == null) return;

        try
        {
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic
                | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
            if (r.MemberKind == "Property")
            {
                var p = t.GetProperty(r.Member, flags);
                if (p == null || !p.CanWrite) return;
                r.Property = p;
                r.ParsedValue = ParseValue(p.PropertyType, r.Value);
            }
            else
            {
                var f = t.GetField(r.Member, flags);
                if (f == null) return;
                r.Field = f;
                r.ParsedValue = ParseValue(f.FieldType, r.Value);
            }
            r.ResolvedType = t;
            r.Resolved = true;
        }
        catch { }
    }

    private static object ParseValue(Type target, string text)
    {
        if (target == null || text == null) return null;
        Type u = Nullable.GetUnderlyingType(target) ?? target;
        if (u == typeof(string)) return text;
        if (u == typeof(bool)) return text == "1" || bool.Parse(text);
        if (u.IsEnum)
        {
            long n;
            if (long.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out n))
                return Enum.ToObject(u, Convert.ChangeType(n, Enum.GetUnderlyingType(u), CultureInfo.InvariantCulture));
            return Enum.Parse(u, text, true);
        }
        if (u == typeof(float)) return float.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (u == typeof(double)) return double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture);
        if (u == typeof(long)) return long.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        if (u == typeof(ulong)) return ulong.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture);
        if (u == typeof(int) || u == typeof(short) || u == typeof(byte) || u == typeof(sbyte) || u == typeof(uint) || u == typeof(ushort))
            return Convert.ChangeType(int.Parse(text, NumberStyles.Integer, CultureInfo.InvariantCulture), u, CultureInfo.InvariantCulture);
        return Convert.ChangeType(text, u, CultureInfo.InvariantCulture);
    }

    private void ApplyAll()
    {
        for (int i = 0; i < _rules.Count; i++)
        {
            var r = _rules[i];
            if (!r.Resolved) continue;
            try
            {
                if (r.IsStatic)
                {
                    if (r.StaticApplied) continue;
                    SetValue(r, null);
                    r.StaticApplied = true;
                }
                else if (typeof(UnityEngine.Object).IsAssignableFrom(r.ResolvedType))
                {
                    UnityEngine.Object[] objs = Resources.FindObjectsOfTypeAll(r.ResolvedType);
                    for (int k = 0; k < objs.Length; k++)
                    {
                        var o = objs[k];
                        if (o == null) continue;
                        int id = o.GetInstanceID();
                        if (!r.AppliedObjects.Add(id)) continue;
                        SetValue(r, o);
                    }
                }
            }
            catch { }
        }
    }

    private static void SetValue(Rule r, object target)
    {
        if (r.Field != null) r.Field.SetValue(target, r.ParsedValue);
        else r.Property.SetValue(target, r.ParsedValue, null);
    }
}
