namespace WorstClassEver.Modding
{
	public enum ModStatusKind
	{
		Loaded = 0,
		PendingRestart = 1,
		Disabled = 2,
		SafeMode = 3,
		Missing = 4,
		PackageError = 5,
		MissingDependency = 6,
		DependencyError = 7,
		LoadFailed = 8,
		DeclaredConflict = 9,
		Override = 10,
		PatchOverlap = 11,
		DuplicateId = 12,
		FileError = 13,
		VersionIncompatible = 14,
		LoadingConflict = 15,
		Waiting = 16,
		Downloading = 17,
		Updating = 18,
		SubscriptionUnknown = 19,
		NeedsCheck = 20
	}
}
