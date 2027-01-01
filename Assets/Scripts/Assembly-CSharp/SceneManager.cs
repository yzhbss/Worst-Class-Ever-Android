using System;
using System.Collections.Generic;
using System.Reflection;
using Cinemachine;
using Cysharp.Threading.Tasks;
using UnityEngine;
using cfg;

public class SceneManager : MonoSingletonT<SceneManager>
{
	private readonly Dictionary<ESceneKind, AbstractScene> mSceneMap = new Dictionary<ESceneKind, AbstractScene>();

	private int mChangeSceneToken;

	private bool mIsSceneLoadFailed;

	private bool mIsReturningToLogin;

	private bool mIsChangingScene;

	private AbstractScene mExpressionLoadingScene;

	public static string LastError = "";

	public static string DebugStage = "";

	public CameraCtr CameraCtr;

	internal int SceneChangeVersion => mChangeSceneToken;

	internal bool IsHandlingLoadFailure
	{
		get
		{
			if (!mIsSceneLoadFailed)
			{
				return mIsReturningToLogin;
			}
			return true;
		}
	}

	public bool IsChangingScene
	{
		get
		{
			if (!mIsChangingScene)
			{
				return IsHandlingLoadFailure;
			}
			return true;
		}
	}

	public bool IsLoadingRoomScene
	{
		get
		{
			if (mIsChangingScene && !mIsSceneLoadFailed && !mIsReturningToLogin && CurrentScene != null && CurrentScene == mExpressionLoadingScene)
			{
				ESceneKind sceneKind = CurrentScene.SceneKind;
				return sceneKind == ESceneKind.Room || sceneKind == ESceneKind.Test;
			}
			return false;
		}
	}

	public AbstractScene CurrentScene { get; private set; }

	public ESceneKind PreSceneType { get; private set; }

	public Camera MainCamera
	{
		get
		{
			if (CameraCtr == null)
			{
				return null;
			}
			return CameraCtr.MainCamera;
		}
	}

	public CinemachineVirtualCamera VirtualCamera
	{
		get
		{
			if (CameraCtr == null)
			{
				return null;
			}
			return CameraCtr.VirtualCamera;
		}
	}

	public event Action SceneChanging;

	protected override void OnInit()
	{
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PrefixByMethod("OnInit", this, null);
		base.OnInit();
		Assembly[] assemblies = GameRoot.Inst.Assemblies;
		if (assemblies == null)
		{
			assemblies = AppDomain.CurrentDomain.GetAssemblies();
		}
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type[] types;
			try
			{
				types = assemblies[i].GetTypes();
			}
			catch (ReflectionTypeLoadException rtle)
			{
				types = rtle.Types;
			}
			catch (Exception ex)
			{
				continue;
			}
			if (types == null) continue;
			for (int t = 0; t < types.Length; t++)
			{
				Type type = types[t];
				if (type == null) continue;
				try
				{
					object[] customAttributes = type.GetCustomAttributes(inherit: true);
					int num = customAttributes.Length;
					for (int k = 0; k < num; k++)
					{
						if (customAttributes[k] is SceneAttribute sceneAttribute)
						{
							AbstractScene scene = Activator.CreateInstance(type) as AbstractScene;
							if (scene != null) Register(scene, sceneAttribute.SceneKind);
						}
					}
				}
				catch (Exception ex2)
				{
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("OnInit")) PortDllVm.PostfixByMethod("OnInit", this, null, null);}

	protected override void OnUpdate(float iDt)
	{
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PrefixByMethod("OnUpdate", this, new object[] { iDt });
		base.OnUpdate(iDt);
		if (CurrentScene != null)
		{
			CurrentScene.Update();
			DebugStage = CurrentScene.DebugStage;
		}
	
		if (PortDllVm.HasHookMethod("OnUpdate")) PortDllVm.PostfixByMethod("OnUpdate", this, new object[] { iDt }, null);}

	private void Register(AbstractScene scene, ESceneKind sceneKind)
	{
		if (PortDllVm.HasHookMethod("Register")) PortDllVm.PrefixByMethod("Register", this, new object[] { scene, sceneKind });
		mSceneMap.Add(sceneKind, scene);
		scene.SceneKind = sceneKind;
	
		if (PortDllVm.HasHookMethod("Register")) PortDllVm.PostfixByMethod("Register", this, new object[] { scene, sceneKind }, null);}

	public void ChangeScene(int sceneID)
	{
		if (PortDllVm.HasHookMethod("ChangeScene")) PortDllVm.PrefixByMethod("ChangeScene", this, new object[] { sceneID });
		if (IsHandlingLoadFailure)
		{
			return;
		}
		if (mIsChangingScene)
		{
			ClassroomConfig active = ClassroomConfig.Active;
			if ((object)active != null && active.IsLeavingRoom)
			{
				return;
			}
		}
		ChangeSceneAsync(sceneID).Forget();
	if (PortDllVm.HasHookMethod("ChangeScene")) PortDllVm.PostfixByMethod("ChangeScene", this, new object[] { sceneID }, null);
	}

	private async UniTaskVoid ChangeSceneAsync(int sceneID)
	{
		int token = ++mChangeSceneToken;
		mIsChangingScene = true;
		mExpressionLoadingScene = null;
		bool useFader = !IsLoadingCoverVisible();
		try
		{
			if (sceneID == 1001)
			{
				ClassroomConfig.Active?.BeginRoomExit();
			}
			SceneChanging?.Invoke();
			if (useFader)
			{
				await UIScreenFader.Instance.FadeInAsync();
			}
			if (token == mChangeSceneToken)
			{
				LastError = "";
			ChangeSceneImmediate(sceneID);
				if (useFader)
				{
					await UIScreenFader.Instance.FadeOutAsync();
				}
				else
				{
					UIScreenFader.ClearIfExists();
				}
			}
		}
		catch (Exception exception)
		{
			if (token == mChangeSceneToken)
			{
				HandleSceneLoadFailure(sceneID, "场景切换", exception);
			}
		}
	}

	private bool IsLoadingCoverVisible()
	{
		if (PortDllVm.HasHookMethod("IsLoadingCoverVisible")) PortDllVm.PrefixByMethod("IsLoadingCoverVisible", this, null);
		if (GameRoot.Inst != null)
		{
			return GameRoot.Inst.IsLoadingUIVisible;
		}
		return false;
	}

	private void ChangeSceneImmediate(int sceneID)
	{
		if (PortDllVm.HasHookMethod("ChangeSceneImmediate")) PortDllVm.PrefixByMethod("ChangeSceneImmediate", this, new object[] { sceneID });
		Scene orDefault = Tables.TbScene.GetOrDefault(sceneID);
		if (orDefault == null)
		{
			throw new InvalidOperationException($"找不到场景配置：{sceneID}");
		}
		ESceneKind sceneType = (ESceneKind)orDefault.SceneType;
		if (!mSceneMap.TryGetValue(sceneType, out var value))
		{
			throw new InvalidOperationException($"场景类型未注册：{sceneType}");
		}
		if (CurrentScene != null)
		{
			try
			{
				CurrentScene.Exit();
			}
			catch (Exception arg) when (mIsReturningToLogin)
			{
				DebugUtil.LogE($"[SceneManager]恢复登录时退出旧场景失败，继续返回登录：{arg}");
			}
			PreSceneType = CurrentScene.SceneKind;
		}
		CurrentScene = value;
		mExpressionLoadingScene = value;
		value.Enter(new SceneData(orDefault.Id, orDefault.Path));
		SingletonT<SettingManager>.Instance.ApplySettingWhenChangeScene();
	
		if (PortDllVm.HasHookMethod("ChangeSceneImmediate")) PortDllVm.PostfixByMethod("ChangeSceneImmediate", this, new object[] { sceneID }, null);}

	public void HandleSceneLoadFailure(int sceneID, string jobName, Exception exception)
	{
		if (PortDllVm.HasHookMethod("HandleSceneLoadFailure")) PortDllVm.PrefixByMethod("HandleSceneLoadFailure", this, new object[] { sceneID, jobName, exception });
		LastError = jobName + ": " + exception.GetType().Name + ": " + exception.Message;
		if (!mIsSceneLoadFailed)
		{
			DebugUtil.LogE($"[SceneManager]场景加载失败，sceneID={sceneID}，Job={jobName}：{exception}");
			if ((sceneID == 2001 || sceneID == 9999) && MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.RecordNetworkRoomLoadFailure(exception is TimeoutException);
			}
			ShowLoadFailureTip("LoadScene_Fail_Tip", mIsReturningToLogin);
		}
	
		if (PortDllVm.HasHookMethod("HandleSceneLoadFailure")) PortDllVm.PostfixByMethod("HandleSceneLoadFailure", this, new object[] { sceneID, jobName, exception }, null);}

	public void HandleRoomJoinFailure(string contentKey)
	{
		if (PortDllVm.HasHookMethod("HandleRoomJoinFailure")) PortDllVm.PrefixByMethod("HandleRoomJoinFailure", this, new object[] { contentKey });
		if (!IsHandlingLoadFailure)
		{
			ShowLoadFailureTip(contentKey);
		}
	
		if (PortDllVm.HasHookMethod("HandleRoomJoinFailure")) PortDllVm.PostfixByMethod("HandleRoomJoinFailure", this, new object[] { contentKey }, null);}

	private void ShowLoadFailureTip(string contentKey, bool recoveryFailed = false)
	{
		if (PortDllVm.HasHookMethod("ShowLoadFailureTip")) PortDllVm.PrefixByMethod("ShowLoadFailureTip", this, new object[] { contentKey });
		mIsSceneLoadFailed = true;
		mIsReturningToLogin = false;
		int version = ++mChangeSceneToken;
		CurrentScene?.StopLoading();
		UIScreenFader.ClearIfExists();
		if (recoveryFailed)
		{
			ShowRecoveryOptionsAsync(version).Forget();
		}
		else
		{
			GameUtility.ShowCommonConfirmPop(SingletonT<LocalizationMgr>.Instance.GetText(contentKey), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), Confirm, Confirm);
		}
		void Confirm()
		{
			OnConfirmReturnToLogin(version);
		}
		if (PortDllVm.HasHookMethod("ShowLoadFailureTip")) PortDllVm.PostfixByMethod("ShowLoadFailureTip", this, new object[] { contentKey }, null);
	}


	private async UniTaskVoid ShowRecoveryOptionsAsync(int version)
	{
		await UniTask.NextFrame();
		if (this == null || version != mChangeSceneToken || !mIsSceneLoadFailed)
		{
			return;
		}
		UIWindow uIWindow = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.CommonPopup);
		if (!(this == null) && version == mChangeSceneToken && mIsSceneLoadFailed && uIWindow is UICommonPopupView uICommonPopupView)
		{
			uICommonPopupView.SetInfo(SingletonT<LocalizationMgr>.Instance.GetText("UI_Mod_GameError"), SingletonT<LocalizationMgr>.Instance.GetText("UI_Menu_p_ReturnToLobby"), SingletonT<LocalizationMgr>.Instance.GetText("UI_Login_p_Quit"), () =>
			{
				OnConfirmReturnToLogin(version);
			}, () =>
			{
				QuitAfterRecoveryFailure(version);
			}, cancelOnBack: true, useLargeContent: false, requireChoice: true);
		}
	}

	private void QuitAfterRecoveryFailure(int version)
	{
		if (version == mChangeSceneToken && mIsSceneLoadFailed)
		{
			SteamTelemetry.FlushBeforeExit();
			Application.Quit();
		}
	}

	private void OnConfirmReturnToLogin(int version)
	{
		if (PortDllVm.HasHookMethod("OnConfirmReturnToLogin")) PortDllVm.PrefixByMethod("OnConfirmReturnToLogin", this, null);
		if (version == mChangeSceneToken && mIsSceneLoadFailed && !mIsReturningToLogin)
		{
			mIsSceneLoadFailed = false;
			mIsReturningToLogin = true;
			ChangeSceneAsync(1001).Forget();
		}
	
		if (PortDllVm.HasHookMethod("OnConfirmReturnToLogin")) PortDllVm.PostfixByMethod("OnConfirmReturnToLogin", this, null, null);}

	public void OnSceneLoadComplete(AbstractScene scene)
	{
		if (PortDllVm.HasHookMethod("OnSceneLoadComplete")) PortDllVm.PrefixByMethod("OnSceneLoadComplete", this, new object[] { scene });
		if (CurrentScene == scene)
		{
			ESceneKind sceneKind = scene.SceneKind;
			if ((sceneKind == ESceneKind.Room || sceneKind == ESceneKind.Test) && MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.RecordNetworkRoomReady();
			}
		}
		if (CurrentScene == scene && mExpressionLoadingScene == scene)
		{
			mIsChangingScene = false;
			mExpressionLoadingScene = null;
		}
		if (CurrentScene == scene && scene.SceneKind == ESceneKind.Login)
		{
			mIsReturningToLogin = false;
		}
	
		if (PortDllVm.HasHookMethod("OnSceneLoadComplete")) PortDllVm.PostfixByMethod("OnSceneLoadComplete", this, new object[] { scene }, null);}

	public void ChangeThreatBlurIntensity(float intensity)
	{
		if (PortDllVm.HasHookMethod("ChangeThreatBlurIntensity")) PortDllVm.PrefixByMethod("ChangeThreatBlurIntensity", this, new object[] { intensity });
		ThreatBlurFeature.Intensity = Mathf.Clamp01(intensity);
		ChangeVignetteIntensity(0f);
	
		if (PortDllVm.HasHookMethod("ChangeThreatBlurIntensity")) PortDllVm.PostfixByMethod("ChangeThreatBlurIntensity", this, new object[] { intensity }, null);}

	public void ChangeVignetteIntensity(float vignetteIntensity)
	{
		if (PortDllVm.HasHookMethod("ChangeVignetteIntensity")) PortDllVm.PrefixByMethod("ChangeVignetteIntensity", this, new object[] { vignetteIntensity });
		if (CurrentScene == null || CurrentScene.vignette == null)
		{
			return;
		}
		try
		{
			CurrentScene.vignette.intensity.overrideState = true;
			CurrentScene.vignette.intensity.value = Mathf.Clamp01(vignetteIntensity);
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	
		if (PortDllVm.HasHookMethod("ChangeVignetteIntensity")) PortDllVm.PostfixByMethod("ChangeVignetteIntensity", this, new object[] { vignetteIntensity }, null);}
}
