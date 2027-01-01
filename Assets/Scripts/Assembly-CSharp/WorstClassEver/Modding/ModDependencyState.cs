namespace WorstClassEver.Modding
{
	public enum ModDependencyState
	{
		Ready = 0,
		Missing = 1,
		Disabled = 2,
		Unavailable = 3,
		VersionMismatch = 4,
		WrongOrder = 5,
		Cycle = 6,
		Blocked = 7
	}
}
