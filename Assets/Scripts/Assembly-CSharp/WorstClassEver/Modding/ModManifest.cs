using System;

namespace WorstClassEver.Modding
{
	[Serializable]
	public sealed class ModManifest
	{
		public string id;

		public string name;

		public string nameKey;

		public string descriptionKey;

		public string author;

		public string version;

		public string supportedGameVersion;

		public string description;

		public int apiVersion = 1;

		public string assembly;

		public string entryType;

		public string[] tags;

		public bool affectsNetworkMessages;

		public string[] conflictsWith;

		public ModDependency[] dependencies;
	}
}
