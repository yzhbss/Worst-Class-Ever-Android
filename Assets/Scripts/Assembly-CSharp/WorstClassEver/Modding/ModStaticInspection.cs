using System;
using System.Collections.Generic;

namespace WorstClassEver.Modding
{
	public sealed class ModStaticInspection
	{
		public string Id;

		public string Name;

		public string PackageKey;

		public ModJsonOverrides.JsonPatchField[] JsonPatchFields = Array.Empty<ModJsonOverrides.JsonPatchField>();

		public string[] DeclaredConflicts = Array.Empty<string>();

		public readonly List<ModPatchTarget> Targets = new List<ModPatchTarget>();

		public readonly List<string> Notes = new List<string>();
	}
}
