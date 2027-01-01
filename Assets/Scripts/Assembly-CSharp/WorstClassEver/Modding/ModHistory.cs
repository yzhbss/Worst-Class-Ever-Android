using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WorstClassEver.Modding
{
	public static class ModHistory
	{
		public static bool Reconcile(ModConfiguration config, IEnumerable<ModInfo> discovered)
		{
			bool flag = config.version != 2;
			config.version = 2;
			ModInfo[] array = discovered.Where((ModInfo info) => !info.Missing).ToArray();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			ModSelection[] array2 = config.mods.ToArray();
			foreach (ModSelection modSelection in array2)
			{
				ModInfo[] array3 = ModIdentity.Matches(modSelection, array);
				if (array3.Length == 1)
				{
					ModInfo modInfo = array3[0];
					hashSet.Add(modInfo.PackageKey);
					if (modSelection.missing)
					{
						modSelection.missing = false;
						flag = true;
					}
					flag |= Capture(modSelection, modInfo);
					continue;
				}
				if (array3.Length > 1)
				{
					config.mods.Remove(modSelection);
					config.sourceChoiceRequired = true;
					flag = true;
					continue;
				}
				if (modSelection.enabled)
				{
					modSelection.enabled = false;
					flag = true;
				}
				if (!modSelection.missing)
				{
					modSelection.missing = true;
					flag = true;
				}
			}
			HashSet<string> hashSet2 = new HashSet<string>(config.mods.Select((ModSelection record) => record.Key), StringComparer.Ordinal);
			foreach (ModInfo item in array.Where((ModInfo info) => !info.Missing))
			{
				if (hashSet2.Add(item.PackageKey) && !hashSet.Contains(item.PackageKey))
				{
					ModSelection modSelection2 = ModIdentity.Selection(item);
					Capture(modSelection2, item);
					config.mods.Add(modSelection2);
					flag = true;
				}
			}
			return flag;
		}

		private static bool Capture(ModSelection record, ModInfo info)
		{
			bool flag = false;
			if (record.id != info.Id)
			{
				record.id = info.Id;
				record.enabled = false;
				flag = true;
			}
			flag |= Set(ref record.packageKey, info.PackageKey);
			if (!string.IsNullOrWhiteSpace(info.Manifest?.name))
			{
				flag |= Set(ref record.name, info.Manifest.name);
			}
			if (info.Manifest?.author != null)
			{
				flag |= Set(ref record.author, info.Manifest.author);
			}
			if (info.Manifest?.version != null)
			{
				flag |= Set(ref record.version, info.Manifest.version);
			}
			flag |= Set(ref record.supportedGameVersion, info.Manifest?.supportedGameVersion);
			if (info.Manifest?.description != null)
			{
				flag |= Set(ref record.description, info.Manifest.description);
			}
			flag |= Set(ref record.nameKey, info.Manifest?.nameKey);
			flag |= Set(ref record.descriptionKey, info.Manifest?.descriptionKey);
			flag |= Set(ref record.source, info.Source);
			flag |= Set(ref record.assembly, info.Manifest?.assembly);
			flag |= Set(ref record.entryType, info.Manifest?.entryType);
			if (record.workshopId != info.WorkshopId)
			{
				record.workshopId = info.WorkshopId;
				flag = true;
			}
			return flag;
		}

		private static bool Set(ref string target, string value)
		{
			value = value ?? string.Empty;
			if (string.Equals(target ?? string.Empty, value, StringComparison.Ordinal))
			{
				return false;
			}
			target = value;
			return true;
		}

		public static List<ModInfo> WithMissingRecords(IEnumerable<ModInfo> discovered, ModConfiguration config)
		{
			List<ModInfo> list = discovered.ToList();
			HashSet<string> hashSet = new HashSet<string>(list.Select((ModInfo info) => info.PackageKey), StringComparer.Ordinal);
			foreach (ModSelection mod in config.mods)
			{
				if (!hashSet.Contains(mod.Key))
				{
					list.Add(UnavailableRecord(mod, missing: true, ModText.Get("Hint_Missing")));
				}
			}
			return list;
		}

		public static ModInfo UnavailableRecord(ModSelection record, bool missing, string reason, ModIssueKind issue = ModIssueKind.None)
		{
			return new ModInfo
			{
				Manifest = new ModManifest
				{
					id = record.id,
					name = (string.IsNullOrWhiteSpace(record.name) ? record.id : record.name),
					author = record.author,
					version = record.version,
					supportedGameVersion = record.supportedGameVersion,
					description = record.description,
					nameKey = record.nameKey,
					descriptionKey = record.descriptionKey,
					assembly = record.assembly,
					entryType = record.entryType
				},
				StoredPackageKey = record.Key,
				Source = (string.IsNullOrEmpty(record.source) ? "历史记录" : record.source),
				WorkshopId = record.workshopId,
				Missing = missing,
				Error = reason,
				Issue = ((issue == ModIssueKind.None && !missing) ? ModIssueKind.Waiting : issue)
			};
		}

		public static ModConfiguration ApplySelection(IEnumerable<ModSelection> requested, ModConfiguration known, IEnumerable<ModInfo> catalog)
		{
			ModInfo[] array = catalog.ToArray();
			ModConfiguration modConfiguration = new ModConfiguration
			{
				sourceChoiceRequired = known.sourceChoiceRequired
			};
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (ModSelection selection in requested)
			{
				ModInfo[] array2 = ModIdentity.Matches(selection, array);
				string key = ((array2.Length == 1) ? array2[0].PackageKey : selection.Key);
				if (!hashSet.Add(key))
				{
					throw new InvalidDataException(ModText.Get("Error_Selection"));
				}
				ModSelection modSelection = (known.mods.FirstOrDefault((ModSelection record) => record.Key == key) ?? known.mods.FirstOrDefault((ModSelection record) => record.id == selection.id && string.IsNullOrEmpty(record.packageKey)))?.Copy() ?? selection.Copy();
				modSelection.enabled = selection.enabled;
				if (array2.Length == 1)
				{
					Capture(modSelection, array2[0]);
				}
				modConfiguration.mods.Add(modSelection);
			}
			foreach (ModSelection mod in known.mods)
			{
				ModInfo[] array3 = ModIdentity.Matches(mod, array);
				string item = ((array3.Length == 1) ? array3[0].PackageKey : mod.Key);
				if (hashSet.Add(item))
				{
					ModSelection modSelection2 = mod.Copy();
					if (array3.Length == 1)
					{
						Capture(modSelection2, array3[0]);
					}
					modConfiguration.mods.Add(modSelection2);
				}
			}
			Reconcile(modConfiguration, array);
			return modConfiguration;
		}

		public static ModConfiguration WithoutMissingRecord(ModConfiguration config, IEnumerable<ModInfo> catalog, string key)
		{
			ModSelection record = config.mods.FirstOrDefault((ModSelection item) => item.Key == key);
			if (record == null)
			{
				ModSelection[] array = config.mods.Where((ModSelection item) => item.id == key).ToArray();
				if (array.Length == 1)
				{
					record = array[0];
				}
			}
			ModInfo[] array2 = ((record == null) ? Array.Empty<ModInfo>() : ModIdentity.Matches(record, catalog));
			if (record == null || array2.Length == 0)
			{
				throw new InvalidOperationException(ModText.Get("Error_RecordChanged"));
			}
			if (array2.Any((ModInfo info) => !info.Missing))
			{
				throw new InvalidOperationException(ModText.Get("Error_Reinstalled"));
			}
			return new ModConfiguration
			{
				sourceChoiceRequired = config.sourceChoiceRequired,
				mods = (from item in config.mods
					where item.Key != record.Key
					select item.Copy()).ToList()
			};
		}
	}
}
