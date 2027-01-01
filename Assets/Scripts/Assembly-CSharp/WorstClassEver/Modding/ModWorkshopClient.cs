using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Steamworks;
using UnityEngine;

namespace WorstClassEver.Modding
{
	public static class ModWorkshopClient
	{
		[Serializable]
		private sealed class Cache
		{
			public uint appId;

			public string owner;

			public List<CachedFolder> folders = new List<CachedFolder>();
		}

		[Serializable]
		private sealed class CachedFolder
		{
			public ulong id;

			public string directory;

			public uint installTime;
		}

		public const bool SteamWorkshopEnabled = true;

		private static bool subscriptionSnapshotKnown;

		private static readonly HashSet<ulong> subscribedIds = new HashSet<ulong>();

		private static readonly List<ModInfo> pendingItems = new List<ModInfo>();

		private static Callback<DownloadItemResult_t> downloadCallback;

		private static Callback<ItemInstalled_t> installedCallback;

		private static Callback<RemoteStoragePublishedFileSubscribed_t> subscribedCallback;

		private static Callback<RemoteStoragePublishedFileUnsubscribed_t> unsubscribedCallback;

		private static readonly Dictionary<ulong, DateTime> downloads = new Dictionary<ulong, DateTime>();

		private static uint appId;

		private static ulong steamOwner;

		private static bool hooked;

		private const EItemState Unusable = EItemState.k_EItemStateNeedsUpdate | EItemState.k_EItemStateDownloading | EItemState.k_EItemStateDownloadPending;

		public static string Status { get; private set; } = "创意工坊尚未初始化";

		public static int CatalogRevision { get; private set; }

		public static bool NeedsRefresh { get; private set; }

		public static IReadOnlyList<ModInfo> PendingItems => pendingItems;

		private static string CachePath => Path.Combine(Application.persistentDataPath, "Mods", "workshop-cache.json");

		public static bool TryIsSubscribed(ulong id, out bool subscribed)
		{
			subscribed = subscribedIds.Contains(id);
			return subscriptionSnapshotKnown;
		}

		public static void Initialize()
		{
			try
			{
				if (!Application.isPlaying)
				{
					Status = "运行游戏后读取 Steam 创意工坊";
					return;
				}
				if (!hooked)
				{
					Application.quitting += Shutdown;
					hooked = true;
				}
				if (!SteamManager.Initialized)
				{
					Status = "Steam 未初始化；当前使用本地 Mod";
					return;
				}
				uint num = SteamUtils.GetAppID().m_AppId;
				ulong steamID = SteamUser.GetSteamID().m_SteamID;
				if (num != 5175310 || steamID == 0L)
				{
					DisposeCallbacks();
					Status = "创意工坊需要本体 AppID " + 5175310u + " 和有效 Steam 账号；实际 AppID：" + num;
				}
				else if (downloadCallback == null || appId != num || steamOwner != steamID)
				{
					DisposeCallbacks();
					appId = num;
					steamOwner = steamID;
					downloadCallback = Callback<DownloadItemResult_t>.Create(OnDownload);
					installedCallback = Callback<ItemInstalled_t>.Create(OnInstalled);
					subscribedCallback = Callback<RemoteStoragePublishedFileSubscribed_t>.Create(OnSubscribed);
					unsubscribedCallback = Callback<RemoteStoragePublishedFileUnsubscribed_t>.Create(OnUnsubscribed);
					Status = "创意工坊已就绪";
				}
			}
			catch (Exception ex)
			{
				DisposeCallbacks();
				Status = "创意工坊初始化失败：" + ex.Message;
			}
		}

		public static List<ModWorkshopFolder> GetInstalledFolders()
		{
			subscriptionSnapshotKnown = false;
			subscribedIds.Clear();
			List<ModWorkshopFolder> list = new List<ModWorkshopFolder>();
			pendingItems.Clear();
			NeedsRefresh = false;
			if (!Application.isPlaying)
			{
				Status = "运行游戏后读取 Steam 创意工坊";
				return list;
			}
			Initialize();
			NeedsRefresh = true;
			try
			{
				if (downloadCallback == null || !SteamManager.Initialized || SteamUtils.GetAppID().m_AppId != appId || SteamUser.GetSteamID().m_SteamID != steamOwner)
				{
					return list;
				}
				string owner = steamOwner.ToString(CultureInfo.InvariantCulture);
				if (!SteamUser.BLoggedOn())
				{
					return ReadCache(owner);
				}
				List<string> list2 = new List<string>();
				uint numSubscribedItems = SteamUGC.GetNumSubscribedItems();
				PublishedFileId_t[] array = new PublishedFileId_t[checked((int)numSubscribedItems)];
				uint num = ((numSubscribedItems != 0) ? SteamUGC.GetSubscribedItems(array, numSubscribedItems) : 0u);
				for (int i = 0; i < array.Length && i < num; i++)
				{
					subscribedIds.Add(array[i].m_PublishedFileId);
				}
				subscriptionSnapshotKnown = num == numSubscribedItems && SteamUGC.GetNumSubscribedItems() == numSubscribedItems;
				int num2 = 0;
				for (int j = 0; j < array.Length && j < num; j++)
				{
					PublishedFileId_t publishedFileId_t = array[j];
					try
					{
						EItemState itemState = (EItemState)SteamUGC.GetItemState(publishedFileId_t);
						if ((itemState & EItemState.k_EItemStateInstalled) != EItemState.k_EItemStateNone && (itemState & (EItemState.k_EItemStateNeedsUpdate | EItemState.k_EItemStateDownloading | EItemState.k_EItemStateDownloadPending)) == 0 && SteamUGC.GetItemInstallInfo(publishedFileId_t, out var _, out var pchFolder, 32768u, out var punTimeStamp) && Directory.Exists(pchFolder))
						{
							list.Add(new ModWorkshopFolder
							{
								PublishedFileId = publishedFileId_t.m_PublishedFileId,
								DirectoryPath = Path.GetFullPath(pchFolder),
								Source = "创意工坊",
								InstallTime = punTimeStamp
							});
							downloads.Remove(publishedFileId_t.m_PublishedFileId);
							continue;
						}
						num2++;
						ModIssueKind issue = (((itemState & EItemState.k_EItemStateDownloading) == 0) ? ModIssueKind.Waiting : (((itemState & EItemState.k_EItemStateInstalled) != EItemState.k_EItemStateNone) ? ModIssueKind.Updating : ModIssueKind.Downloading));
						pendingItems.Add(new ModInfo
						{
							Manifest = new ModManifest
							{
								id = "workshop." + publishedFileId_t.m_PublishedFileId,
								name = ModText.Get("WorkshopItem", publishedFileId_t.m_PublishedFileId)
							},
							Source = "创意工坊",
							WorkshopId = publishedFileId_t.m_PublishedFileId,
							Issue = issue,
							Error = ModText.Get("WorkshopWaiting")
						});
						if ((itemState & (EItemState.k_EItemStateDownloading | EItemState.k_EItemStateDownloadPending)) == 0)
						{
							RequestDownload(publishedFileId_t);
						}
					}
					catch (Exception ex)
					{
						list2.Add(publishedFileId_t.m_PublishedFileId + ": " + ex.Message);
					}
				}
				NeedsRefresh = num2 > 0 || !subscriptionSnapshotKnown || list2.Count > 0;
				if (subscriptionSnapshotKnown)
				{
					try
					{
						SaveCache(owner, list);
					}
					catch (Exception ex2)
					{
						list2.Add("缓存写入失败：" + ex2.Message);
					}
				}
				Status = $"创意工坊：{list.Count} 个已安装，{num2} 个等待下载";
				if (!subscriptionSnapshotKnown)
				{
					Status += "；订阅状态变化中，保留原选择";
				}
				if (list2.Count > 0)
				{
					Status = Status + "；" + string.Join("；", list2);
				}
			}
			catch (Exception ex3)
			{
				subscriptionSnapshotKnown = false;
				Status = "创意工坊读取失败：" + ex3.Message;
			}
			return list;
		}

		public static bool TryGetContentDirectory(out string directory)
		{
			directory = null;
			if (!Application.isPlaying)
			{
				return false;
			}
			try
			{
				List<ModWorkshopFolder> installedFolders = GetInstalledFolders();
				string pchFolder;
				if (installedFolders.Count > 0)
				{
					directory = Path.GetDirectoryName(installedFolders[0].DirectoryPath);
				}
				else if (downloadCallback != null && SteamApps.GetAppInstallDir(new AppId_t(appId), out pchFolder, 32768u) != 0)
				{
					DirectoryInfo parent = Directory.GetParent(pchFolder.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
					if (parent != null && parent.Name.Equals("common", StringComparison.OrdinalIgnoreCase) && parent.Parent != null)
					{
						directory = Path.Combine(parent.Parent.FullName, "workshop", "content", appId.ToString());
					}
				}
				return !string.IsNullOrEmpty(directory) && Directory.Exists(directory);
			}
			catch (Exception)
			{
				directory = null;
			}
			return false;
		}

		public static void Shutdown()
		{
			subscriptionSnapshotKnown = false;
			subscribedIds.Clear();
			pendingItems.Clear();
			if (hooked)
			{
				Application.quitting -= Shutdown;
				hooked = false;
			}
			DisposeCallbacks();
			appId = 0u;
			steamOwner = 0uL;
			CatalogRevision++;
			NeedsRefresh = false;
			Status = "创意工坊已关闭";
		}

		private static void DisposeCallbacks()
		{
			downloadCallback?.Dispose();
			downloadCallback = null;
			installedCallback?.Dispose();
			installedCallback = null;
			subscribedCallback?.Dispose();
			subscribedCallback = null;
			unsubscribedCallback?.Dispose();
			unsubscribedCallback = null;
			downloads.Clear();
			subscriptionSnapshotKnown = false;
			subscribedIds.Clear();
		}

		private static void RequestDownload(PublishedFileId_t id)
		{
			DateTime utcNow = DateTime.UtcNow;
			if (!downloads.TryGetValue(id.m_PublishedFileId, out var value) || !((utcNow - value).TotalSeconds < 60.0))
			{
				downloads[id.m_PublishedFileId] = utcNow;
				if (!SteamUGC.DownloadItem(id, bHighPriority: false))
				{
					throw new InvalidOperationException("Steam 拒绝下载，将在稍后重试");
				}
			}
		}

		private static bool MatchesIdentity(uint callbackAppId)
		{
			if (callbackAppId == appId && SteamUtils.GetAppID().m_AppId == appId)
			{
				return SteamUser.GetSteamID().m_SteamID == steamOwner;
			}
			return false;
		}

		private static void OnDownload(DownloadItemResult_t value)
		{
			if (MatchesIdentity(value.m_unAppID.m_AppId))
			{
				downloads[value.m_nPublishedFileId.m_PublishedFileId] = DateTime.UtcNow;
				CatalogRevision++;
				object status;
				if (value.m_eResult != EResult.k_EResultOK)
				{
					PublishedFileId_t nPublishedFileId = value.m_nPublishedFileId;
					status = "工坊下载失败：" + nPublishedFileId.ToString() + " / " + value.m_eResult;
				}
				else
				{
					status = "工坊下载完成，正在刷新列表";
				}
				Status = (string)status;
			}
		}

		private static void OnInstalled(ItemInstalled_t value)
		{
			if (MatchesIdentity(value.m_unAppID.m_AppId))
			{
				CatalogRevision++;
				Status = "工坊安装完成，正在刷新列表";
			}
		}

		private static void OnSubscribed(RemoteStoragePublishedFileSubscribed_t value)
		{
			if (MatchesIdentity(value.m_nAppID.m_AppId))
			{
				subscriptionSnapshotKnown = false;
				CatalogRevision++;
				Status = "工坊订阅已变化，正在刷新列表";
			}
		}

		private static void OnUnsubscribed(RemoteStoragePublishedFileUnsubscribed_t value)
		{
			if (!MatchesIdentity(value.m_nAppID.m_AppId))
			{
				return;
			}
			subscriptionSnapshotKnown = false;
			subscribedIds.Remove(value.m_nPublishedFileId.m_PublishedFileId);
			downloads.Remove(value.m_nPublishedFileId.m_PublishedFileId);
			CatalogRevision++;
			try
			{
				if (File.Exists(CachePath))
				{
					Cache cache = JsonUtility.FromJson<Cache>(File.ReadAllText(CachePath));
					if (cache != null && cache.appId == appId && cache.owner == steamOwner.ToString(CultureInfo.InvariantCulture) && cache.folders != null)
					{
						cache.folders.RemoveAll((CachedFolder x) => x == null || x.id == value.m_nPublishedFileId.m_PublishedFileId);
						ModConfigStore.WriteTextAtomic(CachePath, JsonUtility.ToJson(cache));
					}
				}
				Status = "工坊已取消订阅，正在刷新列表";
			}
			catch (Exception ex)
			{
				Status = "取消订阅缓存更新失败：" + ex.Message;
			}
		}

		private static void SaveCache(string owner, List<ModWorkshopFolder> folders)
		{
			Cache cache = new Cache
			{
				appId = appId,
				owner = owner
			};
			foreach (ModWorkshopFolder folder in folders)
			{
				cache.folders.Add(new CachedFolder
				{
					id = folder.PublishedFileId,
					directory = folder.DirectoryPath,
					installTime = folder.InstallTime
				});
			}
			ModConfigStore.WriteTextAtomic(CachePath, JsonUtility.ToJson(cache, prettyPrint: true));
		}

		private static List<ModWorkshopFolder> ReadCache(string owner)
		{
			List<ModWorkshopFolder> list = new List<ModWorkshopFolder>();
			Status = "Steam 离线：读取当前 AppID 和账号的工坊缓存";
			if (steamOwner == 0L || !File.Exists(CachePath))
			{
				return list;
			}
			Cache cache = JsonUtility.FromJson<Cache>(File.ReadAllText(CachePath));
			if (cache == null || cache.appId != appId || cache.owner != owner || cache.folders == null)
			{
				return list;
			}
			foreach (CachedFolder folder in cache.folders)
			{
				try
				{
					if (folder != null && folder.id != 0L && Directory.Exists(folder.directory) && (SteamUGC.GetItemState(new PublishedFileId_t(folder.id)) & 0x38) == 0)
					{
						ModInfo modInfo = ModCatalog.ReadPackage(folder.directory, "创意工坊", folder.id);
						if (modInfo == null || !string.IsNullOrEmpty(modInfo.Error))
						{
							Status = Status + "；缓存条目无效：" + folder.id;
							continue;
						}
						list.Add(new ModWorkshopFolder
						{
							PublishedFileId = folder.id,
							DirectoryPath = folder.directory,
							Source = "创意工坊",
							InstallTime = folder.installTime
						});
					}
				}
				catch (Exception ex)
				{
					Status = Status + "；缓存条目失败：" + ex.Message;
				}
			}
			return list;
		}
	}
}
