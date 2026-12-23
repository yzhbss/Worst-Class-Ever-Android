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

	private ShaderVariantCollection mSVC;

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

	private void Awake()
	{
		Inst = this;
		// Android 移植：场景里 NetworkType 原为 Steam，强制改为局域网模式，避免任何 Steam 校验
		NetworkType = ENetworkType.Local;
		ApplyDiagnosticOptions(Environment.GetCommandLineArgs());
		DebugUtil.LogAllow = EnableLog;
		GameplayPerformanceLog.Tick(mGameplayCpuLog && DebugUtil.IsLogEnabled);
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
	}

	private void ApplyDiagnosticOptions(string[] arguments)
	{
		NetworkLogLevel = mNetworkQualityLog;
		TraceRoomRules = mTraceRoomRules;
		for (int i = 0; i < arguments.Length; i++)
		{
			switch (arguments[i])
			{
			case "--network-log=off":
				NetworkLogLevel = NetworkQualityLog.Level.Off;
				break;
			case "--network-log=basic":
				NetworkLogLevel = NetworkQualityLog.Level.Basic;
				break;
			case "--network-log=detailed":
				NetworkLogLevel = NetworkQualityLog.Level.Detailed;
				break;
			case "--room-rule-trace=on":
				TraceRoomRules = true;
				break;
			case "--room-rule-trace=off":
				TraceRoomRules = false;
				break;
			}
		}
	}

	protected void Start()
	{
		StartGameAsync().Forget();
	}

	private async UniTask StartGameAsync()
	{
		CancellationToken cancellationToken = this.GetCancellationTokenOnDestroy();
		try
		{
			await PlayStartupVideoAsync(cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
			await Init();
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
		Volatile.Write(ref mExceptionListenerActive, 1);
		Application.logMessageReceivedThreaded += OnExceptionLogReceived;
		NetworkMessages.MessageException += OnMessageException;
	}

	private void OnDisable()
	{
		if (Inst == this)
		{
			GameplayPerformanceLog.Tick(enabled: false);
		}
		Volatile.Write(ref mExceptionListenerActive, 0);
		Application.logMessageReceivedThreaded -= OnExceptionLogReceived;
		NetworkMessages.MessageException -= OnMessageException;
		Interlocked.CompareExchange(ref mExceptionPromptState, 0, 1);
	}

	private void OnExceptionLogReceived(string condition, string stackTrace, LogType type)
	{
		if (type == LogType.Exception)
		{
			RequestExceptionPrompt();
		}
	}

	private void OnMessageException(Exception exception)
	{
		RequestExceptionPrompt();
	}

	private void RequestExceptionPrompt()
	{
		if (Volatile.Read(ref mReportExceptions) && Volatile.Read(ref mExceptionListenerActive) != 0)
		{
			Interlocked.CompareExchange(ref mExceptionPromptState, 1, 0);
		}
	}

	private void Update()
	{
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
	}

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
		mExceptionPopup = null;
		Interlocked.CompareExchange(ref mExceptionPromptState, 0, 2);
	}

	private void UnRegiserEvent()
	{
		MsgCenter.UnRegister(50, this);
	}

	private void OnDestroy()
	{
		if (mExceptionPopup != null)
		{
			mExceptionPopup.Closed -= OnExceptionPopupClosed;
			mExceptionPopup = null;
		}
		UnRegiserEvent();
	}

	private static void SetInitStage(string stage)
	{
		DebugInitStage = stage;
	}

	private static void SetInitError(string name, Exception ex)
	{
		DebugInitError = name + ": " + ex.GetType().Name + ": " + ex.Message;
		Debug.LogWarning("[Port] 初始化步骤失败（继续）: " + DebugInitError + "\n" + ex.StackTrace);
	}

	private static void TryStep(string name, Action action)
	{
		SetInitStage(name);
		try
		{
			action();
		}
		catch (Exception ex)
		{
			SetInitError(name, ex);
		}
	}

	private async UniTask Init()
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
		}
		catch (Exception ex)
		{
			SetInitError("ConfigManager.Init", ex);
		}
		LoadingUI.SafeSetActive(active: true);
		await UniTask.Delay(TimeSpan.FromSeconds(0.5));
		TryStep("初始化 SceneManager", delegate
		{
			MonoSingletonT<SceneManager>.Init();
		});
		TryStep("初始化 NetManager", delegate
		{
			MonoSingletonT<NetManager>.Init();
		});
		TryStep("初始化 RoomManager", delegate
		{
			MonoSingletonT<RoomManager>.Init();
		});
		TryStep("初始化 UpdateManager", delegate
		{
			MonoSingletonT<UpdateManager>.Init();
		});
		TryStep("初始化 AudioManager", delegate
		{
			MonoSingletonT<AudioManager>.Init();
		});
		TryStep("初始化 MsgCenter", delegate
		{
			SingletonT<MsgCenter>.Init();
		});
		TryStep("初始化 InputManager", delegate
		{
			MonoSingletonT<InputManager>.Init();
		});
		TryStep("初始化 LocalizationMgr", delegate
		{
			SingletonT<LocalizationMgr>.Init();
		});
		TryStep("初始化 RoomRuleDataManager", delegate
		{
			SingletonT<RoomRuleDataManager>.Init();
		});
		TryStep("初始化 RoomRuleData", delegate
		{
			SingletonT<RoomRuleDataManager>.Instance.InitData(ConfigManager.RoomRuleConfig);
		});
		await UniTask.Delay(TimeSpan.FromSeconds(0.5));
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"GameMode:{GameMode}");
		}
		SetInitStage("模组初始化");
		try
		{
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

	private async UniTask WarmUpSVC()
	{
		mSVC = await AssetsMgr.LoadAssetAsync<ShaderVariantCollection>("Assets/Pack/Shader/MyShaderVariants.shadervariants");
		if (mSVC != null)
		{
			mSVC.WarmUp();
		}
	}
}
