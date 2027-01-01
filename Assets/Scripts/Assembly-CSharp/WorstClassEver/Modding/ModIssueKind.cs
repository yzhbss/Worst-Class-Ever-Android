namespace WorstClassEver.Modding
{
	public enum ModIssueKind
	{
		None = 0,
		Files = 1,
		ApiVersion = 2,
		AssemblyConflict = 3,
		Waiting = 4,
		Downloading = 5,
		Updating = 6,
		UnknownSubscription = 7,
		NeedsSelection = 8
	}
}
