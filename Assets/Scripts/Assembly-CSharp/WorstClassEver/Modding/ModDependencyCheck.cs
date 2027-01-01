namespace WorstClassEver.Modding
{
	public sealed class ModDependencyCheck
	{
		public string ModId;

		public string DependencyId;

		public string DependencyName;

		public string InstalledVersion;

		public string RequiredVersion;

		public string WorkshopUrl;

		public ModDependencyState State;

		public string Detail;

		public bool IsBlocking => State != ModDependencyState.Ready;
	}
}
