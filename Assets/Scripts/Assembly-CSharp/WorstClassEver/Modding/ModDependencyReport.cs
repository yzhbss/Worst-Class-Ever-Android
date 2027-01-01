using System;
using System.Collections.Generic;
using System.Linq;

namespace WorstClassEver.Modding
{
	public sealed class ModDependencyReport
	{
		public readonly List<ModDependencyCheck> Checks = new List<ModDependencyCheck>();

		public readonly HashSet<string> DuplicateIds = new HashSet<string>(StringComparer.Ordinal);

		public IReadOnlyList<string> SuggestedOrder { get; internal set; } = Array.Empty<string>();

		public bool HasErrors
		{
			get
			{
				if (DuplicateIds.Count <= 0)
				{
					return Checks.Any((ModDependencyCheck check) => check.IsBlocking);
				}
				return true;
			}
		}

		public IEnumerable<ModDependencyCheck> ForMod(string id)
		{
			return Checks.Where((ModDependencyCheck check) => check.ModId == id);
		}

		public bool HasBlocking(string id)
		{
			return ForMod(id).Any((ModDependencyCheck check) => check.IsBlocking);
		}

		public string Format(string id, bool blockingOnly = false)
		{
			return string.Join("\n", from check in ForMod(id)
				where !blockingOnly || check.IsBlocking
				select check.Detail);
		}
	}
}
