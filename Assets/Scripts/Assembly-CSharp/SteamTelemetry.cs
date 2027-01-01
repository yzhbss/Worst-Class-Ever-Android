using System;
using System.Collections.Generic;
using Steamworks;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class SteamTelemetry : MonoBehaviour
{
	[Header("运行状态（诊断信息，不要手动修改）")]
	[SerializeField]
	private string diagnosticStatus = "等待统计初始化";

	[SerializeField]
	private uint actualSteamAppId;

	[SerializeField]
	[TextArea(5, 18)]
	private string readOnlyDiagnostic = "Play 中通过组件菜单执行‘读取个人和全局统计（只读）’";

	private const string YouMeInitFailed = "v2_youme_init_failed";

	private const string YouMeInitCpuCheckFailed = "v2_youme_init_cpu_check_failed";

	private const string YouMeInitRuntimeFailed = "v2_youme_init_runtime_failed";

	private static readonly string[] StatNames = new string[8] { "v2_first_main_menu_reached", "v2_first_room_entered", "v2_first_class_started", "v2_first_core_action_completed", "v2_first_match_completed", "v2_youme_init_failed", "v2_youme_init_cpu_check_failed", "v2_youme_init_runtime_failed" };

	private static readonly HashSet<SteamTelemetryEvent> Pending = new HashSet<SteamTelemetryEvent>();

	private static readonly HashSet<SteamTelemetryEvent> Completed = new HashSet<SteamTelemetryEvent>();

	private static SteamTelemetry activeInstance;

	private static SteamMatchCounters matchCounters = new SteamMatchCounters();

	private readonly HashSet<SteamTelemetryEvent> dirty = new HashSet<SteamTelemetryEvent>();

	private readonly HashSet<SteamTelemetryEvent> uploading = new HashSet<SteamTelemetryEvent>();

	private readonly HashSet<SteamTelemetryEvent> reportedFailures = new HashSet<SteamTelemetryEvent>();

	private readonly HashSet<string> reportedCounterFailures = new HashSet<string>();

	private Dictionary<string, int> uploadingCounters = new Dictionary<string, int>();

	private Callback<UserStatsReceived_t> receivedCallback;

	private Callback<UserStatsStored_t> storedCallback;

	private CallResult<GlobalStatsReceived_t> globalDiagnosticResult;

	[SerializeField]
	private bool enabledForApp;

	[SerializeField]
	private bool ready;

	private bool requesting;

	private bool exitFlushAttempted;

	private bool loggedStartupValues;

	private bool startupFlushPending = true;

	private bool identityIsFallback;

	private bool storing;

	private float nextRead;

	private float nextStore;

	private float requestStarted;

	private float storeStarted;

	private const float MinStoreInterval = 120f;

	private float retryDelay = 30f;

	public static bool IsStoreInFlight
	{
		get
		{
			if (activeInstance != null)
			{
				return activeInstance.storing;
			}
			return false;
		}
	}

	private static IEnumerable<string> AllStatNames()
	{
		string[] statNames = StatNames;
		for (int i = 0; i < statNames.Length; i++)
		{
			yield return statNames[i];
		}
		statNames = SteamMatchCounters.Names;
		for (int i = 0; i < statNames.Length; i++)
		{
			yield return statNames[i];
		}
		statNames = SteamMatchCounters.NetworkNames;
		for (int i = 0; i < statNames.Length; i++)
		{
			yield return statNames[i];
		}
	}

	internal static void RecordNetworkResult(SteamNetworkRegion region, SteamNetworkStat result, bool simplifiedChinese = false, JoinFailureDetail detail = JoinFailureDetail.Unknown)
	{
		try
		{
			matchCounters.RecordNetworkResult(region, result, simplifiedChinese, detail);
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] 联机统计入队失败：" + ex.GetType().Name);
		}
	}

	public static void RecordHostRoundStarted(SteamRoundContext context)
	{
		try
		{
			if (NetRuntime.IsServer && MonoSingletonT<NetManager>.Instance.IsHost() && matchCounters.RecordStart(isHost: true, context))
			{
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI($"[SteamTelemetry] Host opening snapshot queued once: players={context.StartingPlayers}, custom={context.IsCustom}, teacher={context.Teacher}, round={context.RoundId}.");
				}
				if (activeInstance != null && activeInstance.ready)
				{
					activeInstance.nextRead = Time.realtimeSinceStartup;
				}
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] Host start telemetry skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	}

	internal static void RecordYouMeInitFailure(SteamYouMeInitFailure failure)
	{
		try
		{
			if (matchCounters.RecordYouMeInitFailure(failure))
			{
				MarkOnce(SteamTelemetryEvent.YouMeInitFailed);
				MarkOnce((failure == SteamYouMeInitFailure.CpuCheck) ? SteamTelemetryEvent.YouMeInitCpuCheckFailed : SteamTelemetryEvent.YouMeInitRuntimeFailed);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] Voice initialization telemetry skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	}

	public static void RecordHostRound(SteamRoundContext context, SteamMatchOutcome outcome)
	{
		try
		{
			if (NetRuntime.IsServer && MonoSingletonT<NetManager>.Instance.IsHost() && matchCounters.Record(isHost: true, context, outcome) && DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamTelemetry] Host round queued once: floor={context.Floor}, players={context.StartingPlayers}, privateRoom={context.PrivateRoom}, lan={context.IsLan}, custom={context.IsCustom}, teacher={context.Teacher}, outcome={outcome}, round={context.RoundId}.");
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] Host match telemetry skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	}

	public static void RecordHostRoomCreated(bool privateRoom, bool isLan)
	{
		try
		{
			if (NetRuntime.IsServer && MonoSingletonT<NetManager>.Instance.IsHost())
			{
				matchCounters.RecordRoomCreated(isHost: true, Guid.NewGuid(), privateRoom, isLan);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] Room creation telemetry skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	}

	public static void FlushBeforeExit()
	{
		if (activeInstance != null)
		{
			activeInstance.TryFlushBeforeExit();
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetSession()
	{
		Pending.Clear();
		Completed.Clear();
		matchCounters = new SteamMatchCounters();
		activeInstance = null;
	}

	public static void MarkOnce(SteamTelemetryEvent milestone)
	{
		try
		{
			if (milestone >= SteamTelemetryEvent.GameEntered && (int)milestone < StatNames.Length && !Completed.Contains(milestone))
			{
				Pending.Add(milestone);
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[SteamTelemetry] Milestone skipped: " + ex.GetType().Name + ". Gameplay continues.");
		}
	}

	private void Start()
	{
		activeInstance = this;
		RunSafely(Initialize);
	}

	private void Initialize()
	{
		uint num = (actualSteamAppId = (SteamManager.Initialized ? SteamManager.GetAppIdOrLocalDefault() : 0u));
		identityIsFallback = SteamManager.UsingLocalAppIdFallback;
		enabledForApp = num != 0;
		if (!enabledForApp)
		{
			diagnosticStatus = "已禁用：Steam 未提供有效的运行 App ID";
			Debug.LogWarning("[SteamTelemetry] Disabled: Steam did not provide a valid App ID. No build-time App ID is assumed.");
			return;
		}
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamTelemetry] Recording stats for App ID {num}.");
		}
		receivedCallback = Callback<UserStatsReceived_t>.Create((UserStatsReceived_t result) =>
		{
			RunSafely(() =>
			{
				OnStatsReceived(result);
			});
		});
		storedCallback = Callback<UserStatsStored_t>.Create((UserStatsStored_t result) =>
		{
			RunSafely(() =>
			{
				OnStatsStored(result);
			});
		});
		RequestStats();
	}

	private void RequestStats()
	{
		diagnosticStatus = "正在请求个人统计";
		requesting = SteamUserStats.RequestCurrentStats();
		requestStarted = Time.realtimeSinceStartup;
		nextRead = requestStarted + 15f;
		if (!requesting)
		{
			Debug.LogWarning("[SteamTelemetry] RequestCurrentStats failed; will retry.");
		}
	}

	private void OnStatsReceived(UserStatsReceived_t result)
	{
		if (result.m_steamIDUser != SteamUser.GetSteamID())
		{
			return;
		}
		if (identityIsFallback && result.m_nGameID != 0 && result.m_nGameID <= uint.MaxValue)
		{
			actualSteamAppId = (uint)result.m_nGameID;
			ConstantDefine.STEAM_APPID = (AppId_t)actualSteamAppId;
			identityIsFallback = false;
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamTelemetry] App identity confirmed by SDK callback: {actualSteamAppId}.");
			}
		}
		if (result.m_nGameID != actualSteamAppId)
		{
			return;
		}
		requesting = false;
		ready = result.m_eResult == EResult.k_EResultOK;
		if (ready)
		{
			diagnosticStatus = "个人统计已就绪，等待打点";
			nextRead = Time.realtimeSinceStartup;
			DebugUtil.LogI("[SteamTelemetry] Personal stats ready.");
			if (!loggedStartupValues)
			{
				loggedStartupValues = true;
				nextStore = Time.realtimeSinceStartup + 5f;
				if (DebugUtil.IsLogEnabled)
				{
					List<string> list = new List<string> { $"[SteamTelemetry] Startup personal stats (App {actualSteamAppId}, before new marks):" };
					foreach (string item in AllStatNames())
					{
						list.Add(SteamUserStats.GetStat(item, out int pData) ? $"{item} = {pData}" : (item + " = 读取失败"));
					}
					DebugUtil.LogI(string.Join("\n", list));
				}
			}
		}
		if (!ready)
		{
			nextRead = Time.realtimeSinceStartup + 15f;
			diagnosticStatus = $"个人统计读取失败：{result.m_eResult}";
			Debug.LogWarning($"[SteamTelemetry] Stats read failed: {result.m_eResult}");
		}
	}

	private void Update()
	{
		if (!enabledForApp)
		{
			return;
		}
		try
		{
			Tick();
		}
		catch (Exception error)
		{
			DisableAfterException(error);
		}
	}

	private void Tick()
	{
		if (!SteamManager.Initialized)
		{
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (!ready)
		{
			if (requesting && realtimeSinceStartup - requestStarted > 60f)
			{
				requesting = false;
			}
			if (!requesting && realtimeSinceStartup >= nextRead)
			{
				RequestStats();
			}
			return;
		}
		if (realtimeSinceStartup >= nextRead)
		{
			nextRead = realtimeSinceStartup + 2f;
			ApplyPendingMarks(realtimeSinceStartup);
			ApplyMatchCounters(realtimeSinceStartup);
		}
		if (storing && realtimeSinceStartup - storeStarted > 120f)
		{
			storing = false;
			uploading.Clear();
			uploadingCounters.Clear();
			ScheduleRetry("StoreStats callback timeout");
		}
		if (!storing && (startupFlushPending || dirty.Count > 0 || matchCounters.HasDirty) && realtimeSinceStartup >= nextStore)
		{
			Store();
		}
	}

	private void ApplyPendingMarks(float now)
	{
		foreach (SteamTelemetryEvent item in new List<SteamTelemetryEvent>(Pending))
		{
			if (dirty.Contains(item))
			{
				continue;
			}
			string text = StatNames[(int)item];
			if (!SteamUserStats.GetStat(text, out int pData))
			{
				diagnosticStatus = "读取失败：" + text + "，请检查当前 App 的统计配置是否发布";
				if (reportedFailures.Add(item))
				{
					Debug.LogWarning("[SteamTelemetry] GetStat failed: " + text + ". Check published configuration; will retry.");
				}
				continue;
			}
			if (pData >= 1)
			{
				Completed.Add(item);
				Pending.Remove(item);
				diagnosticStatus = text + " 已经是 1，无需重复记录";
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI("[SteamTelemetry] Already recorded: " + text + "=1.");
				}
				continue;
			}
			if (!SteamUserStats.SetStat(text, 1))
			{
				if (reportedFailures.Add(item))
				{
					Debug.LogWarning("[SteamTelemetry] SetStat failed: " + text + "; event retained.");
				}
				continue;
			}
			reportedFailures.Remove(item);
			if (dirty.Count == 0)
			{
				nextStore = Mathf.Max(nextStore, now + 2f);
			}
			dirty.Add(item);
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI("[SteamTelemetry] Marked " + text + "; awaiting upload.");
			}
		}
	}

	private void ApplyMatchCounters(float now, bool exiting = false)
	{
		if (storing && !exiting)
		{
			return;
		}
		bool hasDirty = matchCounters.HasDirty;
		if (matchCounters.Apply((string name) => (!SteamUserStats.GetStat(name, out int pData)) ? ((int?)null) : new int?(pData), (string name, int value) => SteamUserStats.SetStat(name, value)) && !hasDirty && dirty.Count == 0)
		{
			nextStore = Mathf.Max(nextStore, now + 2f);
		}
		reportedCounterFailures.RemoveWhere((string name) => !matchCounters.Errors.ContainsKey(name));
		foreach (KeyValuePair<string, string> error in matchCounters.Errors)
		{
			if (reportedCounterFailures.Add(error.Key))
			{
				Debug.LogWarning("[SteamTelemetry] " + error.Key + ": " + error.Value + ".");
			}
		}
	}

	private void Store()
	{
		if (!SteamAchievementManager.IsStoreInFlight)
		{
			uploading.Clear();
			uploading.UnionWith(dirty);
			uploadingCounters = matchCounters.CaptureUpload();
			diagnosticStatus = "正在上传统计，等待 Steam 回调";
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamTelemetry] Submit requested: startupCacheFlush={startupFlushPending}, changedMilestones={uploading.Count}, changedMatchCounters={uploadingCounters.Count}. Gameplay does not wait.");
			}
			storeStarted = Time.realtimeSinceStartup;
			nextStore = storeStarted + 120f;
			storing = SteamUserStats.StoreStats();
			if (!storing)
			{
				uploading.Clear();
				uploadingCounters.Clear();
				ScheduleRetry("StoreStats returned false");
			}
		}
	}

	private void OnStatsStored(UserStatsStored_t result)
	{
		if (result.m_nGameID != actualSteamAppId || !storing)
		{
			return;
		}
		storing = false;
		if (result.m_eResult == EResult.k_EResultOK)
		{
			foreach (SteamTelemetryEvent item in uploading)
			{
				dirty.Remove(item);
				Pending.Remove(item);
				Completed.Add(item);
			}
			matchCounters.ConfirmUpload(uploadingCounters);
			startupFlushPending = false;
			retryDelay = 30f;
			nextStore = Mathf.Max(nextStore, storeStarted + 120f);
			diagnosticStatus = "统计上传成功，已收到 Steam 确认";
			DebugUtil.LogI("[SteamTelemetry] Stats upload confirmed.");
		}
		else
		{
			if (result.m_eResult == EResult.k_EResultInvalidParam)
			{
				dirty.Clear();
				ready = false;
				nextRead = Time.realtimeSinceStartup + 15f;
			}
			ScheduleRetry($"Stats upload failed: {result.m_eResult}");
		}
		uploading.Clear();
		uploadingCounters.Clear();
	}

	private void ScheduleRetry(string reason)
	{
		diagnosticStatus = reason + "；已保留事件等待重试";
		Debug.LogWarning("[SteamTelemetry] " + reason + "; pending events retained.");
		nextStore = Mathf.Max(nextStore, Time.realtimeSinceStartup + retryDelay);
		retryDelay = Mathf.Min(retryDelay * 2f, 300f);
	}

	[ContextMenu("读取个人和全局统计（只读）")]
	private void ReadPersonalAndGlobalDiagnostic()
	{
		if (!Application.isPlaying || !enabledForApp || !ready || !SteamManager.Initialized)
		{
			readOnlyDiagnostic = "需要在 Play 中、正确 App 身份且个人统计就绪后执行";
			Debug.LogWarning("[SteamTelemetry] " + readOnlyDiagnostic);
			return;
		}
		if (globalDiagnosticResult != null && globalDiagnosticResult.IsActive())
		{
			Debug.LogWarning("[SteamTelemetry] Global diagnostic request is already pending.");
			return;
		}
		List<string> list = new List<string> { $"App {actualSteamAppId}；个人统计（读取 Steam 本地已同步缓存）：" };
		foreach (string item in AllStatNames())
		{
			list.Add(SteamUserStats.GetStat(item, out int pData) ? $"{item} = {pData}" : (item + " = 读取失败"));
		}
		list.Add("正在请求 SDK 全局统计；此诊断不写入或重置任何数据。");
		readOnlyDiagnostic = string.Join("\n", list);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("[SteamTelemetry] Read-only diagnostic:\n" + readOnlyDiagnostic);
		}
		if (globalDiagnosticResult == null)
		{
			globalDiagnosticResult = CallResult<GlobalStatsReceived_t>.Create((GlobalStatsReceived_t result, bool failure) =>
			{
				RunSafely(() =>
				{
					OnGlobalDiagnosticReceived(result, failure);
				});
			});
		}
		SteamAPICall_t steamAPICall_t = SteamUserStats.RequestGlobalStats(0);
		if (steamAPICall_t == SteamAPICall_t.Invalid)
		{
			readOnlyDiagnostic += "\n全局统计请求未能发起。";
			Debug.LogWarning("[SteamTelemetry] RequestGlobalStats failed to start.");
		}
		else
		{
			globalDiagnosticResult.Set(steamAPICall_t);
		}
	}

	private void OnGlobalDiagnosticReceived(GlobalStatsReceived_t result, bool ioFailure)
	{
		if (ioFailure || result.m_eResult != EResult.k_EResultOK || result.m_nGameID != actualSteamAppId)
		{
			readOnlyDiagnostic += $"\nSDK 全局请求失败：App={result.m_nGameID}, result={result.m_eResult}, IO={ioFailure}";
			Debug.LogWarning("[SteamTelemetry] " + readOnlyDiagnostic);
			return;
		}
		List<string> list = new List<string> { "SDK 全局累计值（不是个人值）：" };
		foreach (string item in AllStatNames())
		{
			string text = item;
			if (item == "v2_youme_init_failed")
			{
				text = "游密语音初始化失败账号数（" + item + "）";
			}
			if (item == "v2_youme_init_failures_total")
			{
				text = "游密语音初始化失败人次（" + item + "）";
			}
			if (item == "v2_youme_init_cpu_check_failed")
			{
				text = "游密语音 CPU 兼容性检查拦截账号数（" + item + "）";
			}
			if (item == "v2_youme_init_cpu_check_failures_total")
			{
				text = "游密语音 CPU 兼容性检查拦截人次（" + item + "）";
			}
			if (item == "v2_youme_init_runtime_failed")
			{
				text = "游密语音运行时初始化失败账号数（" + item + "）";
			}
			if (item == "v2_youme_init_runtime_failures_total")
			{
				text = "游密语音运行时初始化失败人次（" + item + "）";
			}
			list.Add(SteamUserStats.GetGlobalStat(item, out long pData) ? $"{text} = {pData}" : (text + " = 读取失败（不能当作 0）"));
		}
		readOnlyDiagnostic = readOnlyDiagnostic + "\n\n" + string.Join("\n", list);
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI("[SteamTelemetry] Read-only diagnostic:\n" + readOnlyDiagnostic);
		}
	}

	private void RunSafely(Action action)
	{
		try
		{
			action();
		}
		catch (Exception error)
		{
			DisableAfterException(error);
		}
	}

	private void DisableAfterException(Exception error)
	{
		enabledForApp = false;
		ready = false;
		diagnosticStatus = "统计已暂停：" + error.GetType().Name + "；不阻止游戏或退出";
		Debug.LogWarning("[SteamTelemetry] " + diagnosticStatus);
	}

	private void TryFlushBeforeExit()
	{
		RunSafely(FlushBeforeExitCore);
	}

	private void FlushBeforeExitCore()
	{
		if (SteamAchievementManager.IsStoreInFlight || exitFlushAttempted || !enabledForApp || !ready || !SteamManager.Initialized)
		{
			return;
		}
		exitFlushAttempted = true;
		ApplyPendingMarks(Time.realtimeSinceStartup);
		ApplyMatchCounters(Time.realtimeSinceStartup, exiting: true);
		if (!storing || !dirty.SetEquals(uploading) || !matchCounters.MatchesUpload(uploadingCounters) || matchCounters.HasPending)
		{
			bool flag = SteamUserStats.StoreStats();
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[SteamTelemetry] Exit flush requested: accepted={flag}, pendingMilestones={dirty.Count}, matchCounters={matchCounters.CaptureUpload().Count}. Not waiting; remote save is NOT confirmed by this message.");
			}
		}
	}

	private void OnApplicationQuit()
	{
		if (MonoSingletonT<NetManager>.IsSingletonActive())
		{
			MonoSingletonT<NetManager>.Instance.RecordNetworkRoomEnd(SteamNetworkStat.DropNormalEnd);
		}
		TryFlushBeforeExit();
	}

	private void OnDisable()
	{
		if (activeInstance == this)
		{
			activeInstance = null;
		}
		receivedCallback?.Dispose();
		storedCallback?.Dispose();
		globalDiagnosticResult?.Dispose();
	}
}
