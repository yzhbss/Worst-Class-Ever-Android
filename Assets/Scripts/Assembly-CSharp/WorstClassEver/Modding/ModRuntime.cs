using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Cysharp.Threading.Tasks;
using HarmonyLib;
using UnityEngine;
using WorstClassEver.ModAPI;

namespace WorstClassEver.Modding
{
	public static class ModRuntime
	{
		private sealed class AssemblyFile
		{
			public AssemblyName Identity;

			public string Path;

			public string Hash;

			public readonly List<ModInfo> Owners = new List<ModInfo>();
		}

		private sealed class LoadResult
		{
			public string ModId;

			public string Version;

			public uint WorkshopInstallTime;

			public bool Loaded;

			public string Error;

			public ModIssueKind Issue;

			public bool PartialDataMounted;
		}

		private static List<ModInfo> catalog = new List<ModInfo>();

		private static ModConfiguration configuration = new ModConfiguration();

		private static readonly Dictionary<string, LoadResult> results = new Dictionary<string, LoadResult>(StringComparer.Ordinal);

		private static readonly List<IMod> instances = new List<IMod>();

		private static readonly HashSet<string> runtimeAssemblyMods = new HashSet<string>(StringComparer.Ordinal);

		private static readonly HashSet<string> hostAssemblies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

		private static Dictionary<string, AssemblyFile> assemblyIndex = new Dictionary<string, AssemblyFile>(StringComparer.OrdinalIgnoreCase);

		private static bool initialized;

		private static bool prepared;

		private static bool historyDirty;

		private static bool historySaveFailed;

		private static bool catalogFresh;

		private static bool configurationLoaded;

		private static bool sourceChoiceRequired;

		private static string localDiscoveryError;

		private static List<ModInfo> startupSelection = new List<ModInfo>();

		private static ModSelection[] startupNoticeChoices = Array.Empty<ModSelection>();

		private static List<ModInfo> startupNoticeCatalog = new List<ModInfo>();

		private static readonly List<ModInfo> startupDiscoveryFailures = new List<ModInfo>();

		private static readonly Dictionary<string, ModInfo> startupPackages = new Dictionary<string, ModInfo>(StringComparer.Ordinal);

		private static readonly Dictionary<string, string> startupDependencyErrors = new Dictionary<string, string>(StringComparer.Ordinal);

		private static ModJsonOverrides jsonOverrides = new ModJsonOverrides();

		public static string ModsDirectory => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Mods"));

		public static string StateDirectory => Path.Combine(Application.persistentDataPath, "Mods");

		private static string sharedModDirectoryCache;
		private static bool sharedModDirectoryChecked;

		/// <summary>Android 移植：转换器导入导出与游戏内识别共用的统一目录（探测结果缓存，避免定时扫描时的重复 IO）。</summary>
		public static string SharedModDirectory
		{
			get
			{
				if (sharedModDirectoryChecked) return sharedModDirectoryCache;
				sharedModDirectoryChecked = true;
				sharedModDirectoryCache = ProbeSharedModDirectory();
				return sharedModDirectoryCache;
			}
		}

		/// <summary>授权「所有文件访问」返回后调用，清空缓存以重新探测 Download/WorstClassEvermod 是否可写。</summary>
		public static void ResetSharedModDirectoryCache()
		{
			sharedModDirectoryChecked = false;
			sharedModDirectoryCache = null;
		}

		private static string ProbeSharedModDirectory()
		{
			if (Application.platform != RuntimePlatform.Android) return null;
			string[] roots = {
				"/sdcard/Download/WorstClassEvermod",
				"/storage/emulated/0/Download/WorstClassEvermod"
			};
			for (int i = 0; i < roots.Length; i++)
			{
				try
				{
					Directory.CreateDirectory(roots[i]);
					string probe = Path.Combine(roots[i], ".wce_probe");
					File.WriteAllText(probe, "1");
					File.Delete(probe);
					return roots[i];
				}
				catch { }
			}
			return null;
		}

		/// <summary>Android 可写导入目录：统一指向 Download/WorstClassEvermod，不可写时回退应用私有目录。</summary>
		public static string InstalledDirectory
		{
			get
			{
				string shared = SharedModDirectory;
				if (!string.IsNullOrEmpty(shared)) return shared;
				return Path.Combine(StateDirectory, "Installed");
			}
		}

		public static string ConfigDirectory => Path.Combine(StateDirectory, "Config");

		public static string SelectionPath => Path.Combine(StateDirectory, "load-order.json");

		private static string StartupMarker => Path.Combine(StateDirectory, "startup-pending");

		public static IReadOnlyList<ModInfo> Catalog => catalog;

		public static string StartupError { get; private set; }

		public static string StartupErrorHint
		{
			get
			{
				if (!string.IsNullOrEmpty(StartupError))
				{
					return ModText.Get(sourceChoiceRequired ? "Hint_SelectSource" : (historySaveFailed ? "SaveFailed" : "ReadFailed"));
				}
				return string.Empty;
			}
		}

		public static bool IsSafeMode { get; private set; }

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Reset()
		{
			Shutdown();
			initialized = false;
			prepared = false;
			historyDirty = false;
			historySaveFailed = false;
			catalogFresh = false;
			configurationLoaded = false;
			sourceChoiceRequired = false;
			localDiscoveryError = null;
			startupSelection.Clear();
			startupNoticeChoices = Array.Empty<ModSelection>();
			startupNoticeCatalog.Clear();
			startupDiscoveryFailures.Clear();
			jsonOverrides = new ModJsonOverrides();
			IsSafeMode = false;
			StartupError = null;
			configuration = new ModConfiguration();
			catalog = new List<ModInfo>();
			results.Clear();
			hostAssemblies.Clear();
		}

		public static async UniTask PrepareAsync()
		{
			if (prepared)
			{
				return;
			}
			prepared = true;
			try
			{
				Directory.CreateDirectory(StateDirectory);
				Directory.CreateDirectory(ConfigDirectory);
				ModText.Warmup();
				EnsureConfigurationLoaded();
				IsSafeMode = Environment.GetCommandLineArgs().Contains("--disable-mods") || File.Exists(StartupMarker);
				hostAssemblies.Add(typeof(IMod).Assembly.GetName().Name);
				hostAssemblies.Add(typeof(Harmony).Assembly.GetName().Name);
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				foreach (Assembly assembly in assemblies)
				{
					hostAssemblies.Add(assembly.GetName().Name);
				}
				ModWorkshopClient.Initialize();
				await UniTask.Yield();
				ModSelection[] array = (from choice in configuration.mods
					where choice.enabled
					select choice.Copy()).ToArray();
				RefreshCatalog();
				startupNoticeChoices = array;
				startupNoticeCatalog = catalog.ToList();
				Application.quitting -= Shutdown;
				Application.quitting += Shutdown;
				if (IsSafeMode)
				{
					Debug.LogWarning("[Mods] 安全启动：请在模组菜单检查启用配置，再重新进入游戏。");
					return;
				}
				ModSelection[] array2 = array;
				foreach (ModSelection modSelection in array2)
				{
					ModInfo[] array3 = ModIdentity.Matches(modSelection, catalog);
					if (array3.Length == 0 && modSelection.workshopId == 0L)
					{
						string text = "local:" + modSelection.id + ":";
						if (modSelection.Key.StartsWith(text, StringComparison.Ordinal))
						{
							string folder = modSelection.Key.Substring(text.Length);
							array3 = catalog.Where((ModInfo info) => !info.Missing && info.WorkshopId == 0L && !string.IsNullOrEmpty(info.Error) && !string.IsNullOrEmpty(info.DirectoryPath) && ModIdentity.LocalFolderKey(info.DirectoryPath) == folder).ToArray();
						}
					}
					if (array3.Length == 1 && !string.IsNullOrEmpty(array3[0].Error))
					{
						startupDiscoveryFailures.Add(array3[0]);
					}
				}
				startupSelection = SelectPackages(configuration.mods, strict: false);
				if (startupSelection.Any((ModInfo item) => string.IsNullOrEmpty(item.Error)))
				{
					File.WriteAllText(StartupMarker, DateTime.UtcNow.ToString("O"));
				}
				PrepareStartupPackages(ConfigManager.ReadBaseJson);
				if (DebugUtil.IsLogEnabled)
				{
					foreach (ModJsonOverrides.JsonFile file in jsonOverrides.Files)
					{
						DebugUtil.LogI("[Mod:" + file.ModId + "] JSON " + file.LogicalPath + " <- " + file.FullPath);
					}
					foreach (string dataNotice in jsonOverrides.DataNotices)
					{
						DebugUtil.LogI(dataNotice);
					}
				}
				AppDomain.CurrentDomain.AssemblyResolve -= ResolveAssembly;
				AppDomain.CurrentDomain.AssemblyResolve += ResolveAssembly;
			}
			catch (Exception ex)
			{
				StartupError = ex.GetBaseException().Message;
				jsonOverrides = new ModJsonOverrides();
				startupSelection.Clear();
				Debug.LogError("[Mods] 准备失败：" + ex);
			}
		}

		public static bool TryReadJsonOverride(string logicalPath, out string text, out string modId)
		{
			return jsonOverrides.TryRead(logicalPath, out text, out modId);
		}

		public static async UniTask InitializeAsync()
		{
			if (initialized)
			{
				return;
			}
			await PrepareAsync();
			initialized = true;
			if (IsSafeMode)
			{
				return;
			}
			foreach (ModInfo info in startupSelection)
			{
				if (info.Missing || !string.IsNullOrEmpty(info.Error) || !CanInitializePackage(info) || !info.HasCode)
				{
					continue;
				}
				if (!Directory.Exists(info.DirectoryPath))
				{
					SetResult(info, loaded: false, ModText.Get("Hint_Missing"));
					RefreshCatalog();
					continue;
				}
				ModSettingsSession modSettingsSession = null;
				try
				{
					string assemblyFile = ModCatalog.ResolvePackagePath(info.DirectoryPath, info.Manifest.assembly);
					AssemblyName assemblyName = AssemblyName.GetAssemblyName(assemblyFile);
					VerifyUnchanged(assemblyIndex[assemblyName.Name]);
					Assembly assembly = Assembly.LoadFrom(assemblyFile);
					runtimeAssemblyMods.Add(info.PackageKey);
					Type type = assembly.GetType(info.Manifest.entryType, throwOnError: true);
					if (!type.IsPublic || type.IsAbstract || !typeof(IMod).IsAssignableFrom(type) || type.GetConstructor(Type.EmptyTypes) == null)
					{
						throw new InvalidDataException(ModText.Get("Error_EntryType"));
					}
					string text = Path.Combine(ConfigDirectory, info.Id);
					Directory.CreateDirectory(text);
					modSettingsSession = ModSettingsRegistry.Begin(info, text);
					ModContext context = new ModContext
					{
						Id = info.Id,
						ModDirectory = info.DirectoryPath,
						ConfigDirectory = text,
						Settings = modSettingsSession,
						Log = (string text2) =>
						{
							if (DebugUtil.IsLogEnabled)
							{
								DebugUtil.LogI("[Mod:" + info.Id + "] " + text2);
							}
						}
					};
					IMod mod = (IMod)Activator.CreateInstance(type);
					mod.OnLoad(context);
					instances.Add(mod);
					SetResult(info, loaded: true, null);
					ModSettingsRegistry.Publish(modSettingsSession);
					if (DebugUtil.IsLogEnabled)
					{
						DebugUtil.LogI("[Mods] Loaded " + info.Id + " " + info.Version);
					}
				}
				catch (Exception ex)
				{
					modSettingsSession?.Invalidate();
					string message = ex.GetBaseException().Message;
					SetResult(info, loaded: false, message + " " + ModText.Get("Error_PartialEntry"));
					Debug.LogError("[Mod:" + info.Id + "] " + ex);
				}
			}
		}

		public static ModDependencyReport AnalyzeDependencies(IEnumerable<ModSelection> selections)
		{
			return ModDependencies.Analyze(catalog, selections);
		}

		private static void PrepareStartupPackages(Func<string, string> readBaseTable)
		{
			startupPackages.Clear();
			startupDependencyErrors.Clear();
			jsonOverrides = new ModJsonOverrides();
			foreach (ModInfo item in startupSelection)
			{
				startupPackages[item.Id] = item;
			}
			ApplyDependencyErrors(AnalyzeDependencies(configuration.mods));
			assemblyIndex = BuildAssemblyIndex(startupSelection.Where((ModInfo info) => !startupDependencyErrors.ContainsKey(info.Id)));
			ApplyDependencyErrors(AnalyzeDependencies(configuration.mods));
			jsonOverrides = ModJsonOverrides.Build(startupSelection, CanPreparePackage, readBaseTable);
			string[] array = (from pair in assemblyIndex
				where pair.Value.Owners.All((ModInfo owner) => !string.IsNullOrEmpty(owner.Error) || startupDependencyErrors.ContainsKey(owner.Id))
				select pair.Key).ToArray();
			foreach (string key in array)
			{
				assemblyIndex.Remove(key);
			}
			foreach (ModInfo item2 in startupSelection)
			{
				string value;
				if (!string.IsNullOrEmpty(item2.Error))
				{
					SetResult(item2, loaded: false, item2.Error);
				}
				else if (startupDependencyErrors.TryGetValue(item2.Id, out value))
				{
					SetResult(item2, loaded: false, value);
				}
				else if (!item2.HasCode)
				{
					SetResult(item2, loaded: true, null);
				}
			}
		}

		private static void ApplyDependencyErrors(ModDependencyReport report)
		{
			foreach (ModInfo item in startupSelection)
			{
				if (report.HasBlocking(item.Id))
				{
					startupDependencyErrors[item.Id] = report.Format(item.Id, blockingOnly: true);
				}
			}
		}

		private static bool CanPreparePackage(ModInfo info)
		{
			if (startupDependencyErrors.ContainsKey(info.Id))
			{
				return false;
			}
			string text = FindDependencyFailure(info, requireLoaded: false);
			if (text == null)
			{
				return true;
			}
			SetDependencyFailure(info, text);
			return false;
		}

		private static bool CanInitializePackage(ModInfo info)
		{
			if (startupDependencyErrors.ContainsKey(info.Id))
			{
				return false;
			}
			string text = FindDependencyFailure(info, requireLoaded: true);
			if (text == null)
			{
				return true;
			}
			SetDependencyFailure(info, text);
			return false;
		}

		private static string FindDependencyFailure(ModInfo info, bool requireLoaded)
		{
			ModDependency[] array = info.Manifest.dependencies ?? Array.Empty<ModDependency>();
			int num = 0;
			while (num < array.Length)
			{
				ModDependency modDependency = array[num];
				string text;
				string value2;
				if (!startupPackages.TryGetValue(modDependency.id, out var value))
				{
					text = ModText.Get("Error_DepNotPrepared");
				}
				else if (!string.IsNullOrEmpty(value.Error))
				{
					text = value.Error;
				}
				else if (startupDependencyErrors.TryGetValue(modDependency.id, out value2))
				{
					text = value2;
				}
				else
				{
					if (!requireLoaded || (results.TryGetValue(value.PackageKey, out var value3) && value3.Loaded))
					{
						num++;
						continue;
					}
					text = value3?.Error ?? ModText.Get("Error_DepNotLoaded");
				}
				return ModText.Get("Error_DepRuntime", (value?.Name ?? modDependency.name ?? modDependency.id) + " [" + modDependency.id + "]", text);
			}
			return null;
		}

		private static void SetDependencyFailure(ModInfo info, string reason)
		{
			if (jsonOverrides.Files.Any((ModJsonOverrides.JsonFile file) => file.HasContributor(info.Id)))
			{
				reason = reason + "\n" + ModText.Get("Error_DataMounted");
			}
			startupDependencyErrors[info.Id] = reason;
			SetResult(info, loaded: false, reason);
		}

		public static IReadOnlyList<ModInfo> GetRuntimeMods()
		{
			return startupSelection.Where((ModInfo info) => runtimeAssemblyMods.Contains(info.PackageKey)).ToArray();
		}

		internal static IEnumerable<ModInfo> GetActiveNetworkMods()
		{
			return startupSelection.Where((ModInfo info) => info.Manifest.affectsNetworkMessages && results.TryGetValue(info.PackageKey, out var value) && (value.Loaded || value.PartialDataMounted || runtimeAssemblyMods.Contains(info.PackageKey)));
		}

		public static IReadOnlyList<ModInfo> GetStartupLoadFailures()
		{
			return (from @group in (from info in startupDiscoveryFailures.Concat(startupSelection.Where((ModInfo info) => results.TryGetValue(info.PackageKey, out var value) && !value.Loaded && !string.IsNullOrEmpty(value.Error)))
					where info.Issue != ModIssueKind.Waiting && info.Issue != ModIssueKind.Downloading && info.Issue != ModIssueKind.Updating && info.Issue != ModIssueKind.UnknownSubscription
					select info).GroupBy((ModInfo info) => info.PackageKey, StringComparer.Ordinal)
				select @group.First()).ToArray();
		}

		public static IReadOnlyList<string> GetStartupNotices()
		{
			List<string> list = new List<string>();
			ModDependencyReport dependencies = ModDependencies.Analyze(startupNoticeCatalog, startupNoticeChoices);
			ModInfo[] array = (from @group in startupNoticeChoices.Select((ModSelection choice) =>
				{
					ModInfo[] array4 = ModIdentity.Matches(choice, startupNoticeCatalog);
					object obj;
					if (array4.Length != 1)
					{
						obj = startupDiscoveryFailures.FirstOrDefault((ModInfo modInfo) => choice.workshopId == 0L && !string.IsNullOrEmpty(modInfo.DirectoryPath) && choice.Key.EndsWith(":" + ModIdentity.LocalFolderKey(modInfo.DirectoryPath), StringComparison.Ordinal));
						if (obj == null)
						{
							return ModHistory.UnavailableRecord(choice, array4.Length == 0, ModText.Get((array4.Length == 0) ? "Hint_Missing" : "Hint_SelectSource"), (array4.Length != 0) ? ModIssueKind.NeedsSelection : ModIssueKind.None);
						}
					}
					else
					{
						obj = array4[0];
					}
					return (ModInfo)obj;
				}).GroupBy((ModInfo modInfo) => modInfo.PackageKey, StringComparer.Ordinal)
				select @group.First()).ToArray();
			ModInfo[] array2 = array;
			foreach (ModInfo info in array2)
			{
				string text = null;
				if (info.Issue == ModIssueKind.NeedsSelection)
				{
					text = ModText.Get("Hint_SelectSource");
				}
				else if (IsSafeMode)
				{
					text = ModText.Get("Hint_SafeMode");
				}
				else
				{
					ModListStatus modListStatus = ModStatusResolver.Resolve(info, selected: true, dependencies);
					if (modListStatus.Severity == ModStatusSeverity.Error || info.Issue == ModIssueKind.Waiting || info.Issue == ModIssueKind.Downloading || info.Issue == ModIssueKind.Updating || info.Issue == ModIssueKind.UnknownSubscription)
					{
						text = modListStatus.Tooltip;
					}
				}
				string[] array3 = (from other in array
					where other.Id != info.Id && !other.Missing && string.IsNullOrEmpty(other.Error) && !info.Missing && string.IsNullOrEmpty(info.Error) && ((info.Manifest.conflictsWith ?? Array.Empty<string>()).Contains(other.Id) || (other.Manifest.conflictsWith ?? Array.Empty<string>()).Contains(info.Id))
					select NoticeText(other.Name, 64)).Distinct().ToArray();
				if (!IsSafeMode && array3.Length != 0)
				{
					text = string.Join(" ", new string[2]
					{
						text,
						ModText.Get("Conflict_Declared", string.Join(ModText.Get("ListSeparator"), array3))
					}.Where((string value) => !string.IsNullOrEmpty(value)));
				}
				if (!string.IsNullOrEmpty(text))
				{
					list.Add(NoticeText(info.Name, 64) + ": " + NoticeText(text, 220));
				}
			}
			return list;
		}

		private static string NoticeText(string value, int limit)
		{
			value = (value ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ');
			if (value.Length > limit)
			{
				return value.Substring(0, limit - 1) + "…";
			}
			return value;
		}

		public static void MarkStartupComplete()
		{
			if (!initialized)
			{
				return;
			}
			try
			{
				if (File.Exists(StartupMarker))
				{
					File.Delete(StartupMarker);
				}
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Mods] 清除启动标记失败：" + ex.Message);
			}
		}

		public static void RefreshCatalog()
		{
			catalogFresh = false;
			try
			{
				EnsureConfigurationLoaded();
				List<ModInfo> discovered = ModCatalog.Discover(ModsDirectory, ModWorkshopClient.GetInstalledFolders(), out var localError);
				// Android 移植：合并扫描可写导入目录，使导入转换后的 JSON 覆盖模组立即出现在列表里
				try
				{
					if (Directory.Exists(InstalledDirectory) && !string.Equals(
						Path.GetFullPath(InstalledDirectory), Path.GetFullPath(ModsDirectory), StringComparison.OrdinalIgnoreCase))
					{
						HashSet<string> known = new HashSet<string>(discovered.Select((ModInfo info) => Path.GetFullPath(info.DirectoryPath)), StringComparer.OrdinalIgnoreCase);
						foreach (ModInfo imported in ModCatalog.Discover(InstalledDirectory, null))
						{
							if (known.Add(Path.GetFullPath(imported.DirectoryPath)))
							{
								discovered.Add(imported);
							}
						}
					}
				}
				catch { }
				// Android 移植：统一模组目录 Download/WorstClassEvermod 内直接放入的模组文件夹也可被游戏识别；
				// 同时兼容旧版本导入到应用私有目录的模组。
				try
				{
					string[] sharedRoots = {
						"/sdcard/Download/WorstClassEvermod",
						"/storage/emulated/0/Download/WorstClassEvermod",
						Path.Combine(StateDirectory, "Installed")
					};
					HashSet<string> known = new HashSet<string>(discovered.Select((ModInfo info) => Path.GetFullPath(info.DirectoryPath)), StringComparer.OrdinalIgnoreCase);
					for (int i = 0; i < sharedRoots.Length; i++)
					{
						if (!Directory.Exists(sharedRoots[i])) continue;
						foreach (ModInfo shared in ModCatalog.Discover(sharedRoots[i], null))
						{
							if (known.Add(Path.GetFullPath(shared.DirectoryPath)))
							{
								discovered.Add(shared);
							}
						}
					}
				}
				catch { }
				if (StartupError == localDiscoveryError)
				{
					StartupError = null;
				}
				localDiscoveryError = (string.IsNullOrEmpty(localError) ? null : ModText.Get("ReadFailed", localError));
				if (localDiscoveryError != null)
				{
					StartupError = localDiscoveryError;
					Debug.LogWarning("[Mods] " + localDiscoveryError + "\n" + localError);
					foreach (ModSelection record in configuration.mods)
					{
						if (record.workshopId == 0L && !discovered.Any((ModInfo info) => info.PackageKey == record.Key))
						{
							discovered.Add(ModHistory.UnavailableRecord(record, missing: false, localDiscoveryError, ModIssueKind.Files));
						}
					}
				}
				foreach (ModInfo pending in ModWorkshopClient.PendingItems)
				{
					ModSelection modSelection = configuration.mods.FirstOrDefault((ModSelection item) => item.workshopId == pending.WorkshopId);
					discovered.Add((modSelection == null) ? pending : ModHistory.UnavailableRecord(modSelection, missing: false, pending.Error, pending.Issue));
				}
				foreach (ModSelection record2 in configuration.mods)
				{
					if (record2.workshopId != 0L && !discovered.Any((ModInfo info) => info.PackageKey == record2.Key))
					{
						bool flag = ModWorkshopClient.TryIsSubscribed(record2.workshopId, out var subscribed);
						if (!flag | subscribed)
						{
							discovered.Add(ModHistory.UnavailableRecord(record2, missing: false, ModText.Get(flag ? "WorkshopWaiting" : "WorkshopUnknown"), flag ? ModIssueKind.Waiting : ModIssueKind.UnknownSubscription));
						}
					}
				}
				if (configuration.mods.Any((ModSelection modSelection2) => string.IsNullOrEmpty(modSelection2.packageKey) && ModIdentity.Matches(modSelection2, discovered).Length > 1) || configuration.sourceChoiceRequired)
				{
					sourceChoiceRequired = true;
					StartupError = ModText.Get("Hint_SelectSource");
				}
				historyDirty |= ModHistory.Reconcile(configuration, discovered);
				catalog = ModHistory.WithMissingRecords(discovered, configuration);
				foreach (ModInfo item in catalog)
				{
					if (results.TryGetValue(item.PackageKey, out var value))
					{
						ApplyLoadResult(item, value);
					}
				}
				if (historyDirty)
				{
					try
					{
						CommitConfiguration(configuration);
					}
					catch (Exception ex)
					{
						historySaveFailed = true;
						StartupError = ModText.Get("Error_ConfigSave", ex.Message);
						Debug.LogWarning("[Mods] " + StartupError);
					}
				}
				catalogFresh = true;
			}
			catch (Exception ex2)
			{
				StartupError = ModText.Get("ReadFailed", ex2.Message);
				Debug.LogWarning("[Mods] " + StartupError + "\n" + ex2);
			}
		}

		private static void EnsureConfigurationLoaded()
		{
			if (!configurationLoaded)
			{
				configuration = ModConfigStore.Read(SelectionPath, out var error);
				configurationLoaded = true;
				if (!string.IsNullOrEmpty(error))
				{
					StartupError = error;
					Debug.LogWarning("[Mods] " + error);
				}
			}
		}

		public static List<ModSelection> GetSavedSelection()
		{
			List<ModSelection> list = configuration.mods.Select((ModSelection item) => item.Copy()).ToList();
			HashSet<string> hashSet = new HashSet<string>(list.Select((ModSelection item) => item.Key), StringComparer.Ordinal);
			foreach (ModInfo item in catalog)
			{
				if (hashSet.Add(item.PackageKey))
				{
					list.Add(ModIdentity.Selection(item));
				}
			}
			return list;
		}

		public static void SaveSelection(IList<ModSelection> selections)
		{
			SaveSelection(selections, out var _);
		}

		public static void SaveSelection(IList<ModSelection> selections, out string[] dataNotices)
		{
			if (selections == null)
			{
				throw new ArgumentNullException("selections");
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			List<ModSelection> list = new List<ModSelection>();
			foreach (ModSelection selection in selections)
			{
				if (selection == null || !ModCatalog.IsValidId(selection.id) || !hashSet.Add(selection.Key))
				{
					throw new InvalidDataException(ModText.Get("Error_Selection"));
				}
				list.Add(selection.Copy());
			}
			RefreshCatalog();
			if (!catalogFresh)
			{
				throw new IOException(StartupError);
			}
			ModConfiguration modConfiguration = ModHistory.ApplySelection(list, configuration, catalog);
			List<ModInfo> list2 = SelectPackages(modConfiguration.mods, strict: true);
			BuildAssemblyIndex(list2);
			ModDependencyReport dependencies = AnalyzeDependencies(modConfiguration.mods);
			ModInfo modInfo = list2.FirstOrDefault((ModInfo info) => dependencies.HasBlocking(info.Id));
			if (modInfo != null)
			{
				throw new InvalidDataException(modInfo.Name + "：" + dependencies.Format(modInfo.Id, blockingOnly: true));
			}
			ModInfo modInfo2 = list2.FirstOrDefault((ModInfo info) => !string.IsNullOrEmpty(info.Error));
			if (modInfo2 != null)
			{
				throw new InvalidDataException(modInfo2.Name + "：" + modInfo2.Error);
			}
			dataNotices = ValidateDataSelection(list2, ConfigManager.ReadBaseJson);
			modConfiguration.sourceChoiceRequired = false;
			CommitConfiguration(modConfiguration);
			if (sourceChoiceRequired)
			{
				sourceChoiceRequired = false;
				StartupError = null;
			}
		}

		private static string[] ValidateDataSelection(IEnumerable<ModInfo> selected, Func<string, string> readBaseTable)
		{
			ModInfo[] array = selected.Select((ModInfo info) => new ModInfo
			{
				DirectoryPath = info.DirectoryPath,
				Manifest = info.Manifest
			}).ToArray();
			ModJsonOverrides modJsonOverrides = ModJsonOverrides.Build(array, null, readBaseTable);
			ModInfo[] array2 = array.Where((ModInfo info) => !string.IsNullOrEmpty(info.Error)).ToArray();
			if (array2.Length != 0)
			{
				throw new InvalidDataException(string.Join("\n\n", array2.Select((ModInfo info) => info.Name + "：" + info.Error)));
			}
			return modJsonOverrides.DataNotices.ToArray();
		}

		private static void CommitConfiguration(ModConfiguration next)
		{
			ModConfigStore.Write(SelectionPath, next);
			configuration = next;
			historyDirty = false;
			if (historySaveFailed)
			{
				StartupError = null;
				historySaveFailed = false;
			}
		}

		public static void RemoveMissingRecord(string id)
		{
			if (string.IsNullOrEmpty(id))
			{
				throw new ArgumentException("id");
			}
			RefreshCatalog();
			if (!catalogFresh)
			{
				throw new IOException(StartupError);
			}
			CommitConfiguration(ModHistory.WithoutMissingRecord(configuration, catalog, id));
			catalog.RemoveAll((ModInfo info) => info.Missing && (info.PackageKey == id || (info.Id == id && !configuration.mods.Any((ModSelection record) => record.Key == info.PackageKey))));
		}

		private static List<ModInfo> SelectPackages(IEnumerable<ModSelection> selections, bool strict)
		{
			List<ModInfo> list = new List<ModInfo>();
			ModSelection[] array = selections.ToArray();
			HashSet<string> hashSet = new HashSet<string>(from choice in array
				where choice.enabled
				group choice by choice.id into @group
				where @group.Count() > 1
				select @group.Key, StringComparer.Ordinal);
			if (strict && hashSet.Count > 0)
			{
				throw new InvalidDataException(ModText.Get("Error_DuplicateId", string.Join(", ", hashSet)));
			}
			ModSelection[] array2 = array;
			foreach (ModSelection modSelection in array2)
			{
				if (!modSelection.enabled || hashSet.Contains(modSelection.id))
				{
					continue;
				}
				List<ModInfo> list2 = ModIdentity.Matches(modSelection, catalog).ToList();
				if (list2.Count == 0)
				{
					if (strict)
					{
						throw new InvalidDataException(modSelection.id + ": " + ModText.Get("Hint_Missing"));
					}
					continue;
				}
				ModInfo modInfo = list2[0];
				if (modInfo.Missing)
				{
					if (strict)
					{
						throw new InvalidDataException(modInfo.Name + ": " + ModText.Get("Hint_Missing"));
					}
					continue;
				}
				if (list2.Count > 1)
				{
					if (strict)
					{
						throw new InvalidDataException(ModText.Get("Hint_SelectSource"));
					}
					continue;
				}
				if (strict && !string.IsNullOrEmpty(modInfo.Error))
				{
					throw new InvalidDataException(modInfo.Name + "：" + modInfo.Error);
				}
				list.Add(modInfo);
			}
			return list;
		}

		private static Dictionary<string, AssemblyFile> BuildAssemblyIndex(IEnumerable<ModInfo> selected)
		{
			Dictionary<string, AssemblyFile> dictionary = new Dictionary<string, AssemblyFile>(StringComparer.OrdinalIgnoreCase);
			foreach (ModInfo item in selected)
			{
				if (item.Missing || !string.IsNullOrEmpty(item.Error))
				{
					continue;
				}
				try
				{
					foreach (string assemblyPath in ModCatalog.GetAssemblyPaths(item))
					{
						AssemblyName assemblyName = AssemblyName.GetAssemblyName(assemblyPath);
						if (hostAssemblies.Contains(assemblyName.Name))
						{
							item.Issue = ModIssueKind.AssemblyConflict;
							throw new InvalidDataException(ModText.Get("Error_HostConflict", assemblyName.Name));
						}
						string text = Hash(assemblyPath);
						if (dictionary.TryGetValue(assemblyName.Name, out var value))
						{
							if (value.Hash != text || value.Identity.FullName != assemblyName.FullName)
							{
								string error = (item.Error = ModText.Get("Error_AssemblyConflict", assemblyName.Name));
								item.Issue = ModIssueKind.AssemblyConflict;
								foreach (ModInfo owner in value.Owners)
								{
									owner.Error = error;
									owner.Issue = ModIssueKind.AssemblyConflict;
								}
							}
							value.Owners.Add(item);
						}
						else
						{
							AssemblyFile assemblyFile = new AssemblyFile
							{
								Identity = assemblyName,
								Path = assemblyPath,
								Hash = text
							};
							assemblyFile.Owners.Add(item);
							dictionary.Add(assemblyName.Name, assemblyFile);
						}
					}
				}
				catch (Exception ex)
				{
					item.Error = ex.Message;
					if (item.Issue == ModIssueKind.None)
					{
						item.Issue = ModIssueKind.Files;
					}
				}
			}
			string[] array = (from pair in dictionary
				where pair.Value.Owners.All((ModInfo owner) => !string.IsNullOrEmpty(owner.Error))
				select pair.Key).ToArray();
			foreach (string key in array)
			{
				dictionary.Remove(key);
			}
			return dictionary;
		}

		private static Assembly ResolveAssembly(object sender, ResolveEventArgs args)
		{
			AssemblyName assemblyName = new AssemblyName(args.Name);
			if (!assemblyIndex.TryGetValue(assemblyName.Name, out var value))
			{
				return null;
			}
			if (assemblyName.Version != null && assemblyName.Version != value.Identity.Version)
			{
				throw new FileLoadException(ModText.Get("Error_AssemblyVersion", assemblyName.Name, args.Name));
			}
			VerifyUnchanged(value);
			return Assembly.LoadFrom(value.Path);
		}

		private static string Hash(string path)
		{
			using SHA256 sHA = SHA256.Create();
			using FileStream inputStream = File.OpenRead(path);
			return Convert.ToBase64String(sHA.ComputeHash(inputStream));
		}

		private static void VerifyUnchanged(AssemblyFile file)
		{
			if (Hash(file.Path) != file.Hash)
			{
				throw new IOException(ModText.Get("Error_AssemblyChanged", file.Path));
			}
		}

		private static void SetResult(ModInfo info, bool loaded, string error)
		{
			bool partialDataMounted = !loaded && !string.IsNullOrEmpty(error) && jsonOverrides.Files.Any((ModJsonOverrides.JsonFile file) => file.HasContributor(info.Id));
			LoadResult loadResult = new LoadResult
			{
				ModId = info.Id,
				Version = info.Version,
				WorkshopInstallTime = info.WorkshopInstallTime,
				Loaded = loaded,
				Error = error,
				Issue = info.Issue,
				PartialDataMounted = partialDataMounted
			};
			results[info.PackageKey] = loadResult;
			ApplyLoadResult(info, loadResult);
		}

		private static void ApplyLoadResult(ModInfo info, LoadResult result)
		{
			if (!(info.Id != result.ModId))
			{
				info.RunningVersion = ((result.Loaded || result.PartialDataMounted) ? result.Version : null);
				info.PackageUpdatePending = !info.Missing && !string.IsNullOrEmpty(info.Version) && (result.Version != info.Version || (result.WorkshopInstallTime != 0 && info.WorkshopInstallTime != 0 && result.WorkshopInstallTime != info.WorkshopInstallTime));
				info.Loaded = result.Loaded;
				info.LoadError = (info.PackageUpdatePending ? null : result.Error);
				info.LoadIssue = ((!info.PackageUpdatePending) ? result.Issue : ModIssueKind.None);
				info.PartialDataMounted = result.PartialDataMounted;
			}
		}

		public static void Shutdown()
		{
			ModSettingsRegistry.Clear();
			Application.quitting -= Shutdown;
			AppDomain.CurrentDomain.AssemblyResolve -= ResolveAssembly;
			ModWorkshopClient.Shutdown();
			foreach (string item in startupSelection.Select((ModInfo info) => info.Id).Distinct(StringComparer.Ordinal))
			{
				try
				{
					new Harmony(item).UnpatchAll(item);
				}
				catch (Exception ex)
				{
					Debug.LogWarning("[Mods] " + ex.Message);
				}
			}
			instances.Clear();
			runtimeAssemblyMods.Clear();
			startupPackages.Clear();
			startupDependencyErrors.Clear();
			assemblyIndex.Clear();
			jsonOverrides = new ModJsonOverrides();
		}
	}
}
