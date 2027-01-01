using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace WorstClassEver.Modding
{
	public static class ModDependencies
	{
		public static void ValidateManifest(ModManifest manifest)
		{
			if (manifest.dependencies == null)
			{
				return;
			}
			if (manifest.dependencies.Length > 128)
			{
				throw new InvalidDataException(ModText.Get("Error_DepCount"));
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			ModDependency[] dependencies = manifest.dependencies;
			foreach (ModDependency modDependency in dependencies)
			{
				if (modDependency == null || !ModCatalog.IsValidId(modDependency.id))
				{
					throw new InvalidDataException(ModText.Get("Error_DepId"));
				}
				if (modDependency.id == manifest.id)
				{
					throw new InvalidDataException(ModText.Get("Error_DepSelf", modDependency.id));
				}
				if (!hashSet.Add(modDependency.id))
				{
					throw new InvalidDataException(ModText.Get("Error_DepDuplicate", modDependency.id));
				}
				if (modDependency.name != null && modDependency.name.Length > 128)
				{
					throw new InvalidDataException(ModText.Get("Error_DepName", modDependency.id));
				}
				Version version = ParseBound(modDependency.minVersion, modDependency.id);
				Version version2 = ParseBound(modDependency.maxVersion, modDependency.id);
				if (version != null && version2 != null && version.CompareTo(version2) > 0)
				{
					throw new InvalidDataException(ModText.Get("Error_DepRange", modDependency.id));
				}
				if (!string.IsNullOrEmpty(modDependency.workshopId) && (!ulong.TryParse(modDependency.workshopId, NumberStyles.None, CultureInfo.InvariantCulture, out var result) || result == 0L))
				{
					throw new InvalidDataException(ModText.Get("Error_DepWorkshopId", modDependency.id));
				}
			}
		}

		private static Version ParseBound(string value, string id)
		{
			if (string.IsNullOrEmpty(value))
			{
				return null;
			}
			if (!Version.TryParse(value, out var result))
			{
				throw new InvalidDataException(ModText.Get("Error_DepVersion", id, value));
			}
			return Normalize(result);
		}

		private static Version Normalize(Version version)
		{
			return new Version(version.Major, version.Minor, Math.Max(0, version.Build), Math.Max(0, version.Revision));
		}

		public static ModDependencyReport Analyze(IEnumerable<ModInfo> catalog, IEnumerable<ModSelection> selections)
		{
			if (catalog == null)
			{
				throw new ArgumentNullException("catalog");
			}
			if (selections == null)
			{
				throw new ArgumentNullException("selections");
			}
			Dictionary<string, ModInfo[]> packages = catalog.Where((ModInfo info) => info != null).GroupBy((ModInfo info) => info.Id, StringComparer.Ordinal).ToDictionary((IGrouping<string, ModInfo> group) => group.Key, (IGrouping<string, ModInfo> group) => group.ToArray(), StringComparer.Ordinal);
			ModInfo[] catalog2 = catalog.Where((ModInfo info) => info != null).ToArray();
			ModSelection[] array = selections.ToArray();
			List<string> list = new List<string>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			ModSelection[] array2 = array;
			foreach (ModSelection modSelection in array2)
			{
				if (modSelection == null || !ModCatalog.IsValidId(modSelection.id) || !hashSet.Add(modSelection.Key))
				{
					throw new ArgumentException(ModText.Get("Error_Selection"), "selections");
				}
				if (modSelection.enabled && !list.Contains(modSelection.id))
				{
					list.Add(modSelection.id);
				}
			}
			Dictionary<string, ModSelection[]> dictionary = (from choice in array
				where choice.enabled
				group choice by choice.id).ToDictionary((IGrouping<string, ModSelection> group) => group.Key, (IGrouping<string, ModSelection> group) => group.ToArray(), StringComparer.Ordinal);
			Dictionary<string, int> positions = list.Select((string id, int index) => new { id, index }).ToDictionary(item => item.id, item => item.index, StringComparer.Ordinal);
			Dictionary<string, ModDependency[]> requirements = new Dictionary<string, ModDependency[]>(StringComparer.Ordinal);
			ModDependencyReport modDependencyReport = new ModDependencyReport();
			foreach (KeyValuePair<string, ModSelection[]> item in dictionary.Where((KeyValuePair<string, ModSelection[]> keyValuePair) => keyValuePair.Value.Length > 1))
			{
				modDependencyReport.DuplicateIds.Add(item.Key);
			}
			foreach (string item2 in list)
			{
				if (dictionary[item2].Length != 1)
				{
					continue;
				}
				ModInfo[] array3 = ModIdentity.Matches(dictionary[item2][0], catalog2);
				if (array3.Length == 1 && !array3[0].Missing && string.IsNullOrEmpty(array3[0].Error) && array3[0].Manifest != null)
				{
					try
					{
						ValidateManifest(array3[0].Manifest);
						requirements[item2] = array3[0].Manifest.dependencies ?? Array.Empty<ModDependency>();
					}
					catch (InvalidDataException ex)
					{
						modDependencyReport.Checks.Add(new ModDependencyCheck
						{
							ModId = item2,
							State = ModDependencyState.Unavailable,
							Detail = ex.Message
						});
					}
				}
			}
			Dictionary<string, string[]> graph = list.ToDictionary((string id) => id, (string id) => (!requirements.TryGetValue(id, out var value5)) ? Array.Empty<string>() : value5.Select((ModDependency dep) => dep.id).Where(positions.ContainsKey).Distinct(StringComparer.Ordinal)
				.ToArray(), StringComparer.Ordinal);
			Dictionary<string, int> components = Components(graph);
			modDependencyReport.SuggestedOrder = SuggestOrder(list, graph);
			foreach (KeyValuePair<string, ModDependency[]> pair in requirements)
			{
				ModDependency[] value = pair.Value;
				foreach (ModDependency modDependency in value)
				{
					string text = (string.IsNullOrWhiteSpace(modDependency.name) ? modDependency.id : modDependency.name);
					packages.TryGetValue(modDependency.id, out var value2);
					dictionary.TryGetValue(modDependency.id, out var value3);
					ModInfo[] array4 = ((value3 != null && value3.Length == 1) ? ModIdentity.Matches(value3[0], catalog2) : Array.Empty<ModInfo>());
					ModInfo modInfo = ((value3 != null) ? array4.FirstOrDefault((ModInfo info) => !info.Missing) : value2?.FirstOrDefault((ModInfo info) => !info.Missing));
					if (value3 != null && value3.Length > 1)
					{
						modInfo = value2?.FirstOrDefault((ModInfo info) => !info.Missing);
					}
					if (modInfo != null)
					{
						text = modInfo.Name;
					}
					string text2 = text + " [" + modDependency.id + "]";
					ModDependencyCheck modDependencyCheck = new ModDependencyCheck
					{
						ModId = pair.Key,
						DependencyId = modDependency.id,
						DependencyName = text,
						InstalledVersion = modInfo?.Version,
						RequiredVersion = VersionLabel(modDependency),
						WorkshopUrl = (string.IsNullOrEmpty(modDependency.workshopId) ? null : ("https://steamcommunity.com/sharedfiles/filedetails/?id=" + modDependency.workshopId))
					};
					Version result;
					if (modInfo == null)
					{
						Set(modDependencyCheck, ModDependencyState.Missing, ModText.Get("Dep_Missing", text2, modDependencyCheck.RequiredVersion));
					}
					else if (!positions.ContainsKey(modDependency.id))
					{
						Set(modDependencyCheck, ModDependencyState.Disabled, ModText.Get("Dep_Disabled", text2));
					}
					else if (value3 == null || value3.Length != 1 || array4.Length != 1 || !string.IsNullOrEmpty(modInfo.Error) || !Version.TryParse(modInfo.Version, out result))
					{
						Set(modDependencyCheck, ModDependencyState.Unavailable, ModText.Get("Dep_Unavailable", text2, (value3 != null && value3.Length > 1) ? ModText.Get("Error_DuplicateId", modDependency.id) : (modInfo.Error ?? ModText.Get("Error_PackageVersion"))));
					}
					else if (!MatchesVersion(Normalize(result), modDependency))
					{
						Set(modDependencyCheck, ModDependencyState.VersionMismatch, ModText.Get("Dep_Version", text2, modInfo.Version, modDependencyCheck.RequiredVersion));
					}
					else if (components[pair.Key] == components[modDependency.id])
					{
						string text3 = string.Join(ModText.Get("ListSeparator"), from id in list
							where components[id] == components[pair.Key]
							select (!packages.TryGetValue(id, out var value5)) ? id : (value5[0].Name + " [" + id + "]"));
						Set(modDependencyCheck, ModDependencyState.Cycle, ModText.Get("Dep_Cycle", text3));
					}
					else if (positions[modDependency.id] > positions[pair.Key])
					{
						Set(modDependencyCheck, ModDependencyState.WrongOrder, ModText.Get("Dep_Order", text2));
					}
					else
					{
						Set(modDependencyCheck, ModDependencyState.Ready, ModText.Get("Dep_Ready", text2, modInfo.Version));
					}
					modDependencyReport.Checks.Add(modDependencyCheck);
				}
			}
			Dictionary<string, ModDependencyCheck[]> dictionary2 = modDependencyReport.Checks.Where((ModDependencyCheck check) => check.DependencyId != null).GroupBy((ModDependencyCheck check) => check.DependencyId, StringComparer.Ordinal).ToDictionary((IGrouping<string, ModDependencyCheck> group) => group.Key, (IGrouping<string, ModDependencyCheck> group) => group.ToArray(), StringComparer.Ordinal);
			HashSet<string> hashSet2 = new HashSet<string>(from check in modDependencyReport.Checks
				where check.IsBlocking
				select check.ModId, StringComparer.Ordinal);
			Queue<string> queue = new Queue<string>(hashSet2);
			while (queue.Count > 0)
			{
				string text4 = queue.Dequeue();
				if (!dictionary2.TryGetValue(text4, out var value4))
				{
					continue;
				}
				string detail = modDependencyReport.ForMod(text4).First((ModDependencyCheck check) => check.IsBlocking).Detail;
				ModDependencyCheck[] array5 = value4;
				foreach (ModDependencyCheck modDependencyCheck2 in array5)
				{
					if (modDependencyCheck2.State == ModDependencyState.Ready)
					{
						Set(modDependencyCheck2, ModDependencyState.Blocked, ModText.Get("Dep_Blocked", modDependencyCheck2.DependencyName + " [" + text4 + "]", detail));
						if (hashSet2.Add(modDependencyCheck2.ModId))
						{
							queue.Enqueue(modDependencyCheck2.ModId);
						}
					}
				}
			}
			return modDependencyReport;
		}

		private static bool MatchesVersion(Version installed, ModDependency dependency)
		{
			Version version = ParseBound(dependency.minVersion, dependency.id);
			Version version2 = ParseBound(dependency.maxVersion, dependency.id);
			if (version == null || installed.CompareTo(version) >= 0)
			{
				if (!(version2 == null))
				{
					return installed.CompareTo(version2) <= 0;
				}
				return true;
			}
			return false;
		}

		private static string VersionLabel(ModDependency dependency)
		{
			if (!string.IsNullOrEmpty(dependency.minVersion) && !string.IsNullOrEmpty(dependency.maxVersion))
			{
				return ModText.Get("Range", dependency.minVersion, dependency.maxVersion);
			}
			if (!string.IsNullOrEmpty(dependency.minVersion))
			{
				return ModText.Get("RangeMin", dependency.minVersion);
			}
			if (!string.IsNullOrEmpty(dependency.maxVersion))
			{
				return ModText.Get("RangeMax", dependency.maxVersion);
			}
			return ModText.Get("RangeAny");
		}

		private static void Set(ModDependencyCheck check, ModDependencyState state, string detail)
		{
			check.State = state;
			check.Detail = detail;
		}

		private static Dictionary<string, int> Components(Dictionary<string, string[]> graph)
		{
			Dictionary<string, List<string>> dictionary = graph.Keys.ToDictionary((string id) => id, (string id) => new List<string>(), StringComparer.Ordinal);
			foreach (KeyValuePair<string, string[]> item in graph)
			{
				string[] value = item.Value;
				foreach (string key in value)
				{
					dictionary[key].Add(item.Key);
				}
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			List<string> list = new List<string>();
			foreach (string key3 in graph.Keys)
			{
				if (!hashSet.Add(key3))
				{
					continue;
				}
				Stack<KeyValuePair<string, int>> stack = new Stack<KeyValuePair<string, int>>();
				stack.Push(new KeyValuePair<string, int>(key3, 0));
				while (stack.Count > 0)
				{
					KeyValuePair<string, int> keyValuePair = stack.Pop();
					if (keyValuePair.Value == graph[keyValuePair.Key].Length)
					{
						list.Add(keyValuePair.Key);
						continue;
					}
					stack.Push(new KeyValuePair<string, int>(keyValuePair.Key, keyValuePair.Value + 1));
					string text = graph[keyValuePair.Key][keyValuePair.Value];
					if (hashSet.Add(text))
					{
						stack.Push(new KeyValuePair<string, int>(text, 0));
					}
				}
			}
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.Ordinal);
			int num2 = 0;
			for (int num3 = list.Count - 1; num3 >= 0; num3--)
			{
				if (!dictionary2.ContainsKey(list[num3]))
				{
					Stack<string> stack2 = new Stack<string>();
					stack2.Push(list[num3]);
					dictionary2.Add(list[num3], num2);
					while (stack2.Count > 0)
					{
						string key2 = stack2.Pop();
						foreach (string item2 in dictionary[key2])
						{
							if (!dictionary2.ContainsKey(item2))
							{
								dictionary2.Add(item2, num2);
								stack2.Push(item2);
							}
						}
					}
					num2++;
				}
			}
			return dictionary2;
		}

		private static IReadOnlyList<string> SuggestOrder(List<string> enabled, Dictionary<string, string[]> graph)
		{
			Dictionary<string, int> positions = enabled.Select((string id, int index) => new { id, index }).ToDictionary(item => item.id, item => item.index, StringComparer.Ordinal);
			Dictionary<string, int> pending = enabled.ToDictionary((string id) => id, (string id) => graph[id].Length, StringComparer.Ordinal);
			Dictionary<string, List<string>> dictionary = enabled.ToDictionary((string id) => id, (string id) => new List<string>(), StringComparer.Ordinal);
			foreach (KeyValuePair<string, string[]> item in graph)
			{
				string[] value = item.Value;
				foreach (string key in value)
				{
					dictionary[key].Add(item.Key);
				}
			}
			SortedSet<int> sortedSet = new SortedSet<int>(from id in enabled
				where pending[id] == 0
				select positions[id]);
			List<string> list = new List<string>();
			while (sortedSet.Count > 0)
			{
				int min = sortedSet.Min;
				sortedSet.Remove(min);
				string text = enabled[min];
				list.Add(text);
				foreach (string item2 in dictionary[text])
				{
					if (--pending[item2] == 0)
					{
						sortedSet.Add(positions[item2]);
					}
				}
			}
			if (list.Count != enabled.Count)
			{
				return Array.Empty<string>();
			}
			return list;
		}
	}
}
