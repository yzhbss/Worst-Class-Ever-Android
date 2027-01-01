using System;
using System.Collections.Generic;

namespace WorstClassEver.Modding
{
	[Serializable]
	public sealed class ModConfiguration
	{
		public int version = 2;

		public bool sourceChoiceRequired;

		public List<ModSelection> mods = new List<ModSelection>();
	}
}
