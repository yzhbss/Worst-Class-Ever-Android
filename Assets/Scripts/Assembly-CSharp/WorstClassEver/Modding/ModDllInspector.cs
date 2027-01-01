using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using HarmonyLib;
using Mono.Cecil;

namespace WorstClassEver.Modding
{
	public sealed class ModDllInspector
	{
		private sealed class Target
		{
			public TypeReference Type;

			public string Name;

			public int MethodType;

			public string[] Arguments;

			public int[] Variations;

			public Target Copy()
			{
				return (Target)MemberwiseClone();
			}
		}

		private readonly Dictionary<string, ModStaticInspection> cache = new Dictionary<string, ModStaticInspection>(StringComparer.Ordinal);

		public ModStaticInspection Inspect(string path, string packageDirectory)
		{
			if (new FileInfo(path).Length > 33554432)
			{
				throw new InvalidDataException("DLL 超过静态扫描上限 32MiB");
			}
			byte[] buffer = File.ReadAllBytes(path);
			string key;
			using (SHA256 sHA = SHA256.Create())
			{
				key = Path.GetFullPath(path) + ":" + Convert.ToBase64String(sHA.ComputeHash(buffer));
			}
			if (cache.TryGetValue(key, out var value))
			{
				return value;
			}
			ModStaticInspection modStaticInspection = new ModStaticInspection();
			using (DefaultAssemblyResolver defaultAssemblyResolver = new DefaultAssemblyResolver())
			{
				string[] searchDirectories = defaultAssemblyResolver.GetSearchDirectories();
				foreach (string directory in searchDirectories)
				{
					defaultAssemblyResolver.RemoveSearchDirectory(directory);
				}
				foreach (string item in new string[6]
				{
					packageDirectory,
					Path.Combine(packageDirectory, "libs"),
					Path.GetDirectoryName(path),
					Path.GetDirectoryName(typeof(Harmony).Assembly.Location),
					Path.GetDirectoryName(typeof(ModRuntime).Assembly.Location),
					Path.GetDirectoryName(typeof(object).Assembly.Location)
				}.Where((string text) => !string.IsNullOrEmpty(text) && Directory.Exists(text)).Distinct())
				{
					defaultAssemblyResolver.AddSearchDirectory(item);
				}
				using MemoryStream stream = new MemoryStream(buffer, writable: false);
				using ModuleDefinition moduleDefinition = ModuleDefinition.ReadModule(stream, new ReaderParameters
				{
					AssemblyResolver = defaultAssemblyResolver,
					ReadSymbols = false,
					InMemory = true,
					ReadingMode = ReadingMode.Deferred
				});
				Stack<TypeDefinition> stack = new Stack<TypeDefinition>(moduleDefinition.Types.Reverse());
				int num = 0;
				int num2 = 0;
				while (stack.Count > 0)
				{
					TypeDefinition typeDefinition = stack.Pop();
					if (++num > 10000 || (num2 += typeDefinition.Methods.Count) > 100000)
					{
						throw new InvalidDataException("DLL 静态扫描数量超过上限");
					}
					foreach (TypeDefinition item2 in typeDefinition.NestedTypes.Reverse())
					{
						stack.Push(item2);
					}
					InspectType(typeDefinition, modStaticInspection);
				}
			}
			if (cache.Count > 256)
			{
				cache.Clear();
			}
			cache[key] = modStaticInspection;
			return modStaticInspection;
		}

		private static void InspectType(TypeDefinition type, ModStaticInspection inspection)
		{
			bool classPatch = Has(type.CustomAttributes, "HarmonyPatch") || Has(type.CustomAttributes, "HarmonyPatchAll");
			var array = (from method in type.Methods
				select new
				{
					Method = method,
					Kind = PatchKind(method, classPatch)
				} into item
				where item.Kind != null
				select item).ToArray();
			if (array.Length == 0)
			{
				return;
			}
			if (Has(type.CustomAttributes, "HarmonyPatchAll") || type.Methods.Any((MethodDefinition method) => method.Name == "TargetMethod" || method.Name == "TargetMethods" || Has(method.CustomAttributes, "HarmonyTargetMethod") || Has(method.CustomAttributes, "HarmonyTargetMethods")))
			{
				inspection.Notes.Add(type.FullName.Replace('/', '+') + "：目标由动态方法或批量规则选择，重启后查看实际补丁。");
				return;
			}
			Target target;
			try
			{
				target = ReadTarget(type.CustomAttributes, new Target());
			}
			catch (Exception ex)
			{
				inspection.Notes.Add(type.FullName + "：目标声明读取失败，重启后查看实际补丁。" + ex.GetBaseException().Message);
				return;
			}
			var array2 = array;
			foreach (var anon in array2)
			{
				try
				{
					Target target2 = ReadTarget(anon.Method.CustomAttributes, target.Copy());
					string text = target2.Name;
					switch (target2.MethodType)
					{
					case 1:
						if (text != null)
						{
							text = "get_" + text;
						}
						break;
					case 2:
						if (text != null)
						{
							text = "set_" + text;
						}
						break;
					case 3:
						text = ".ctor";
						break;
					case 4:
						text = ".cctor";
						break;
					}
					if (target2.Type == null || string.IsNullOrEmpty(text) || target2.MethodType > 4)
					{
						inspection.Notes.Add(type.FullName.Replace('/', '+') + "：目标声明待运行时确认。");
						continue;
					}
					string[] array3 = target2.Arguments?.ToArray();
					if (array3 != null && target2.Variations != null)
					{
						for (int num2 = 0; num2 < array3.Length && num2 < target2.Variations.Length; num2++)
						{
							if (target2.Variations[num2] == 1 || target2.Variations[num2] == 2)
							{
								array3[num2] += "&";
							}
							else if (target2.Variations[num2] == 3)
							{
								array3[num2] += "*";
							}
						}
					}
					inspection.Targets.Add(new ModPatchTarget
					{
						AssemblyName = ScopeName(target2.Type),
						TypeName = target2.Type.FullName.Replace('/', '+'),
						MethodName = text,
						ArgumentTypes = array3,
						PatchKind = anon.Kind,
						HighRisk = (anon.Kind == "Transpiler" || (anon.Kind == "Prefix" && anon.Method.ReturnType.FullName == "System.Boolean"))
					});
				}
				catch (Exception ex2)
				{
					inspection.Notes.Add(type.FullName + "." + anon.Method.Name + "：扫描待补充。" + ex2.GetBaseException().Message);
				}
			}
		}

		private static bool Has(IEnumerable<CustomAttribute> attributes, string name)
		{
			return attributes.Any((CustomAttribute attribute) => attribute.AttributeType.FullName == "HarmonyLib." + name);
		}

		private static string PatchKind(MethodDefinition method, bool convention)
		{
			string[] array = new string[4] { "Prefix", "Postfix", "Transpiler", "Finalizer" };
			foreach (string text in array)
			{
				if (Has(method.CustomAttributes, "Harmony" + text) || (convention && method.Name == text))
				{
					return text;
				}
			}
			return null;
		}

		private static Target ReadTarget(IEnumerable<CustomAttribute> attributes, Target target)
		{
			foreach (CustomAttribute item in attributes.Where((CustomAttribute attribute) => attribute.AttributeType.FullName == "HarmonyLib.HarmonyPatch"))
			{
				foreach (CustomAttributeArgument constructorArgument in item.ConstructorArguments)
				{
					if (constructorArgument.Type.FullName == "System.Type")
					{
						target.Type = constructorArgument.Value as TypeReference;
					}
					else if (constructorArgument.Type.FullName == "System.String")
					{
						target.Name = constructorArgument.Value as string;
					}
					else if (constructorArgument.Type.FullName == "HarmonyLib.MethodType")
					{
						target.MethodType = Convert.ToInt32(constructorArgument.Value);
					}
					else
					{
						if (!(constructorArgument.Type is ArrayType arrayType) || !(constructorArgument.Value is CustomAttributeArgument[] source))
						{
							continue;
						}
						if (arrayType.ElementType.FullName == "System.Type")
						{
							target.Arguments = source.Select((CustomAttributeArgument value) => ((TypeReference)value.Value).FullName.Replace('/', '+')).ToArray();
						}
						else if (arrayType.ElementType.FullName == "HarmonyLib.ArgumentType")
						{
							target.Variations = source.Select((CustomAttributeArgument value) => Convert.ToInt32(value.Value)).ToArray();
						}
					}
				}
			}
			return target;
		}

		private static string ScopeName(TypeReference type)
		{
			while (type is TypeSpecification typeSpecification)
			{
				type = typeSpecification.ElementType;
			}
			if (type.Scope is AssemblyNameReference assemblyNameReference)
			{
				return assemblyNameReference.Name;
			}
			if (type.Scope is ModuleDefinition moduleDefinition)
			{
				return moduleDefinition.Assembly?.Name.Name ?? moduleDefinition.Name;
			}
			return type.Scope?.Name ?? string.Empty;
		}
	}
}
