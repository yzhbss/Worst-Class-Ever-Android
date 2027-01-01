using System;
using System.Collections.Generic;
using System.Linq;

namespace WorstClassEver.Modding
{
	public static class ModStatusResolver
	{
		public static ModListStatus Resolve(ModInfo info, bool selected, ModDependencyReport dependencies = null, ModConflictReport conflicts = null, bool safeMode = false)
		{
			if (info == null)
			{
				throw new ArgumentNullException("info");
			}
			ModDependencyCheck[] array = ((selected && dependencies != null) ? (from check in dependencies.ForMod(info.Id)
				where check.IsBlocking
				select check).ToArray() : Array.Empty<ModDependencyCheck>());
			ModConflictNotice[] array2 = conflicts?.ForPackage(info).Where((ModConflictNotice notice) => notice.Kind != ModConflictKind.ScanInformation).ToArray() ?? Array.Empty<ModConflictNotice>();
			ModListStatus modListStatus = new ModListStatus();
			if (info.Missing)
			{
				Set(modListStatus, ModStatusKind.Missing, ModStatusSeverity.Error, "Status_Missing", ModText.Get("Hint_Missing"));
			}
			else if (selected && dependencies != null && dependencies.DuplicateIds.Contains(info.Id))
			{
				Set(modListStatus, ModStatusKind.DuplicateId, ModStatusSeverity.Error, "Status_DuplicateId", ModText.Get("Hint_DuplicateId", info.Id));
			}
			else if (info.Issue == ModIssueKind.Waiting || info.Issue == ModIssueKind.Downloading || info.Issue == ModIssueKind.Updating || info.Issue == ModIssueKind.UnknownSubscription)
			{
				string text = ((info.Issue == ModIssueKind.Downloading) ? "Downloading" : ((info.Issue == ModIssueKind.Updating) ? "Updating" : ((info.Issue == ModIssueKind.UnknownSubscription) ? "SubscriptionUnknown" : "Waiting")));
				ModStatusKind kind = ((info.Issue == ModIssueKind.Downloading) ? ModStatusKind.Downloading : ((info.Issue == ModIssueKind.Updating) ? ModStatusKind.Updating : ((info.Issue == ModIssueKind.UnknownSubscription) ? ModStatusKind.SubscriptionUnknown : ModStatusKind.Waiting)));
				Set(modListStatus, kind, ModStatusSeverity.Normal, "Status_" + text, ModText.Get("Hint_" + text));
			}
			else if (!string.IsNullOrEmpty(info.Error))
			{
				if (info.Issue == ModIssueKind.Files)
				{
					Set(modListStatus, ModStatusKind.FileError, ModStatusSeverity.Error, "Status_FileError", ModText.Get("Hint_FileError"));
				}
				else if (info.Issue == ModIssueKind.ApiVersion)
				{
					Set(modListStatus, ModStatusKind.VersionIncompatible, ModStatusSeverity.Error, "Status_VersionIncompatible", ModText.Get("Hint_ApiVersion", info.Manifest?.apiVersion ?? 0));
				}
				else if (info.Issue == ModIssueKind.AssemblyConflict)
				{
					Set(modListStatus, ModStatusKind.LoadingConflict, ModStatusSeverity.Error, "Status_LoadingConflict", ModText.Get("Hint_LoadingConflict"));
				}
				else
				{
					Set(modListStatus, ModStatusKind.NeedsCheck, ModStatusSeverity.Error, "Status_NeedsCheck", ModText.Get("Hint_FileError"));
				}
			}
			else if (array.Length != 0)
			{
				Set(modListStatus, ModStatusKind.DependencyError, ModStatusSeverity.Error, "Status_DepProblem", DependencyHint(array));
			}
			else if (selected && info.PackageUpdatePending && !safeMode)
			{
				string text2 = ModText.Get("Status_Pending") + " · v" + info.Version;
				if (!string.IsNullOrEmpty(info.RunningVersion))
				{
					text2 = ModText.Get(info.Loaded ? "Status_Loaded" : "Hint_PartialData") + " · v" + info.RunningVersion + "\n" + text2;
				}
				Set(modListStatus, ModStatusKind.PendingRestart, ModStatusSeverity.Warning, "Status_Pending", text2);
			}
			else if (!string.IsNullOrEmpty(info.LoadError))
			{
				Set(modListStatus, (info.LoadIssue == ModIssueKind.AssemblyConflict) ? ModStatusKind.LoadingConflict : ModStatusKind.LoadFailed, ModStatusSeverity.Error, (info.LoadIssue == ModIssueKind.AssemblyConflict) ? "Status_LoadingConflict" : "Status_LoadFailed", ModText.Get((info.LoadIssue == ModIssueKind.AssemblyConflict) ? "Status_LoadingConflict" : "Status_LoadFailed") + "\n" + ModText.Get(info.PartialDataMounted ? "Hint_PartialData" : "Error_PartialEntry"));
			}
			else if (array2.Length != 0 && (selected || info.Loaded))
			{
				Set(modListStatus, array2.Any((ModConflictNotice notice) => notice.Kind == ModConflictKind.Declared) ? ModStatusKind.DeclaredConflict : (array2.Any((ModConflictNotice notice) => notice.Kind == ModConflictKind.JsonOverride) ? ModStatusKind.Override : ModStatusKind.PatchOverlap), ModStatusSeverity.Warning, "Status_Compatibility", conflicts.Summarize(info));
			}
			else if (safeMode)
			{
				Set(modListStatus, ModStatusKind.SafeMode, ModStatusSeverity.Normal, "Status_SafeMode", ModText.Get("Hint_SafeMode"));
			}
			else if (info.Loaded)
			{
				Set(modListStatus, ModStatusKind.Loaded, ModStatusSeverity.Normal, "Status_Loaded", ModText.Get(selected ? "Hint_Loaded" : "Hint_LoadedDisable"));
			}
			else if (selected)
			{
				Set(modListStatus, ModStatusKind.PendingRestart, ModStatusSeverity.Normal, "Status_Pending", ModText.Get("Hint_Pending"));
			}
			else
			{
				Set(modListStatus, ModStatusKind.Disabled, ModStatusSeverity.Normal, "Status_Disabled", ModText.Get("Hint_Disabled"));
			}
			List<string> list = new List<string>
			{
				modListStatus.Tooltip,
				ModText.Get(info.Loaded ? "Hint_Loaded" : "Hint_Disabled")
			};
			if (!string.IsNullOrEmpty(info.Error))
			{
				list.Add(info.Error);
			}
			if (!string.IsNullOrEmpty(info.LoadError))
			{
				list.Add(info.LoadError);
			}
			if (selected && dependencies != null)
			{
				list.Add(dependencies.Format(info.Id));
			}
			if (array2.Length != 0)
			{
				list.Add(conflicts.Format(info));
			}
			modListStatus.Details = string.Join("\n\n", list.Where((string value) => !string.IsNullOrEmpty(value)).Distinct());
			return modListStatus;
		}

		private static string DependencyHint(ModDependencyCheck[] blocked)
		{
			ModDependencyCheck modDependencyCheck = blocked.FirstOrDefault((ModDependencyCheck item) => item.State == ModDependencyState.Missing) ?? blocked[0];
			return modDependencyCheck.State switch
			{
				ModDependencyState.Missing => ModText.Get("Hint_DepMissing", modDependencyCheck.DependencyName), 
				ModDependencyState.Disabled => ModText.Get("Hint_DepDisabled", modDependencyCheck.DependencyName), 
				ModDependencyState.VersionMismatch => ModText.Get("Hint_DepVersion", modDependencyCheck.DependencyName, modDependencyCheck.InstalledVersion, modDependencyCheck.RequiredVersion), 
				ModDependencyState.WrongOrder => ModText.Get("Hint_DepOrder", modDependencyCheck.DependencyName), 
				ModDependencyState.Cycle => ModText.Get("Hint_DepCycle", modDependencyCheck.DependencyName), 
				_ => ModText.Get("Hint_DepUnavailable", modDependencyCheck.DependencyName), 
			};
		}

		private static void Set(ModListStatus status, ModStatusKind kind, ModStatusSeverity severity, string key, string tooltip)
		{
			status.Kind = kind;
			status.Severity = severity;
			status.TextKey = ModText.Key(key);
			status.Text = ModText.Get(key);
			status.Tooltip = tooltip;
		}
	}
}
