using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace WorstClassEver.Modding
{
	public sealed class ModConflictAnalyzer
	{
		private readonly ModDllInspector dllInspector = new ModDllInspector();

		public Dictionary<string, ModStaticInspection> ScanCatalog(IEnumerable<ModInfo> catalog)
		{
			return ScanCatalog(catalog, inspectDlls: true);
		}

		public Dictionary<string, ModStaticInspection> ScanCatalog(IEnumerable<ModInfo> catalog, bool inspectDlls)
		{
			Dictionary<string, ModStaticInspection> dictionary = new Dictionary<string, ModStaticInspection>(StringComparer.Ordinal);
			foreach (ModInfo item in catalog)
			{
				if (item.Missing || !string.IsNullOrEmpty(item.Error) || dictionary.ContainsKey(item.PackageKey))
				{
					continue;
				}
				ModStaticInspection modStaticInspection = new ModStaticInspection
				{
					Id = item.Id,
					Name = item.Name,
					PackageKey = item.PackageKey,
					DeclaredConflicts = (item.Manifest.conflictsWith ?? Array.Empty<string>())
				};
				try
				{
					modStaticInspection.JsonPatchFields = ModJsonOverrides.GetDeclaredPatchFields(item);
				}
				catch (Exception ex)
				{
					modStaticInspection.Notes.Add("JSON 预览读取失败：" + ex.Message);
				}
				if (item.HasCode & inspectDlls)
				{
					try
					{
						foreach (string path in ModCatalog.GetAssemblyPaths(item))
						{
							ModStaticInspection modStaticInspection2 = dllInspector.Inspect(path, item.DirectoryPath);
							modStaticInspection.Targets.AddRange(modStaticInspection2.Targets);
							modStaticInspection.Notes.AddRange(modStaticInspection2.Notes.Select((string note) => Path.GetFileName(path) + "：" + note));
						}
					}
					catch (Exception ex2)
					{
						modStaticInspection.Notes.Add("DLL 元信息扫描待补充：" + ex2.GetBaseException().Message);
					}
					modStaticInspection.Notes.Add("已读取 " + modStaticInspection.Targets.Count + " 个 Harmony 补丁声明项；重启后补充实际运行目标。");
				}
				dictionary.Add(item.PackageKey, modStaticInspection);
			}
			return dictionary;
		}

		public ModConflictReport BuildReport(IReadOnlyDictionary<string, ModStaticInspection> preview, IEnumerable<ModSelection> selections, IEnumerable<ModInfo> runningMods = null)
		{
			List<ModStaticInspection> list = new List<ModStaticInspection>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			ModSelection[] array = selections.Where((ModSelection modSelection) => modSelection.enabled).ToArray();
			HashSet<string> hashSet2 = new HashSet<string>(from choice in array
				group choice by choice.id into @group
				where @group.Count() > 1
				select @group.Key, StringComparer.Ordinal);
			ModSelection[] array2 = array;
			foreach (ModSelection selection in array2)
			{
				if (hashSet2.Contains(selection.id) || !hashSet.Add(selection.id))
				{
					continue;
				}
				if (!preview.TryGetValue(selection.Key, out var value))
				{
					ModStaticInspection[] array3 = preview.Values.Where((ModStaticInspection modStaticInspection) => modStaticInspection.Id == selection.id && (string.IsNullOrEmpty(selection.packageKey) || modStaticInspection.PackageKey == selection.Key)).ToArray();
					if (array3.Length != 1)
					{
						continue;
					}
					value = array3[0];
				}
				list.Add(value);
			}
			ModConflictReport modConflictReport = new ModConflictReport();
			AddJson(modConflictReport, list);
			AddDeclared(modConflictReport, list);
			AddStaticTargets(modConflictReport, list);
			foreach (ModStaticInspection item in list)
			{
				if (item.Notes.Count > 0)
				{
					ModConflictNotice modConflictNotice = new ModConflictNotice
					{
						Kind = ModConflictKind.ScanInformation,
						Subject = "DLL / 文件预览范围",
						Note = string.Join("\n", item.Notes.Distinct(StringComparer.Ordinal))
					};
					modConflictNotice.Parties.Add(Party(item));
					modConflictReport.Notices.Add(modConflictNotice);
				}
			}
			if (runningMods != null)
			{
				AddRuntime(modConflictReport, runningMods.ToArray());
			}
			return modConflictReport;
		}

		private static ModConflictParty Party(ModStaticInspection inspection)
		{
			return new ModConflictParty
			{
				ModId = inspection.Id,
				Name = inspection.Name,
				PackageKey = inspection.PackageKey
			};
		}

		private static void AddJson(ModConflictReport report, List<ModStaticInspection> mods)
		{
			foreach (IGrouping<(string, string, string), (ModStaticInspection, ModJsonOverrides.JsonPatchField)> item in from entry in mods.SelectMany((ModStaticInspection mod) => mod.JsonPatchFields.Select((ModJsonOverrides.JsonPatchField field) => (Mod: mod, Field: field)))
				group entry by (LogicalPath: entry.Field.LogicalPath, RowKey: entry.Field.RowKey, Name: entry.Field.Name))
			{
				ModJsonOverrides.JsonPatchField first = item.First().Item2;
				if (item.Any(((ModStaticInspection Mod, ModJsonOverrides.JsonPatchField Field) entry) => !JToken.DeepEquals(first.Value, entry.Field.Value)))
				{
					AddJsonNotice(report, first.Subject, item.Select(((ModStaticInspection Mod, ModJsonOverrides.JsonPatchField Field) entry) => entry.Mod).ToArray());
				}
			}
		}

		private static void AddJsonNotice(ModConflictReport report, string subject, ModStaticInspection[] contributors)
		{
			ModConflictNotice modConflictNotice = new ModConflictNotice
			{
				Kind = ModConflictKind.JsonOverride,
				Subject = subject,
				WinnerId = contributors[^1].Id
			};
			modConflictNotice.Parties.AddRange(contributors.Select(Party));
			report.Notices.Add(modConflictNotice);
		}

		private static void AddDeclared(ModConflictReport report, List<ModStaticInspection> mods)
		{
			Dictionary<string, ModStaticInspection> dictionary = mods.ToDictionary((ModStaticInspection modStaticInspection) => modStaticInspection.Id, StringComparer.Ordinal);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (ModStaticInspection mod in mods)
			{
				foreach (string item2 in mod.DeclaredConflicts.Where((string id) => id != mod.Id).Distinct(StringComparer.Ordinal))
				{
					if (item2 != null && dictionary.TryGetValue(item2, out var value))
					{
						string item = string.Join("|", new string[2] { mod.Id, item2 }.OrderBy((string result) => result, StringComparer.Ordinal));
						if (hashSet.Add(item))
						{
							ModConflictNotice modConflictNotice = new ModConflictNotice();
							modConflictNotice.Kind = ModConflictKind.Declared;
							modConflictNotice.Subject = ModText.Get("DetailDeclaredSource", mod.Name);
							modConflictNotice.HighRisk = true;
							ModConflictNotice modConflictNotice2 = modConflictNotice;
							modConflictNotice2.Parties.Add(Party(mod));
							modConflictNotice2.Parties.Add(Party(value));
							report.Notices.Add(modConflictNotice2);
						}
					}
				}
			}
		}

		private static void AddStaticTargets(ModConflictReport report, List<ModStaticInspection> mods)
		{
			Dictionary<string, ModConflictNotice> dictionary = new Dictionary<string, ModConflictNotice>(StringComparer.Ordinal);
			foreach (var item in mods.SelectMany((ModStaticInspection modStaticInspection) => modStaticInspection.Targets.Select((ModPatchTarget target3) => new
			{
				Mod = modStaticInspection,
				Target = target3
			})).GroupBy(item => item.Target.BaseKey, StringComparer.Ordinal))
			{
				var array = item.ToArray();
				for (int num = 0; num < array.Length; num++)
				{
					for (int num2 = num + 1; num2 < array.Length; num2++)
					{
						ModPatchTarget target = array[num].Target;
						ModPatchTarget target2 = array[num2].Target;
						ModStaticInspection mod = array[num].Mod;
						ModStaticInspection mod2 = array[num2].Mod;
						if (!(mod.Id == mod2.Id) && (target.ArgumentTypes == null || target2.ArgumentTypes == null || target.ArgumentTypes.SequenceEqual(target2.ArgumentTypes, StringComparer.Ordinal)))
						{
							ModPatchTarget obj = ((target.ArgumentTypes != null) ? target : target2);
							bool flag = target.ArgumentTypes == null || target2.ArgumentTypes == null;
							string display = obj.Display;
							string key = mod.Id + "|" + mod2.Id + "|" + target.BaseKey + "|" + display;
							if (!dictionary.TryGetValue(key, out var value))
							{
								value = new ModConflictNotice
								{
									Kind = ModConflictKind.StaticPatch,
									Subject = display,
									Note = (flag ? ModText.Get("DetailWildcardPatch") : string.Empty)
								};
								value.Parties.Add(Party(mod));
								value.Parties.Add(Party(mod2));
								dictionary.Add(key, value);
							}
							value.HighRisk |= target.HighRisk || target2.HighRisk;
							if (!value.Parties[0].Patches.Contains(target.PatchKind))
							{
								value.Parties[0].Patches.Add(target.PatchKind);
							}
							if (!value.Parties[1].Patches.Contains(target2.PatchKind))
							{
								value.Parties[1].Patches.Add(target2.PatchKind);
							}
						}
					}
				}
			}
			report.Notices.AddRange(dictionary.Values);
		}

		private static void AddRuntime(ModConflictReport report, ModInfo[] mods)
		{
			try
			{
				foreach (MethodBase allPatchedMethod in Harmony.GetAllPatchedMethods())
				{
					Patches patchInfo = Harmony.GetPatchInfo(allPatchedMethod);
					if (patchInfo == null)
					{
						continue;
					}
					Dictionary<string, ModConflictParty> dictionary = new Dictionary<string, ModConflictParty>(StringComparer.Ordinal);
					bool highRisk = false;
					AddRuntimePatches(dictionary, mods, patchInfo.Prefixes, "Prefix", ref highRisk);
					AddRuntimePatches(dictionary, mods, patchInfo.Postfixes, "Postfix", ref highRisk);
					AddRuntimePatches(dictionary, mods, patchInfo.Transpilers, "Transpiler", ref highRisk);
					AddRuntimePatches(dictionary, mods, patchInfo.Finalizers, "Finalizer", ref highRisk);
					if (dictionary.Count >= 2 && !dictionary.Values.All((ModConflictParty party) => party.ModId == null))
					{
						ModConflictNotice modConflictNotice = new ModConflictNotice
						{
							Kind = ModConflictKind.RuntimePatch,
							Subject = MethodLabel(allPatchedMethod),
							HighRisk = highRisk
						};
						modConflictNotice.Parties.AddRange(dictionary.Values.OrderBy((ModConflictParty party) => party.Display, StringComparer.Ordinal));
						report.Notices.Add(modConflictNotice);
					}
				}
			}
			catch (Exception ex)
			{
				foreach (ModInfo modInfo in mods)
				{
					ModConflictNotice modConflictNotice2 = new ModConflictNotice
					{
						Kind = ModConflictKind.ScanInformation,
						Subject = "本次运行的补丁信息待刷新",
						Note = ex.Message
					};
					modConflictNotice2.Parties.Add(new ModConflictParty
					{
						ModId = modInfo.Id,
						Name = modInfo.Name,
						PackageKey = modInfo.PackageKey
					});
					report.Notices.Add(modConflictNotice2);
				}
			}
		}

		private static void AddRuntimePatches(Dictionary<string, ModConflictParty> parties, ModInfo[] mods, IEnumerable<Patch> patches, string kind, ref bool highRisk)
		{
			foreach (Patch patch in patches)
			{
				ModConflictParty modConflictParty = ResolveParty(mods, patch);
				if (!parties.TryGetValue(modConflictParty.Key, out var value))
				{
					parties.Add(modConflictParty.Key, value = modConflictParty);
				}
				bool flag = kind == "Prefix" && patch.PatchMethod.ReturnType == typeof(bool);
				highRisk |= (kind == "Transpiler") | flag;
				int priority = patch.priority;
				string text = kind + "，priority=" + priority + (flag ? "，可跳过原方法" : "");
				if (patch.before != null && patch.before.Length != 0)
				{
					text = text + "，before=" + string.Join(",", patch.before);
				}
				if (patch.after != null && patch.after.Length != 0)
				{
					text = text + "，after=" + string.Join(",", patch.after);
				}
				if (!value.Patches.Contains(text))
				{
					value.Patches.Add(text);
				}
			}
		}

		private static ModConflictParty ResolveParty(ModInfo[] mods, Patch patch)
		{
			ModInfo modInfo = mods.FirstOrDefault((ModInfo mod) => mod.Id == patch.owner);
			if (modInfo == null)
			{
				string location = null;
				try
				{
					location = patch.PatchMethod.DeclaringType?.Assembly.Location;
				}
				catch
				{
				}
				if (!string.IsNullOrEmpty(location))
				{
					ModInfo[] array = mods.Where((ModInfo mod) =>
					{
						if (!string.IsNullOrEmpty(mod.DirectoryPath))
						{
							string fullPath = Path.GetFullPath(location);
							string text = Path.GetFullPath(mod.DirectoryPath).TrimEnd(Path.DirectorySeparatorChar);
							char directorySeparatorChar = Path.DirectorySeparatorChar;
							return fullPath.StartsWith(text + directorySeparatorChar, StringComparison.OrdinalIgnoreCase);
						}
						return false;
					}).ToArray();
					if (array.Length == 1)
					{
						modInfo = array[0];
					}
				}
			}
			if (modInfo != null)
			{
				return new ModConflictParty
				{
					ModId = modInfo.Id,
					Name = modInfo.Name,
					Owner = patch.owner,
					PackageKey = modInfo.PackageKey
				};
			}
			return new ModConflictParty
			{
				Name = ModText.Get("ExternalPatchName"),
				Owner = (patch.owner ?? "?")
			};
		}

		private static string MethodLabel(MethodBase method)
		{
			return (method.DeclaringType?.FullName ?? "<dynamic>") + "." + method.Name + "(" + string.Join(", ", from parameter in method.GetParameters()
				select parameter.ParameterType.FullName ?? parameter.ParameterType.Name) + ")";
		}
	}
}
