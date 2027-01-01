namespace WorstClassEver.Modding
{
	public sealed class ModListStatus
	{
		public ModStatusKind Kind { get; internal set; }

		public ModStatusSeverity Severity { get; internal set; }

		public string TextKey { get; internal set; }

		public string Text { get; internal set; }

		public string Tooltip { get; internal set; }

		public string Details { get; internal set; }
	}
}
