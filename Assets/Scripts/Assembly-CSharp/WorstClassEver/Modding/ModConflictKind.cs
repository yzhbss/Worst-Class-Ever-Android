namespace WorstClassEver.Modding
{
	public enum ModConflictKind
	{
		JsonOverride = 0,
		Declared = 1,
		StaticPatch = 2,
		RuntimePatch = 3,
		ScanInformation = 4
	}
}
