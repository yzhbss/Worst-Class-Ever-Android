using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using Mono.Cecil;
using Mono.Cecil.Cil;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// 电脑版 DLL 模组 → 安卓可用模组包转换器核心（纯托管代码，IL2CPP / PC 端共用）。
///
/// 转换范围：
///  1) 原包内的 JSON 数值覆盖表；
///  2) DLL 内嵌的 JSON 配置表资源；
///  3) Harmony Prefix/Postfix 中线性、可静态证明的常量字段/属性赋值
///     （提取为 port-patches.json 规则，安卓端由 PortDllPatchRunner 用反射执行）。
/// 不能安全转换的指令（Transpiler、Finalizer、分支逻辑、方法调用等）会写入报告中的不支持项。
/// </summary>
public static class PortDllConverterCore
{
    public const string PatchesFileName = "port-patches.json";
    public const string ReportFileName = "port-convert-report.txt";

    private const int MaxDllBytes = 32 * 1024 * 1024;
    private const int MaxDllCount = 12;
    private const int MaxJsonBytes = 8 * 1024 * 1024;
    private const int MaxTypes = 10000;
    private const int MaxMethods = 100000;
    public const int MaxRules = 256;
    private const int MaxOverrides = 32;

    /// <summary>cfg.Tables 中的合法配置表文件名。</summary>
    private static readonly HashSet<string> TableFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "tbgamesetting.json", "tbstudentnumbalance.json", "tblevelbalance.json",
        "tbexpression.json", "tbfx.json", "tbitem.json", "tblanguage.json",
        "tbquestion.json", "tbrandompool.json", "tbscene.json", "tbunit.json"
    };

    private static readonly HashSet<string> HostAssemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "0harmony", "harmony", "mono.cecil", "worstclassever.modapi",
        "mscorlib", "netstandard", "system", "unityengine", "unityengine.coremodule",
        "unityengine.uimodule", "unityengine.animmodule", "unityengine.physicsmodule",
        "newtonsoft.json", "assembly-csharp", "assembly-csharp-firstpass", "rewired"
    };

    public sealed class PatchRule
    {
        public string id;
        public string assembly;
        public string type;
        public string member;
        public string memberKind;   // Field | Property
        public bool isStatic;
        public string valueType;
        public string value;
        public string source;
    }

    public sealed class ConversionResult
    {
        public string Id = "";
        public string Name = "";
        public string Version = "1.0.0";
        public string SourcePath = "";
        public bool HasDll;
        public int DllCount;
        public bool PlaceholderTableAdded;
        public string Error = "";
        public readonly Dictionary<string, byte[]> Overrides = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        public readonly List<PatchRule> Rules = new List<PatchRule>();
        public readonly List<string> Notes = new List<string>();
        public readonly List<string> Unsupported = new List<string>();

        public string Summary
        {
            get
            {
                return "JSON 覆盖 " + Overrides.Count + " 个 · 常量补丁规则 " + Rules.Count + " 条"
                    + (DllCount > 0 ? " · 解析 DLL " + DllCount + " 个" : "")
                    + (Unsupported.Count > 0 ? " · 不支持项 " + Unsupported.Count + " 条" : "");
            }
        }

        public string ReportText
        {
            get
            {
                var sb = new StringBuilder();
                sb.AppendLine("DLL 模组转换报告");
                sb.AppendLine("================");
                sb.AppendLine("模组: " + Name + " [" + Id + "] v" + Version);
                sb.AppendLine("来源: " + SourcePath);
                sb.AppendLine("结果: " + Summary);
                if (!string.IsNullOrEmpty(Error)) sb.AppendLine("错误: " + Error);
                if (PlaceholderTableAdded) sb.AppendLine("提示: 已添加空白占位配置表 tbgamesetting.json 以通过安卓模组包校验。");
                sb.AppendLine();
                sb.AppendLine("[JSON 覆盖表]");
                if (Overrides.Count == 0) sb.AppendLine("  (无)");
                foreach (var kv in Overrides.OrderBy(k => k.Key, StringComparer.OrdinalIgnoreCase))
                    sb.AppendLine("  " + kv.Key + " (" + kv.Value.Length + " B)");
                sb.AppendLine();
                sb.AppendLine("[可转换的常量补丁规则]");
                if (Rules.Count == 0) sb.AppendLine("  (无)");
                foreach (var r in Rules)
                    sb.AppendLine("  " + r.type + "." + r.member + (r.isStatic ? " [静态]" : " [实例]")
                        + " = " + r.value + " (" + r.valueType + ")  <- " + r.source);
                if (Notes.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("[转换说明]");
                    foreach (var n in Notes) sb.AppendLine("  " + n);
                }
                if (Unsupported.Count > 0)
                {
                    sb.AppendLine();
                    sb.AppendLine("[无法转换 / 需要动态代码执行]");
                    foreach (var u in Unsupported) sb.AppendLine("  " + u);
                }
                return sb.ToString();
            }
        }
    }

    // ------------------------------------------------------------------ 对外入口

    public static ConversionResult Analyze(string sourcePath)
    {
        return Convert(sourcePath, null, false);
    }

    public static ConversionResult Convert(string sourcePath, string outputDirectory)
    {
        return Convert(sourcePath, outputDirectory, true);
    }

    private static ConversionResult Convert(string sourcePath, string outputDirectory, bool writeOutput)
    {
        var result = new ConversionResult { SourcePath = sourcePath ?? "" };
        if (string.IsNullOrWhiteSpace(sourcePath)) { result.Error = "未指定来源路径"; return result; }

        try
        {
            string manifestText;
            var dlls = new List<KeyValuePair<string, byte[]>>();
            ReadSource(sourcePath, out manifestText, out dlls, result);

            var manifest = ParseManifest(manifestText);
            result.Id = SanitizeId(manifest != null && !string.IsNullOrWhiteSpace(manifest["id"]) ? manifest["id"] : Path.GetFileNameWithoutExtension(sourcePath));
            result.Name = manifest != null && !string.IsNullOrWhiteSpace(manifest["name"]) ? manifest["name"] : result.Id;
            result.Version = manifest != null && !string.IsNullOrWhiteSpace(manifest["version"]) ? manifest["version"] : "1.0.0";
            if (!IsVersionValid(result.Version)) result.Version = "1.0.0";

            result.HasDll = dlls.Count > 0;
            result.DllCount = dlls.Count;

            foreach (var dll in dlls)
            {
                if (result.Rules.Count + result.Unsupported.Count > 2000) break;
                AnalyzeDll(dll.Key, dll.Value, result);
            }

            // 无 JSON 覆盖表但有补丁规则时，添加一张空白合法表让包通过原版校验
            if (result.Overrides.Count == 0 && result.Rules.Count > 0)
            {
                result.Overrides["tbgamesetting.json"] = Encoding.UTF8.GetBytes("[]");
                result.PlaceholderTableAdded = true;
            }

            if (writeOutput && !string.IsNullOrEmpty(outputDirectory))
            {
                WritePackage(result, outputDirectory);
            }
        }
        catch (Exception ex)
        {
            result.Error = ex.GetType().Name + ": " + ex.GetBaseException().Message;
        }
        return result;
    }

    // ------------------------------------------------------------------ 来源读取

    private static void ReadSource(string source, out string manifestText, out List<KeyValuePair<string, byte[]>> dlls, ConversionResult result)
    {
        manifestText = null;
        dlls = new List<KeyValuePair<string, byte[]>>();
        bool isZip = source.EndsWith(".zip", StringComparison.OrdinalIgnoreCase) && File.Exists(source);

        if (isZip)
        {
            using (var fs = File.OpenRead(source))
            using (var zip = new ZipArchive(fs, ZipArchiveMode.Read))
            {
                string prefix = "";
                ZipArchiveEntry manifestEntry = null;
                foreach (var e in zip.Entries)
                {
                    string n = e.FullName.Replace('\\', '/');
                    string f = Path.GetFileName(n);
                    if (f.Equals("mod.json", StringComparison.OrdinalIgnoreCase))
                    {
                        manifestEntry = e;
                        prefix = n.Substring(0, n.Length - f.Length);
                        break;
                    }
                }
                if (manifestEntry == null) throw new InvalidDataException("压缩包内找不到 mod.json");
                using (var sr = new StreamReader(manifestEntry.Open(), Encoding.UTF8, true)) manifestText = sr.ReadToEnd();

                foreach (var e in zip.Entries)
                {
                    if (e.Length <= 0 || e.Length > MaxDllBytes) continue;
                    string n = e.FullName.Replace('\\', '/');
                    string rel = !string.IsNullOrEmpty(prefix) && n.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                        ? n.Substring(prefix.Length) : n;
                    if (rel.EndsWith("/")) continue;
                    string fileName = Path.GetFileName(rel);
                    if (fileName.Equals("mod.json", StringComparison.OrdinalIgnoreCase)) continue;

                    string table = CanonicalTable(fileName);
                    bool isDll = fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
                    if (table == null && !isDll) continue;

                    using (var ms = new MemoryStream())
                    {
                        using (var es = e.Open()) es.CopyTo(ms);
                        byte[] bytes = ms.ToArray();
                        if (isDll)
                        {
                            string asmName = Path.GetFileNameWithoutExtension(fileName);
                            if (!HostAssemblies.Contains(asmName) && dlls.Count < MaxDllCount)
                                dlls.Add(new KeyValuePair<string, byte[]>(fileName, bytes));
                        }
                        else if (table != null && bytes.Length <= MaxJsonBytes && result.Overrides.Count < MaxOverrides)
                        {
                            result.Overrides[table] = bytes;
                        }
                    }
                }
            }
            return;
        }

        if (!Directory.Exists(source)) throw new DirectoryNotFoundException("来源不存在: " + source);
        string manifestPath = Path.Combine(source, "mod.json");
        if (!File.Exists(manifestPath)) throw new FileNotFoundException("找不到 mod.json", manifestPath);
        manifestText = File.ReadAllText(manifestPath, Encoding.UTF8);

        string[] all = Directory.GetFiles(source, "*", SearchOption.AllDirectories);
        for (int i = 0; i < all.Length; i++)
        {
            string file = all[i];
            var fi = new FileInfo(file);
            if (!fi.Exists || fi.Length <= 0 || fi.Length > MaxDllBytes) continue;
            string fileName = fi.Name;
            if (fileName.Equals("mod.json", StringComparison.OrdinalIgnoreCase)) continue;
            string table = CanonicalTable(fileName);
            bool isDll = fileName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
            if (table == null && !isDll) continue;
            if (isDll)
            {
                string asmName = Path.GetFileNameWithoutExtension(fileName);
                if (!HostAssemblies.Contains(asmName) && dlls.Count < MaxDllCount)
                    dlls.Add(new KeyValuePair<string, byte[]>(fileName, File.ReadAllBytes(file)));
            }
            else if (table != null && fi.Length <= MaxJsonBytes && result.Overrides.Count < MaxOverrides)
            {
                result.Overrides[table] = File.ReadAllBytes(file);
            }
        }
    }

    private static string CanonicalTable(string fileName)
    {
        if (string.IsNullOrEmpty(fileName)) return null;
        string lower = fileName.ToLowerInvariant();
        if (lower.EndsWith(".patch.json", StringComparison.Ordinal))
            lower = lower.Substring(0, lower.Length - ".patch.json".Length) + ".json";
        return TableFiles.Contains(lower) ? lower : null;
    }

    private static Dictionary<string, string> ParseManifest(string text)
    {
        var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (string.IsNullOrWhiteSpace(text)) return dict;
        try
        {
            JObject obj = JObject.Parse(text);
            foreach (var p in obj.Properties())
                if (p.Value != null && p.Value.Type == JTokenType.String)
                    dict[p.Name] = p.Value.Value<string>();
        }
        catch { }
        return dict;
    }

    private static bool IsVersionValid(string v)
    {
        if (string.IsNullOrWhiteSpace(v)) return false;
        var parts = v.Split('.');
        if (parts.Length > 4) return false;
        for (int i = 0; i < parts.Length; i++)
        {
            int n;
            if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n) || n < 0) return false;
        }
        return true;
    }

    // ------------------------------------------------------------------ DLL 静态分析

    private static void AnalyzeDll(string dllName, byte[] bytes, ConversionResult result)
    {
        using (var resolver = new DefaultAssemblyResolver())
        {
            foreach (var d in resolver.GetSearchDirectories()) resolver.RemoveSearchDirectory(d);
            using (var ms = new MemoryStream(bytes, false))
            using (var module = ModuleDefinition.ReadModule(ms, new ReaderParameters
            {
                AssemblyResolver = resolver,
                InMemory = true,
                ReadSymbols = false,
                ReadingMode = ReadingMode.Deferred
            }))
            {
                string assemblyName = module.Assembly != null ? module.Assembly.Name.Name : Path.GetFileNameWithoutExtension(dllName);
                if (HostAssemblies.Contains(assemblyName))
                {
                    result.Notes.Add("跳过宿主程序集 " + dllName);
                    return;
                }

                ExtractEmbeddedJson(module, result);

                var stack = new Stack<TypeDefinition>(module.Types.Reverse());
                int typeCount = 0, methodCount = 0;
                while (stack.Count > 0)
                {
                    var type = stack.Pop();
                    if (++typeCount > MaxTypes || (methodCount += type.Methods.Count) > MaxMethods)
                    {
                        result.Unsupported.Add(dllName + "：DLL 类型/方法数量超过静态分析上限");
                        break;
                    }
                    for (int i = type.NestedTypes.Count - 1; i >= 0; i--) stack.Push(type.NestedTypes[i]);
                    InspectType(assemblyName, dllName, type, result);
                }
            }
        }
    }

    private static void ExtractEmbeddedJson(ModuleDefinition module, ConversionResult result)
    {
        foreach (var res in module.Resources)
        {
            var er = res as EmbeddedResource;
            if (er == null) continue;
            string name = er.Name ?? "";
            string table = CanonicalTable(Path.GetFileName(name.Replace('\\', '/')));
            if (table == null || result.Overrides.ContainsKey(table) || result.Overrides.Count >= MaxOverrides) continue;
            try
            {
                using (var stream = er.GetResourceStream())
                using (var ms = new MemoryStream())
                {
                    stream.CopyTo(ms);
                    if (ms.Length > MaxJsonBytes) continue;
                    byte[] data = ms.ToArray();
                    JArray.Parse(Encoding.UTF8.GetString(data));
                    result.Overrides[table] = data;
                    result.Notes.Add("从 DLL 内嵌资源提取配置表 " + table + " (" + er.Name + ")");
                }
            }
            catch { }
        }
    }

    private static void InspectType(string assemblyName, string dllName, TypeDefinition type, ConversionResult result)
    {
        bool classPatch = HasAttr(type.CustomAttributes, "HarmonyLib.HarmonyPatch");
        bool anyPatch = false;
        foreach (var method in type.Methods)
        {
            string kind = PatchKind(method, classPatch);
            if (kind == null) continue;
            anyPatch = true;
            string src = dllName + "!" + type.FullName.Replace('/', '+') + "::" + method.Name;

            if (kind == "Transpiler" || kind == "Finalizer")
            {
                AddUnsupported(result, src + " (" + kind + ")：需要改写 IL 指令或捕获异常，安卓 IL2CPP 无法转换");
                continue;
            }
            if (method.Name == "TargetMethod" || method.Name == "TargetMethods"
                || HasAttr(method.CustomAttributes, "HarmonyLib.HarmonyTargetMethod")
                || HasAttr(method.CustomAttributes, "HarmonyLib.HarmonyTargetMethods"))
            {
                AddUnsupported(result, src + "：动态选择补丁目标，无法静态转换");
                continue;
            }

            var target = ReadHarmonyTarget(type.CustomAttributes);
            target = ReadHarmonyTarget(method.CustomAttributes, target);
            if (target == null)
            {
                AddUnsupported(result, src + "：未找到静态 HarmonyPatch 目标声明");
                continue;
            }

            ExtractIlAssignments(assemblyName, src, method, result);
        }

        if (!anyPatch && HasAttr(type.CustomAttributes, "HarmonyLib.HarmonyPatchAll"))
            AddUnsupported(result, dllName + "!" + type.FullName.Replace('/', '+') + "：批量补丁无法静态转换");
    }

    private static void AddUnsupported(ConversionResult result, string text)
    {
        if (result.Unsupported.Count < 80 && !result.Unsupported.Contains(text))
            result.Unsupported.Add(text);
    }

    private static bool HasAttr(IEnumerable<CustomAttribute> attrs, string fullName)
    {
        foreach (var a in attrs)
            if (a.AttributeType != null && a.AttributeType.FullName == fullName) return true;
        return false;
    }

    private static string PatchKind(MethodDefinition method, bool classPatch)
    {
        string[] kinds = { "Prefix", "Postfix", "Transpiler", "Finalizer" };
        for (int i = 0; i < kinds.Length; i++)
        {
            if (HasAttr(method.CustomAttributes, "HarmonyLib.Harmony" + kinds[i])
                || (classPatch && method.Name == kinds[i])) return kinds[i];
        }
        return null;
    }

    private sealed class HarmonyTarget
    {
        public string TypeName;
        public string MethodName;
    }

    private static HarmonyTarget ReadHarmonyTarget(IEnumerable<CustomAttribute> attrs, HarmonyTarget current = null)
    {
        HarmonyTarget t = current != null ? new HarmonyTarget { TypeName = current.TypeName, MethodName = current.MethodName } : new HarmonyTarget();
        foreach (var a in attrs)
        {
            if (a.AttributeType == null || a.AttributeType.FullName != "HarmonyLib.HarmonyPatch") continue;
            foreach (var arg in a.ConstructorArguments)
            {
                if (arg.Type == null) continue;
                if (arg.Type.FullName == "System.Type")
                {
                    var tr = arg.Value as TypeReference;
                    if (tr != null) t.TypeName = tr.FullName.Replace('/', '+');
                }
                else if (arg.Type.FullName == "System.String")
                {
                    string s = arg.Value as string;
                    if (!string.IsNullOrEmpty(s)) t.MethodName = s;
                }
            }
        }
        return string.IsNullOrEmpty(t.TypeName) ? null : t;
    }

    // ------------------------------------------------------------------ IL 常量赋值识别

    private enum SlotKind { Unknown, Instance, Static, ConstInt, ConstLong, ConstFloat, ConstDouble, ConstString }

    private struct Slot
    {
        public SlotKind Kind;
        public string Text;
    }

    private static void ExtractIlAssignments(string assemblyName, string source, MethodDefinition method, ConversionResult result)
    {
        if (!method.HasBody) return;
        var body = method.Body;
        var slots = new Stack<Slot>();
        bool complex = false;
        var localRules = new List<PatchRule>();

        try
        {
            for (int i = 0; i < body.Instructions.Count; i++)
            {
                if (complex) break;   // 遇到分支/动态调用即停止，只采纳此前可静态证明的线性赋值
                var ins = body.Instructions[i];
                var op = ins.OpCode;
                var operand = ins.Operand;

                if (op == OpCodes.Nop || op == OpCodes.Pop || op == OpCodes.Ret || op == OpCodes.Break) continue;

                if (op == OpCodes.Ldarg_0 || op == OpCodes.Ldarg_1 || op == OpCodes.Ldarg_2 || op == OpCodes.Ldarg_3
                    || op == OpCodes.Ldarg || op == OpCodes.Ldarg_S)
                {
                    int idx = op == OpCodes.Ldarg_0 ? 0 : op == OpCodes.Ldarg_1 ? 1 : op == OpCodes.Ldarg_2 ? 2 : op == OpCodes.Ldarg_3 ? 3
                        : (operand is ParameterDefinition pd ? pd.Sequence : -1);
                    string pname = idx >= 0 && idx < method.Parameters.Count ? method.Parameters[idx].Name : "";
                    if (pname == "__instance" || pname == "instance")
                        slots.Push(new Slot { Kind = SlotKind.Instance });
                    else
                        slots.Push(new Slot { Kind = SlotKind.Unknown });
                    continue;
                }

                if (op == OpCodes.Dup)
                {
                    slots.Push(slots.Count > 0 ? slots.Peek() : new Slot { Kind = SlotKind.Unknown });
                    continue;
                }

                int intVal;
                long longVal;
                if (op == OpCodes.Ldc_I4_M1) { PushConst(slots, SlotKind.ConstInt, "-1"); continue; }
                if (op == OpCodes.Ldc_I4_0 || op == OpCodes.Ldc_I4_1 || op == OpCodes.Ldc_I4_2 || op == OpCodes.Ldc_I4_3
                    || op == OpCodes.Ldc_I4_4 || op == OpCodes.Ldc_I4_5 || op == OpCodes.Ldc_I4_6 || op == OpCodes.Ldc_I4_7
                    || op == OpCodes.Ldc_I4_8)
                {
                    int n = op == OpCodes.Ldc_I4_0 ? 0 : op == OpCodes.Ldc_I4_1 ? 1 : op == OpCodes.Ldc_I4_2 ? 2
                        : op == OpCodes.Ldc_I4_3 ? 3 : op == OpCodes.Ldc_I4_4 ? 4 : op == OpCodes.Ldc_I4_5 ? 5
                        : op == OpCodes.Ldc_I4_6 ? 6 : op == OpCodes.Ldc_I4_7 ? 7 : 8;
                    PushConst(slots, SlotKind.ConstInt, n.ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldc_I4_S)
                {
                    intVal = System.Convert.ToInt32(operand, CultureInfo.InvariantCulture);
                    PushConst(slots, SlotKind.ConstInt, intVal.ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldc_I4)
                {
                    PushConst(slots, SlotKind.ConstInt, System.Convert.ToInt32(operand, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldc_I8)
                {
                    longVal = System.Convert.ToInt64(operand, CultureInfo.InvariantCulture);
                    PushConst(slots, SlotKind.ConstLong, longVal.ToString(CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldc_R4)
                {
                    float f = System.Convert.ToSingle(operand, CultureInfo.InvariantCulture);
                    PushConst(slots, SlotKind.ConstFloat, f.ToString("R", CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldc_R8)
                {
                    double d = System.Convert.ToDouble(operand, CultureInfo.InvariantCulture);
                    PushConst(slots, SlotKind.ConstDouble, d.ToString("R", CultureInfo.InvariantCulture));
                    continue;
                }
                if (op == OpCodes.Ldstr)
                {
                    PushConst(slots, SlotKind.ConstString, operand as string ?? "");
                    continue;
                }
                if (op == OpCodes.Conv_I4 || op == OpCodes.Conv_I8 || op == OpCodes.Conv_R4 || op == OpCodes.Conv_R8
                    || op == OpCodes.Conv_U4 || op == OpCodes.Conv_U8 || op == OpCodes.Conv_I1 || op == OpCodes.Conv_U1)
                {
                    // 常量类型转换：留待反射按目标成员类型解析
                    if (slots.Count > 0 && IsConst(slots.Peek().Kind)) { /* keep */ }
                    else slots.Push(new Slot { Kind = SlotKind.Unknown });
                    continue;
                }

                if (op == OpCodes.Stfld || op == OpCodes.Stsfld)
                {
                    var field = operand as FieldReference;
                    Slot value = slots.Count > 0 ? slots.Pop() : new Slot { Kind = SlotKind.Unknown };
                    Slot target = slots.Count > 0 ? slots.Pop() : new Slot { Kind = SlotKind.Unknown };
                    if (field != null && IsConst(value.Kind) && (op == OpCodes.Stsfld || target.Kind == SlotKind.Instance))
                    {
                        MakeRule(assemblyName, source, field.DeclaringType, field.Name, "Field",
                            op == OpCodes.Stsfld, field.FieldType, value, localRules, result);
                    }
                    else complex = true;
                    continue;
                }

                if (op == OpCodes.Call || op == OpCodes.Callvirt)
                {
                    var callee = operand as MethodReference;
                    if (callee != null && callee.Name.StartsWith("set_", StringComparison.Ordinal)
                        && callee.Parameters.Count == 1 && callee.ReturnType.FullName == "System.Void")
                    {
                        Slot value = slots.Count > 0 ? slots.Pop() : new Slot { Kind = SlotKind.Unknown };
                        Slot target = callee.HasThis ? (slots.Count > 0 ? slots.Pop() : new Slot { Kind = SlotKind.Unknown })
                            : new Slot { Kind = SlotKind.Static };
                        if (IsConst(value.Kind) && (!callee.HasThis || target.Kind == SlotKind.Instance))
                        {
                            MakeRule(assemblyName, source, callee.DeclaringType, callee.Name.Substring(4), "Property",
                                !callee.HasThis, callee.Parameters[0].ParameterType, value, localRules, result);
                        }
                        else complex = true;
                    }
                    else
                    {
                        int pcount = callee != null ? callee.Parameters.Count + (callee.HasThis ? 1 : 0) : 0;
                        for (int k = 0; k < pcount && slots.Count > 0; k++) slots.Pop();
                        if (callee != null && callee.ReturnType.FullName != "System.Void")
                            slots.Push(new Slot { Kind = SlotKind.Unknown });
                        complex = true;
                    }
                    continue;
                }

                if (op.FlowControl == FlowControl.Branch || op.FlowControl == FlowControl.Cond_Branch
                    || op == OpCodes.Switch || op == OpCodes.Throw || op == OpCodes.Newobj
                    || op == OpCodes.Ldsfld || op == OpCodes.Ldfld || op == OpCodes.Ldflda || op == OpCodes.Stind_Ref)
                {
                    complex = true;
                    slots.Clear();
                }
                else
                {
                    // 其余未知指令保守处理
                    if (op.StackBehaviourPop != StackBehaviour.Pop0)
                    {
                        int pop = StackPopCount(op.StackBehaviourPop);
                        for (int k = 0; k < pop && slots.Count > 0; k++) slots.Pop();
                    }
                    if (op.StackBehaviourPush != StackBehaviour.Push0)
                        slots.Push(new Slot { Kind = SlotKind.Unknown });
                    if (op.FlowControl == FlowControl.Call || op.FlowControl == FlowControl.Cond_Branch) complex = true;
                }
            }
        }
        catch (Exception ex)
        {
            AddUnsupported(result, source + "：IL 解析中断 (" + ex.GetType().Name + ")");
        }

        for (int i = 0; i < localRules.Count && result.Rules.Count < MaxRules; i++)
            result.Rules.Add(localRules[i]);

        if (complex)
            AddUnsupported(result, source + "：包含条件分支 / 方法调用 / 动态计算，仅已提取的常量赋值可转换");
    }

    private static int StackPopCount(StackBehaviour b)
    {
        switch (b)
        {
            case StackBehaviour.Pop1: case StackBehaviour.Popi: case StackBehaviour.Popref: return 1;
            case StackBehaviour.Pop1_pop1: case StackBehaviour.Popi_pop1: case StackBehaviour.Popi_popi:
            case StackBehaviour.Popi_popi8: case StackBehaviour.Popi_popr4: case StackBehaviour.Popi_popr8:
            case StackBehaviour.Popref_pop1: case StackBehaviour.Popref_popi: return 2;
            case StackBehaviour.Popi_popi_popi: case StackBehaviour.Popref_popi_popi:
            case StackBehaviour.Popref_popi_popi8: case StackBehaviour.Popref_popi_popr4:
            case StackBehaviour.Popref_popi_popr8: case StackBehaviour.Popref_popi_popref:
            case StackBehaviour.PopAll: return 3;
            default: return 0;
        }
    }

    private static bool IsConst(SlotKind k)
    {
        return k == SlotKind.ConstInt || k == SlotKind.ConstLong || k == SlotKind.ConstFloat
            || k == SlotKind.ConstDouble || k == SlotKind.ConstString;
    }

    private static void PushConst(Stack<Slot> slots, SlotKind kind, string text)
    {
        slots.Push(new Slot { Kind = kind, Text = text });
    }

    private static void MakeRule(string assemblyName, string source, TypeReference declaring, string member,
        string memberKind, bool isStatic, TypeReference valueType, Slot value,
        List<PatchRule> localRules, ConversionResult result)
    {
        if (declaring == null || string.IsNullOrEmpty(member)) return;
        string typeName = declaring.FullName.Replace('/', '+');
        string vt = valueType != null ? valueType.FullName : "System.Int32";
        string text = value.Text;
        if (!IsConst(value.Kind)) return;

        // 枚举按底层整型存储，反射时按枚举类型解析
        var rule = new PatchRule
        {
            id = typeName + "::" + member,
            assembly = ScopeName(declaring),
            type = typeName,
            member = member,
            memberKind = memberKind,
            isStatic = isStatic,
            valueType = vt,
            value = text,
            source = source
        };
        for (int i = 0; i < localRules.Count; i++)
        {
            var q = localRules[i];
            if (q.id == rule.id && q.isStatic == rule.isStatic && q.value == rule.value) return;
        }
        localRules.Add(rule);
    }

    private static string ScopeName(TypeReference type)
    {
        while (type is TypeSpecification spec) type = spec.ElementType;
        if (type == null) return "";
        var ar = type.Scope as AssemblyNameReference;
        if (ar != null) return ar.Name;
        var md = type.Scope as ModuleDefinition;
        if (md != null) return md.Assembly != null ? md.Assembly.Name.Name : md.Name;
        return type.Scope != null ? type.Scope.Name : "";
    }

    // ------------------------------------------------------------------ 输出包

    public static void WritePackage(ConversionResult result, string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);
        var manifest = new JObject
        {
            ["id"] = result.Id,
            ["name"] = result.Name,
            ["version"] = result.Version,
            ["apiVersion"] = 1,
            ["description"] = "DLL 模组转换（安卓）：" + result.Summary
        };
        File.WriteAllText(Path.Combine(outputDirectory, "mod.json"), manifest.ToString(Formatting.Indented), new UTF8Encoding(false));

        string cfgDir = Path.Combine(outputDirectory, "Overrides", "Assets", "Pack", "Data", "Config");
        Directory.CreateDirectory(cfgDir);
        foreach (var kv in result.Overrides)
            File.WriteAllBytes(Path.Combine(cfgDir, kv.Key), kv.Value);

        if (result.Rules.Count > 0)
        {
            var arr = new JArray();
            foreach (var r in result.Rules)
            {
                arr.Add(new JObject
                {
                    ["id"] = r.id ?? "",
                    ["assembly"] = r.assembly ?? "",
                    ["type"] = r.type ?? "",
                    ["member"] = r.member ?? "",
                    ["memberKind"] = r.memberKind ?? "Field",
                    ["isStatic"] = r.isStatic,
                    ["valueType"] = r.valueType ?? "",
                    ["value"] = r.value ?? "",
                    ["source"] = r.source ?? ""
                });
            }
            File.WriteAllText(Path.Combine(outputDirectory, PatchesFileName), arr.ToString(Formatting.Indented), new UTF8Encoding(false));
        }
        File.WriteAllText(Path.Combine(outputDirectory, ReportFileName), result.ReportText, new UTF8Encoding(false));
    }

    public static string SanitizeId(string id)
    {
        if (string.IsNullOrWhiteSpace(id)) id = "mod";
        var sb = new StringBuilder();
        for (int i = 0; i < id.Length && sb.Length < 120; i++)
        {
            char c = char.ToLowerInvariant(id[i]);
            if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '-') sb.Append(c);
            else sb.Append('_');
        }
        string s = sb.ToString().Trim('_', '.', '-');
        if (s.Length < 2) s = "mod_" + Math.Abs(id.GetHashCode()).ToString("x", CultureInfo.InvariantCulture);
        if (!char.IsLower(s[0]) && !char.IsDigit(s[0])) s = "m_" + s;
        return s;
    }

    /// <summary>把转换结果打包成可直接导入游戏的 .zip（供电脑端工具使用）。</summary>
    public static void WriteZip(ConversionResult result, string zipPath)
    {
        string temp = zipPath + ".tmpdir";
        if (Directory.Exists(temp)) Directory.Delete(temp, true);
        WritePackage(result, temp);
        if (File.Exists(zipPath)) File.Delete(zipPath);
        using (var fs = File.Create(zipPath))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (var file in Directory.GetFiles(temp, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(temp, file).Replace('\\', '/');
                var entry = zip.CreateEntry(rel, CompressionLevel.Optimal);
                using (var output = entry.Open())
                using (var input = File.OpenRead(file))
                    input.CopyTo(output);
            }
        }
        Directory.Delete(temp, true);
    }
}
