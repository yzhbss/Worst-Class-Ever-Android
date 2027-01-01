using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace WorstClassEver.Modding
{
	public sealed class ModConflictReport
	{
		public readonly List<ModConflictNotice> Notices = new List<ModConflictNotice>();

		public IEnumerable<ModConflictNotice> ForMod(string id)
		{
			return Notices.Where((ModConflictNotice notice) => notice.Parties.Any((ModConflictParty party) => party.ModId == id));
		}

		public int ConflictCount(string id)
		{
			return ForMod(id).Count((ModConflictNotice notice) => notice.Kind != ModConflictKind.ScanInformation);
		}

		public bool HasDeclaredConflict(string id)
		{
			return ForMod(id).Any((ModConflictNotice notice) => notice.Kind == ModConflictKind.Declared);
		}

		public bool HighRisk(string id)
		{
			return ForMod(id).Any((ModConflictNotice notice) => notice.HighRisk && notice.Kind != ModConflictKind.ScanInformation);
		}

		public IEnumerable<ModConflictNotice> ForPackage(ModInfo info)
		{
			return Notices.Where((ModConflictNotice notice) => notice.Parties.Any((ModConflictParty party) => party.ModId == info.Id && (string.IsNullOrEmpty(party.PackageKey) || party.PackageKey == info.PackageKey)));
		}

		public string Summarize(ModInfo info)
		{
			return Summarize(info.Id, ForPackage(info));
		}

		public string Summarize(string id)
		{
			return Summarize(id, ForMod(id));
		}

		private string Summarize(string id, IEnumerable<ModConflictNotice> source)
		{
			ModConflictNotice[] array = source.Where((ModConflictNotice notice) => notice.Kind != ModConflictKind.ScanInformation).ToArray();
			if (array.Length == 0)
			{
				return string.Empty;
			}
			ModConflictNotice[] array2 = array.Where((ModConflictNotice notice) => notice.Kind == ModConflictKind.Declared).ToArray();
			if (array2.Length != 0)
			{
				return ModText.Get("Conflict_Declared", Peers(array2, id));
			}
			ModConflictNotice[] array3 = array.Where((ModConflictNotice notice) => notice.Kind == ModConflictKind.JsonOverride).ToArray();
			if (array3.Length != 0)
			{
				if (array3.Select((ModConflictNotice notice) => notice.WinnerId).Distinct(StringComparer.Ordinal).Count() > 1)
				{
					return ModText.Get("Conflict_JsonMultiple", Peers(array3, id));
				}
				ModConflictNotice first = array3[0];
				ModConflictParty modConflictParty = first.Parties.FirstOrDefault((ModConflictParty party) => party.ModId == first.WinnerId);
				return ModText.Get("Conflict_Json", Peers(array3, id), ModText.Get("QuotedName", ShortName(modConflictParty?.Name ?? first.WinnerId)));
			}
			ModConflictNotice[] array4 = array.Where((ModConflictNotice notice) => notice.Kind == ModConflictKind.RuntimePatch).ToArray();
			string suffix = "Conflict_PatchRuntime";
			if (array4.Length == 0)
			{
				array4 = array.Where((ModConflictNotice notice) => notice.Kind == ModConflictKind.StaticPatch).ToArray();
				suffix = "Conflict_PatchNext";
			}
			if (array4.Length == 0)
			{
				return string.Empty;
			}
			return ModText.Get(suffix, Peers(array4, id));
		}

		private static string Peers(IEnumerable<ModConflictNotice> notices, string id)
		{
			string[] array = (from party in notices.SelectMany((ModConflictNotice notice) => notice.Parties)
				where party.ModId != id
				select ShortName((party.ModId == null) ? ModText.Get("ExternalPatchName") : (party.Name ?? party.ModId))).Distinct(StringComparer.Ordinal).ToArray();
			string text = string.Join(ModText.Get("ListSeparator"), from name in array.Take(2)
				select ModText.Get("QuotedName", name));
			if (array.Length <= 2)
			{
				return text;
			}
			return ModText.Get("MorePeers", text, array.Length);
		}

		private static string ShortName(string name)
		{
			if (!string.IsNullOrEmpty(name))
			{
				if (name.Length > 28)
				{
					return name.Substring(0, 27) + "…";
				}
				return name;
			}
			return ModText.Get("UnknownName");
		}

		public string Format(ModInfo info)
		{
			return Format(ForPackage(info));
		}

		public string Format(string id)
		{
			return Format(ForMod(id));
		}

		private string Format(IEnumerable<ModConflictNotice> source)
		{
			ModConflictNotice[] array = source.OrderBy((ModConflictNotice modConflictNotice) => modConflictNotice.Kind).ToArray();
			StringBuilder stringBuilder = new StringBuilder();
			foreach (ModConflictNotice notice in array)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.AppendLine().AppendLine();
				}
				stringBuilder.AppendLine(notice.Kind switch
				{
					ModConflictKind.JsonOverride => ModText.Get("ScopeNext") + " · " + ModText.Get("Status_Override"), 
					ModConflictKind.Declared => ModText.Get("ScopeNext") + " · " + ModText.Get("Status_Conflict"), 
					ModConflictKind.StaticPatch => ModText.Get("ScopeNext") + " · " + ModText.Get("Status_PatchOverlap"), 
					ModConflictKind.RuntimePatch => ModText.Get("ScopeCurrent") + " · " + ModText.Get("Status_PatchOverlap"), 
					_ => ModText.Get("DetailScan"), 
				}).AppendLine(notice.Subject);
				if (notice.Kind != ModConflictKind.ScanInformation)
				{
					stringBuilder.AppendLine(ModText.Get("DetailInvolved", string.Join(ModText.Get("ListSeparator"), notice.Parties.Select((ModConflictParty party) => party.Display))));
				}
				if (notice.Kind == ModConflictKind.JsonOverride)
				{
					ModConflictParty modConflictParty = notice.Parties.FirstOrDefault((ModConflictParty party) => party.ModId == notice.WinnerId);
					stringBuilder.AppendLine(ModText.Get("DetailWinner", modConflictParty?.Display ?? notice.WinnerId));
					stringBuilder.Append(ModText.Get("DetailOrder"));
				}
				else if (notice.Kind == ModConflictKind.Declared)
				{
					stringBuilder.Append(ModText.Get("DetailDeclared"));
				}
				else if (notice.Kind == ModConflictKind.StaticPatch || notice.Kind == ModConflictKind.RuntimePatch)
				{
					foreach (ModConflictParty party in notice.Parties)
					{
						if (party.Patches.Count > 0)
						{
							stringBuilder.AppendLine(party.Name + "：" + string.Join("；", party.Patches));
						}
					}
					if (notice.HighRisk)
					{
						stringBuilder.AppendLine(ModText.Get("DetailRisk"));
					}
					stringBuilder.Append(ModText.Get("DetailPatchOrder"));
				}
				if (!string.IsNullOrEmpty(notice.Note))
				{
					stringBuilder.AppendLine().Append(notice.Note);
				}
			}
			return stringBuilder.ToString().TrimEnd();
		}
	}
}
