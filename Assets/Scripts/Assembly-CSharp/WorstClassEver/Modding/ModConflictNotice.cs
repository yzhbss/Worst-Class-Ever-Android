using System.Collections.Generic;

namespace WorstClassEver.Modding
{
	public sealed class ModConflictNotice
	{
		public ModConflictKind Kind;

		public string Subject;

		public string WinnerId;

		public bool HighRisk;

		public string Note;

		public readonly List<ModConflictParty> Parties = new List<ModConflictParty>();
	}
}
