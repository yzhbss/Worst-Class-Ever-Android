using System;
using System.Text;
using AOT;
using Steamworks;
using UnityEngine;

[DisallowMultipleComponent]
public class SteamManager : MonoBehaviour
{
	private static bool appIdFallbackLogged;

	protected static bool s_EverInitialized;

	protected static SteamManager s_instance;

	protected bool m_bInitialized;

	private float mLastCallbackPumpTime = -1f;

	private ulong mCallbackPumpCount;

	protected SteamAPIWarningMessageHook_t m_SteamAPIWarningMessageHook;

	public static bool UsingLocalAppIdFallback { get; private set; }

	protected static SteamManager Instance
	{
		get
		{
			if (s_instance == null)
			{
				return new GameObject("SteamManager").AddComponent<SteamManager>();
			}
			return s_instance;
		}
	}

	public static float CallbackPumpAgeSeconds
	{
		get
		{
			if (!(s_instance != null) || !(s_instance.mLastCallbackPumpTime >= 0f))
			{
				return -1f;
			}
			return Time.realtimeSinceStartup - s_instance.mLastCallbackPumpTime;
		}
	}

	public static ulong CallbackPumpCount
	{
		get
		{
			if (!(s_instance != null))
			{
				return 0uL;
			}
			return s_instance.mCallbackPumpCount;
		}
	}

	public static bool CallbackPumpActive
	{
		get
		{
			if (s_instance != null && s_instance.m_bInitialized)
			{
				return s_instance.isActiveAndEnabled;
			}
			return false;
		}
	}

	public static bool Initialized => Instance.m_bInitialized;

	public static uint GetAppIdOrLocalDefault()
	{
		try
		{
			if (s_instance != null && s_instance.m_bInitialized)
			{
				uint appId = SteamUtils.GetAppID().m_AppId;
				if (appId != 0)
				{
					UsingLocalAppIdFallback = false;
					return appId;
				}
			}
		}
		catch (Exception)
		{
		}
		UsingLocalAppIdFallback = true;
		if (!appIdFallbackLogged)
		{
			appIdFallbackLogged = true;
			Debug.LogWarning($"[SteamTelemetry] Cannot read Steam App ID; using local fallback {5175310u}. This does not change Steam's actual upload identity.");
		}
		return 5175310u;
	}

	[MonoPInvokeCallback(typeof(SteamAPIWarningMessageHook_t))]
	protected static void SteamAPIDebugTextHook(int nSeverity, StringBuilder pchDebugText)
	{
		Debug.LogWarning(pchDebugText);
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void InitOnPlayMode()
	{
		s_EverInitialized = false;
		s_instance = null;
		appIdFallbackLogged = false;
		UsingLocalAppIdFallback = false;
	}

	protected virtual void Awake()
	{
		if (s_instance != null)
		{
			UnityEngine.Object.Destroy(base.gameObject);
			return;
		}
		s_instance = this;
		if (s_EverInitialized)
		{
			throw new Exception("Tried to Initialize the SteamAPI twice in one session!");
		}
		UnityEngine.Object.DontDestroyOnLoad(base.gameObject);
		// ===== 移植补丁：移动端跳过 Steam（无客户端，避免 DllNotFound 闪退）=====
		if (Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.IPhonePlayer)
		{
			return;
		}
		if (!Packsize.Test())
		{
			Debug.LogError("[Steamworks.NET] Packsize Test returned false, the wrong version of Steamworks.NET is being run in this platform.", this);
		}
		if (!DllCheck.Test())
		{
			Debug.LogError("[Steamworks.NET] DllCheck Test returned false, One or more of the Steamworks binaries seems to be the wrong version.", this);
		}
		AppId_t appId_t = AppId_t.Invalid;
		if (uint.TryParse(Environment.GetEnvironmentVariable("SteamAppId"), out var result) && result != 0)
		{
			appId_t = (AppId_t)result;
		}
		else if (uint.TryParse(Environment.GetEnvironmentVariable("SteamGameId"), out result) && result != 0)
		{
			appId_t = (AppId_t)result;
		}
		try
		{
			if (appId_t != AppId_t.Invalid && SteamAPI.RestartAppIfNecessary(appId_t))
			{
				Debug.Log("[Steamworks.NET] Shutting down because RestartAppIfNecessary returned true. Steam will restart the application.");
				Application.Quit();
				return;
			}
		}
		catch (DllNotFoundException ex)
		{
			Debug.LogError("[Steamworks.NET] Could not load [lib]steam_api.dll/so/dylib. It's likely not in the correct location. Refer to the README for more details.\n" + ex, this);
			Application.Quit();
			return;
		}
		m_bInitialized = SteamAPI.Init();
		if (!m_bInitialized)
		{
			Debug.LogError("[Steamworks.NET] SteamAPI_Init() failed. Refer to Valve's documentation or the comment above this line for more information.", this);
			return;
		}
		uint appIdOrLocalDefault = GetAppIdOrLocalDefault();
		ConstantDefine.STEAM_APPID = (AppId_t)appIdOrLocalDefault;
		if (DebugUtil.IsLogEnabled)
		{
			DebugUtil.LogI($"[SteamTelemetry] Steam initialized: actual App ID {appIdOrLocalDefault}, launch target {appId_t.m_AppId}.");
		}
		if (GetComponent<SteamTelemetry>() == null)
		{
			base.gameObject.AddComponent<SteamTelemetry>();
		}
		MonoSingletonT<SteamLobbyManager>.Init();
		MonoSingletonT<SteamFriendsManager>.Init();
		MonoSingletonT<SteamAchievementManager>.Init();
		s_EverInitialized = true;
	}

	protected virtual void OnEnable()
	{
		if (s_instance == null)
		{
			s_instance = this;
		}
		if (m_bInitialized && m_SteamAPIWarningMessageHook == null)
		{
			m_SteamAPIWarningMessageHook = SteamAPIDebugTextHook;
			SteamClient.SetWarningMessageHook(m_SteamAPIWarningMessageHook);
		}
	}

	protected virtual void OnDestroy()
	{
		if (!(s_instance != this))
		{
			s_instance = null;
			if (m_bInitialized)
			{
				SteamAPI.Shutdown();
			}
		}
	}

	protected virtual void Update()
	{
		if (m_bInitialized)
		{
			SteamAPI.RunCallbacks();
			mLastCallbackPumpTime = Time.realtimeSinceStartup;
			mCallbackPumpCount++;
		}
	}
}
