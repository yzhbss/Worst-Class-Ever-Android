namespace WorstClassEver.Modding
{
	public sealed class ModInfo
	{
		public ModManifest Manifest;

		public string DirectoryPath;

		public string Source;

		public ulong WorkshopId;

		public uint WorkshopInstallTime;

		public string Error;

		public ModIssueKind Issue;

		public string StoredPackageKey;

		public bool Missing;

		public int JsonOverrideCount;

		public bool Loaded;

		public string RunningVersion;

		public bool PackageUpdatePending;

		public string LoadError;

		public ModIssueKind LoadIssue;

		public bool PartialDataMounted;

		public string PackageKey
		{
			get
			{
				if (string.IsNullOrEmpty(StoredPackageKey))
				{
					if (WorkshopId == 0L)
					{
						if (!string.IsNullOrEmpty(DirectoryPath))
						{
							return "local:" + Id + ":" + ModIdentity.LocalFolderKey(DirectoryPath);
						}
						return Id;
					}
					return "workshop:" + WorkshopId;
				}
				return StoredPackageKey;
			}
		}

		public bool HasCode => !string.IsNullOrWhiteSpace(Manifest?.assembly);

		public string Id => Manifest?.id ?? string.Empty;

		public string Name => ModText.Data(Manifest?.nameKey, string.IsNullOrWhiteSpace(Manifest?.name) ? Id : Manifest.name);

		public string Description => ModText.Data(Manifest?.descriptionKey, Manifest?.description ?? string.Empty);

		public string Version => Manifest?.version ?? string.Empty;
	}
}
