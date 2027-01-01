using System;

namespace WorstClassEver.Modding
{
	[Serializable]
	public sealed class ModDependency
	{
		public string id;

		public string name;

		public string minVersion;

		public string maxVersion;

		public string workshopId;
	}
}
