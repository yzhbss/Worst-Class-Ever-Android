using System.Collections.Generic;

namespace WorstClassEver.Modding
{
	public sealed class ModConflictParty
	{
		public string ModId;

		public string Name;

		public string PackageKey;

		public string Owner;

		public readonly List<string> Patches = new List<string>();

		public string Key => ModId ?? ("external:" + Owner);

		public string Display
		{
			get
			{
				if (!string.IsNullOrEmpty(ModId))
				{
					return Name + " [" + ModId + "]";
				}
				return ModText.Get("ExternalPatch", Owner);
			}
		}
	}
}
