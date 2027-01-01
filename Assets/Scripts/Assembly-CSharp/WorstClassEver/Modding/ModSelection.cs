using System;

namespace WorstClassEver.Modding
{
	[Serializable]
	public sealed class ModSelection
	{
		public string id;

		public bool enabled;

		public string packageKey;

		public bool missing;

		public string name;

		public string author;

		public string version;

		public string supportedGameVersion;

		public string description;

		public string nameKey;

		public string descriptionKey;

		public string source;

		public ulong workshopId;

		public string assembly;

		public string entryType;

		public string Key
		{
			get
			{
				if (string.IsNullOrEmpty(packageKey))
				{
					if (workshopId == 0L)
					{
						return id;
					}
					return "workshop:" + workshopId;
				}
				return packageKey;
			}
		}

		public ModSelection()
		{
		}

		public ModSelection(string id, bool enabled)
		{
			this.id = id;
			this.enabled = enabled;
		}

		public ModSelection Copy()
		{
			return (ModSelection)MemberwiseClone();
		}
	}
}
