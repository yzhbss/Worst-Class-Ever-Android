using System;
using System.Globalization;
using System.Reflection;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using UnityEngine.Video;
using WorstClassEver.Modding;
using libx;

public class GameRoot : MonoBehaviour
{
	public static GameRoot Inst;

	public static string DebugInitStage = "启动";

	public static string DebugInitError = "";

	public string VersionID;

	public int VersionIndex;

	public Camera tempCamera;

	public PlayerSetting playerSetting;

	public RadioExerciseSetting radioExerciseSetting;

	public RoomRuleConfig RoomRuleConfig;

	[HideInInspector]
	public bool enterGame;

	[HideInInspector]
	public Transform UIRoot;

	[HideInInspector]
	public Transform SoundRoot;

	[HideInInspector]
	public Transform ObjPoolRoot;

	public LoadingUI LoadingUI;

	public bool IsAssetBundleMode;

	public VideoPlayer videoPlayer;

	[Header("启动视频")]
	[Tooltip("开启后播放片头；关闭时直接执行游戏初始化。")]
	public bool PlayStartupVideo;

	private const float StartupVideoPrepareTimeout = 10f;

	private const float StartupVideoPlaybackTimeout = 7f;

	private bool mInitStarted;

	public bool EnableLog = true;

	[Header("运行诊断（启动时生效）")]
	[SerializeField]
	[InspectorName("玩法 CPU 耗时日志")]
	[Tooltip("启用 Enable Log 后，每五秒在 Console 输出最耗时的玩法调用。Profiler 子标记可单独录制。")]
	private bool mGameplayCpuLog;

	[SerializeField]
	[InspectorName("网络质量日志")]
	[Tooltip("基础记录帧率、延迟和流量汇总；详细额外记录逐件生成、消息和位姿明细。")]
	private NetworkQualityLog.Level mNetworkQualityLog = NetworkQualityLog.Level.Basic;

	[SerializeField]
	[InspectorName("房间规则同步追踪")]
	[Tooltip("房主首次修改规则后，将编辑与广播明细写入 RoomRuleTrace 目录。")]
	private bool mTraceRoomRules;

	[SerializeField]
	[InspectorName("是否上报异常")]
	[Tooltip("发生真正的异常（含 Mirror 消息异常）时提示上报日志，Loading 显示期间也会提示；不会自动上传，关闭提示后可再次弹出。")]
	private bool mReportExceptions;

	private int mExceptionPromptState;

	private int mExceptionListenerActive;

	private UICommonPopupView mExceptionPopup;

	[Header("Debug 面板")]
	[Tooltip("允许在游戏中按 F1 打开调试面板；发行版本建议关闭。")]
	public bool AllowOpenDebugPanel;

	[Header("显示光标")]
	public bool ShowCursorMode = true;

	[Header("网络模式")]
	public ENetworkType NetworkType = ENetworkType.Local;

	[SerializeField]
	[InspectorName("全球使用 Edgegap Relay")]
	[Tooltip("开启时全球选项使用 Edgegap Relay，关闭时使用原 Steam Relay；不影响已有房间、邀请码和邀请的实际通讯线路。")]
	private bool mUseEdgegapForGlobal = true;

	[NonSerialized]
	public EGameMode GameMode = EGameMode.NewGame;

	[SerializeField]
	private GameObject mSteamMgr;

	public Assembly[] Assemblies { get; private set; }

	public bool debug_showName { get; private set; }

	public bool IsLoadingUIVisible
	{
		get
		{
			if (LoadingUI != null)
			{
				return LoadingUI.gameObject.activeInHierarchy;
			}
			return false;
		}
	}

	internal NetworkQualityLog.Level NetworkLogLevel { get; private set; }

	internal bool TraceRoomRules { get; private set; }

	public bool UseEdgegapForGlobal => mUseEdgegapForGlobal;

	public ENetworkType OriNetworkType { get; private set; }

	public bool InitComplete { get; private set; }

	internal CampusShaderWarmup CampusStartup { get; private set; }

	private void Awake()
	{
		if (PortDllVm.HasHookMethod("Awake")) PortDllVm.PrefixByMethod("Awake", this, null);
		Inst = this;
		// Android 移植：场景里 NetworkType 原为 Steam，强制改为局域网模式，避免任何 Steam 校验
		NetworkType = ENetworkType.Local;
		// 版本隔离：覆盖场景里的旧 VersionIndex 130，让旧版客户端无法进入新版本房间
		VersionIndex = PortVersion.VersionIndex;
		VersionID = PortVersion.VersionTag;
		// 发行版关闭全部诊断日志与后台采样，清理历史诊断文件
		EnableLog = false;
		mGameplayCpuLog = false;
		mTraceRoomRules = false;
		mReportExceptions = false;
		mNetworkQualityLog = NetworkQualityLog.Level.Off;
		PortVersion.CleanupDiagnosticLogs();
		ApplyDiagnosticOptions(Environment.GetCommandLineArgs());
		DebugUtil.LogAllow = false;
		GameplayPerformanceLog.Tick(false);
		if (GetComponent<RuntimeDebugPanel>() == null)
		{
			base.gameObject.AddComponent<RuntimeDebugPanel>();
		}
		NetworkQualityLog component = GetComponent<NetworkQualityLog>();
		if (component != null)
		{
			component.enabled = NetworkQualityLog.ShouldEnable();
		}
		else if (NetworkQualityLog.ShouldEnable())
		{
			base.gameObject.AddComponent<NetworkQualityLog>();
		}
		debug_showName = true;
		Assets.runtimeMode = IsAssetBundleMode;
		Application.targetFrameRate = 60;
		QualitySettings.vSyncCount = 0;
		Application.runInBackground = true;
		InputManager.ShowCursorMode = ShowCursorMode;
		Thread.CurrentThread.CurrentCulture = new CultureInfo("en");
		Thread.CurrentThread.CurrentUICulture = new CultureInfo("en");
		using (zstring.Block())
		{
		}
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		if (UIRoot == null)
		{
			UIRoot = base.transform.Find("UIRoot");
		}
		if (ObjPoolRoot == null)
		{
			ObjPoolRoot = base.transform.Find("ObjPoolRoot");
		}
		if (SoundRoot == null)
		{
			SoundRoot = base.transform.Find("SoundRoot");
		}
	
		if (PortDllVm.HasHookMethod("Awake")) PortDllVm.PostfixByMethod("Awake", this, null, null);}

	private void ApplyDiagnosticOptions(string[] arguments)
	{
		if (PortDllVm.HasHookMethod("ApplyDiagnosticOptions")) PortDllVm.PrefixByMethod("ApplyDiagnosticOptions", this, new object[] { arguments });
		// Android 移植：发行版一律关闭网络质量采样与房间规则追踪，避免后台持续写盘
		NetworkLogLevel = NetworkQualityLog.Level.Off;
		TraceRoomRules = false;
	
		if (PortDllVm.HasHookMethod("ApplyDiagnosticOptions")) PortDllVm.PostfixByMethod("ApplyDiagnosticOptions", this, new object[] { arguments }, null);}

	protected void Start()
	{
		if (PortDllVm.HasHookMethod("Start")) PortDllVm.PrefixByMethod("Start", this, null);
		StartGameAsync().Forget();
	
		if (PortDllVm.HasHookMethod("Start")) PortDllVm.PostfixByMethod("Start", this, null, null);}

	private async UniTask StartGameAsync()
	{
		CancellationToken cancellationToken = this.GetCancellationTokenOnDestroy();
		try
		{
			await PlayStartupVideoAsync(cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			await Init(cancellationToken);
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
		}
	}

	private async UniTask PlayStartupVideoAsync(CancellationToken cancellationToken)
	{
		VideoPlayer player = videoPlayer;
		if (player == null)
		{
			return;
		}
		string playbackError = null;
		bool completed = false;
		VideoPlayer.ErrorEventHandler onError = (VideoPlayer _, string message) =>
		{
			playbackError = message ?? "未知视频错误";
		};
		VideoPlayer.EventHandler onCompleted = (VideoPlayer _) =>
		{
			completed = true;
		};
		try
		{
			if (!PlayStartupVideo)
			{
				return;
			}
			if (!player.isActiveAndEnabled)
			{
				Debug.LogWarning("[启动视频] 播放器未启用，跳过片头并继续初始化。");
				return;
			}
			player.errorReceived += onError;
			player.loopPointReached += onCompleted;
			player.Prepare();
			float deadline = Time.realtimeSinceStartup + 10f;
			while (player != null && player.isActiveAndEnabled && !player.isPrepared && playbackError == null && Time.realtimeSinceStartup < deadline)
			{
				await UniTask.NextFrame(cancellationToken);
			}
			if (playbackError != null)
			{
				throw new InvalidOperationException(playbackError);
			}
			if (player == null || !player.isActiveAndEnabled || !player.isPrepared)
			{
				Debug.LogWarning("[启动视频] 准备超时或播放器不可用，跳过片头并继续初始化。");
				return;
			}
			player.Play();
			deadline = Time.realtimeSinceStartup + 7f;
			while (player != null && player.isActiveAndEnabled && !completed && playbackError == null && Time.realtimeSinceStartup < deadline)
			{
				await UniTask.NextFrame(cancellationToken);
			}
			if (playbackError != null)
			{
				throw new InvalidOperationException(playbackError);
			}
			if (!completed)
			{
				Debug.LogWarning("[启动视频] 已达到播放时限或播放器不可用，继续初始化。");
			}
		}
		catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
		{
			throw;
		}
		catch (Exception ex2)
		{
			Debug.LogWarning("[启动视频] 播放失败，跳过片头并继续初始化：" + ex2.Message);
		}
		finally
		{
			if (player != null)
			{
				player.errorReceived -= onError;
				player.loopPointReached -= onCompleted;
				try
				{
					player.Stop();
				}
				catch (Exception ex3)
				{
					Debug.LogWarning("[启动视频] 停止播放器失败：" + ex3.Message);
				}
			}
		}
	}

	private void OnEnable()
	{
		if (PortDllVm.HasHookMethod("OnEnable")) PortDllVm.PrefixByMethod("OnEnable", this, null);
		Volatile.Write(ref mExceptionListenerActive, 1);
		Application.logMessageReceivedThreaded += OnExceptionLogReceived;
		NetworkMessages.MessageException += OnMessageException;
	
		if (PortDllVm.HasHookMethod("OnEnable")) PortDllVm.PostfixByMethod("OnEnable", this, null, null);}

	private void OnDisable()
	{
		if (PortDllVm.HasHookMethod("OnDisable")) PortDllVm.PrefixByMethod("OnDisable", this, null);
		if (Inst == this)
		{
			GameplayPerformanceLog.Tick(enabled: false);
		}
		Volatile.Write(ref mExceptionListenerActive, 0);
		Application.logMessageReceivedThreaded -= OnExceptionLogReceived;
		NetworkMessages.MessageException -= OnMessageException;
		Interlocked.CompareExchange(ref mExceptionPromptState, 0, 1);
	
		if (PortDllVm.HasHookMethod("OnDisable")) PortDllVm.PostfixByMethod("OnDisable", this, null, null);}

	private void OnExceptionLogReceived(string condition, string stackTrace, LogType type)
	{
		if (PortDllVm.HasHookMethod("OnExceptionLogReceived")) PortDllVm.PrefixByMethod("OnExceptionLogReceived", this, new object[] { condition, stackTrace, type });
		if (type == LogType.Exception)
		{
			RequestExceptionPrompt();
		}
	
		if (PortDllVm.HasHookMethod("OnExceptionLogReceived")) PortDllVm.PostfixByMethod("OnExceptionLogReceived", this, new object[] { condition, stackTrace, type }, null);}

	private void OnMessageException(Exception exception)
	{
		if (PortDllVm.HasHookMethod("OnMessageException")) PortDllVm.PrefixByMethod("OnMessageException", this, new object[] { exception });
		RequestExceptionPrompt();
	
		if (PortDllVm.HasHookMethod("OnMessageException")) PortDllVm.PostfixByMethod("OnMessageException", this, new object[] { exception }, null);}

	private void RequestExceptionPrompt()
	{
		if (PortDllVm.HasHookMethod("RequestExceptionPrompt")) PortDllVm.PrefixByMethod("RequestExceptionPrompt", this, null);
		if (Volatile.Read(ref mReportExceptions) && Volatile.Read(ref mExceptionListenerActive) != 0)
		{
			Interlocked.CompareExchange(ref mExceptionPromptState, 1, 0);
		}
	
		if (PortDllVm.HasHookMethod("RequestExceptionPrompt")) PortDllVm.PostfixByMethod("RequestExceptionPrompt", this, null, null);}

	private void Update()
	{
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PrefixByMethod("Update", this, null);
		GameplayPerformanceLog.Tick(mGameplayCpuLog && DebugUtil.IsLogEnabled);
		int num = Volatile.Read(ref mExceptionPromptState);
		if (num != 0 && num != 2)
		{
			if (!mReportExceptions)
			{
				Interlocked.CompareExchange(ref mExceptionPromptState, 0, 1);
			}
			else if (num == 1 && InitComplete && !SingletonT<UIManager>.Instance.IsUIOpenOrLoading(EUIWindowType.CommonPopup) && Interlocked.CompareExchange(ref mExceptionPromptState, 2, 1) == 1)
			{
				ShowExceptionPromptAsync().Forget();
			}
		}
	
		if (PortDllVm.HasHookMethod("Update")) PortDllVm.PostfixByMethod("Update", this, null, null);}

	private async UniTask ShowExceptionPromptAsync()
	{
		bool trackingPopup = false;
		try
		{
			if (await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup, null, this.GetCancellationTokenOnDestroy()) is UICommonPopupView uICommonPopupView)
			{
				mExceptionPopup = uICommonPopupView;
				uICommonPopupView.Closed += OnExceptionPopupClosed;
				trackingPopup = true;
				uICommonPopupView.SetInfo(ModText.Get("GameError"), ModText.Get("Close"), string.Empty, null, null);
				if (!mReportExceptions || !base.isActiveAndEnabled)
				{
					uICommonPopupView.CloseWindow();
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
		}
		finally
		{
			if (!trackingPopup)
			{
				Interlocked.CompareExchange(ref mExceptionPromptState, 0, 2);
			}
		}
	}

	private void OnExceptionPopupClosed()
	{
		if (PortDllVm.HasHookMethod("OnExceptionPopupClosed")) PortDllVm.PrefixByMethod("OnExceptionPopupClosed", this, null);
		mExceptionPopup = null;
		Interlocked.CompareExchange(ref mExceptionPromptState, 0, 2);
	
		if (PortDllVm.HasHookMethod("OnExceptionPopupClosed")) PortDllVm.PostfixByMethod("OnExceptionPopupClosed", this, null, null);}

	private void UnRegiserEvent()
	{
		if (PortDllVm.HasHookMethod("UnRegiserEvent")) PortDllVm.PrefixByMethod("UnRegiserEvent", this, null);
		MsgCenter.UnRegister(50, this);
	
		if (PortDllVm.HasHookMethod("UnRegiserEvent")) PortDllVm.PostfixByMethod("UnRegiserEvent", this, null, null);}

	private void OnDestroy()
	{
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PrefixByMethod("OnDestroy", this, null);
		if (mExceptionPopup != null)
		{
			mExceptionPopup.Closed -= OnExceptionPopupClosed;
			mExceptionPopup = null;
		}
		UnRegiserEvent();
	
		if (PortDllVm.HasHookMethod("OnDestroy")) PortDllVm.PostfixByMethod("OnDestroy", this, null, null);}

	private static void SetInitStage(string stage)
	{
		if (PortDllVm.HasHookMethod("SetInitStage")) PortDllVm.PrefixByMethod("SetInitStage", null, new object[] { stage });
		DebugInitStage = stage;
	
		if (PortDllVm.HasHookMethod("SetInitStage")) PortDllVm.PostfixByMethod("SetInitStage", null, new object[] { stage }, null);}

	private static void SetInitError(string name, Exception ex)
	{
		if (PortDllVm.HasHookMethod("SetInitError")) PortDllVm.PrefixByMethod("SetInitError", null, new object[] { name, ex });
		DebugInitError = name + ": " + ex.GetType().Name + ": " + ex.Message;
	
		if (PortDllVm.HasHookMethod("SetInitError")) PortDllVm.PostfixByMethod("SetInitError", null, new object[] { name, ex }, null);}

	private static void TryStep(string name, Action action)
	{
		if (PortDllVm.HasHookMethod("TryStep")) PortDllVm.PrefixByMethod("TryStep", null, new object[] { name, action });
		SetInitStage(name);
		try
		{
			action();
		}
		catch (Exception ex)
		{
			SetInitError(name, ex);
		}
	
		if (PortDllVm.HasHookMethod("TryStep")) PortDllVm.PostfixByMethod("TryStep", null, new object[] { name, action }, null);}

	private async UniTask Init(CancellationToken token)
	{
		if (mInitStarted || InitComplete)
		{
			return;
		}
		mInitStarted = true;
		SetInitStage("准备路径");
		ObjPoolRoot = base.transform.Find("ObjPoolRoot");
		UIRoot = base.transform.Find("UIRoot");
		SoundRoot = base.transform.Find("SoundRoot");
		Assemblies = AppDomain.CurrentDomain.GetAssemblies();
		if (Application.platform == RuntimePlatform.Android)
		{
			SetInitStage("等待资源包解压");
			while (!PortBundleBootstrap.IsReady)
			{
				await UniTask.NextFrame();
			}
			libx.Assets.basePath = PortBundleBootstrap.RootDir + "/";
		}
		SetInitStage("加载资源清单");
		try
		{
			MonoSingletonT<AssetsMgr>.Init();
		}
		catch (Exception ex)
		{
			SetInitError("AssetsMgr.Init", ex);
		}
		while (!AssetsMgr.IsComplete)
		{
			await UniTask.DelayFrame(1);
		}
		SetInitStage("模组准备");
		try
		{
			await ModRuntime.PrepareAsync();
		}
		catch (Exception ex)
		{
			SetInitError("ModRuntime.PrepareAsync", ex);
		}
		SetInitStage("配置加载");
		try
		{
			SingletonT<ConfigManager>.Init();
			LoadingUI.SafeSetActive(active: true);
			await UniTask.Delay(TimeSpan.FromSeconds(0.5), ignoreTimeScale: false, PlayerLoopTiming.Update, token);
			try
			{
				MonoSingletonT<SceneManager>.Init();
				MonoSingletonT<NetManager>.Init();
				MonoSingletonT<RoomManager>.Init();
				MonoSingletonT<UpdateManager>.Init();
				MonoSingletonT<AudioManager>.Init();
				SingletonT<MsgCenter>.Init();
				MonoSingletonT<InputManager>.Init();
				SingletonT<LocalizationMgr>.Init();
				SingletonT<RoomRuleDataManager>.Init();
				SingletonT<RoomRuleDataManager>.Instance.InitData(ConfigManager.RoomRuleConfig);
			}
			catch (Exception ex)
			{
				DebugUtil.LogE(ex.ToString());
				return;
			}
			token.ThrowIfCancellationRequested();
			if (IsLoadingUIVisible)
			{
				CampusStartup = new CampusShaderWarmup();
				CampusStartup.WarmStartupAsync(token).Forget();
			}
			await UniTask.Delay(TimeSpan.FromSeconds(0.5));
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"GameMode:{GameMode}");
			}
			await ModRuntime.InitializeAsync();
		}
		catch (Exception ex)
		{
			SetInitError("ModRuntime.InitializeAsync", ex);
		}
		SetInitStage("进入登录场景");
		try
		{
			MonoSingletonT<SceneManager>.Instance.ChangeScene(1001);
		}
		catch (Exception ex)
		{
			SetInitError("ChangeScene(1001)", ex);
		}
		InitComplete = true;
	}
}
