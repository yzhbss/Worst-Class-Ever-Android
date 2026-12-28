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

	public bool IsChangingScene
	{
		get
		{
			if (!mIsChangingScene && !mIsSceneLoadFailed)
			{
				return mIsReturningToLogin;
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
	}

	protected override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (CurrentScene != null)
		{
			CurrentScene.Update();
			DebugStage = CurrentScene.DebugStage;
		}
	}

	private void Register(AbstractScene scene, ESceneKind sceneKind)
	{
		mSceneMap.Add(sceneKind, scene);
		scene.SceneKind = sceneKind;
	}

	public void ChangeScene(int sceneID)
	{
		if (!mIsSceneLoadFailed && !mIsReturningToLogin)
		{
			ChangeSceneAsync(sceneID).Forget();
		}
	}

	private async UniTaskVoid ChangeSceneAsync(int sceneID)
	{
		int token = ++mChangeSceneToken;
		mIsChangingScene = true;
		mExpressionLoadingScene = null;
		bool useFader = !IsLoadingCoverVisible();
		try
		{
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
		if (GameRoot.Inst != null)
		{
			return GameRoot.Inst.IsLoadingUIVisible;
		}
		return false;
	}

	private void ChangeSceneImmediate(int sceneID)
	{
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
	}

	public void HandleSceneLoadFailure(int sceneID, string jobName, Exception exception)
	{
		LastError = jobName + ": " + exception.GetType().Name + ": " + exception.Message;
		if (!mIsSceneLoadFailed)
		{
			DebugUtil.LogE($"[SceneManager]场景加载失败，sceneID={sceneID}，Job={jobName}：{exception}");
			if ((sceneID == 2001 || sceneID == 9999) && MonoSingletonT<NetManager>.IsSingletonActive())
			{
				MonoSingletonT<NetManager>.Instance.RecordNetworkRoomLoadFailure(exception is TimeoutException);
			}
			ShowLoadFailureTip("LoadScene_Fail_Tip");
		}
	}

	public void HandleRoomJoinFailure(string contentKey)
	{
		if (!mIsSceneLoadFailed && !mIsReturningToLogin)
		{
			ShowLoadFailureTip(contentKey);
		}
	}

	private void ShowLoadFailureTip(string contentKey)
	{
		mIsSceneLoadFailed = true;
		mIsReturningToLogin = false;
		mChangeSceneToken++;
		CurrentScene?.StopLoading();
		UIScreenFader.ClearIfExists();
		GameUtility.ShowCommonConfirmPop(SingletonT<LocalizationMgr>.Instance.GetText(contentKey), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton1"), SingletonT<LocalizationMgr>.Instance.GetText("CanNotConnectTipsConfirmButton2"), OnConfirmReturnToLogin, OnConfirmReturnToLogin);
	}

	private void OnConfirmReturnToLogin()
	{
		if (mIsSceneLoadFailed && !mIsReturningToLogin)
		{
			mIsSceneLoadFailed = false;
			mIsReturningToLogin = true;
			ChangeSceneAsync(1001).Forget();
		}
	}

	public void OnSceneLoadComplete(AbstractScene scene)
	{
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
	}

	public void ChangeThreatBlurIntensity(float intensity)
	{
		ThreatBlurFeature.Intensity = Mathf.Clamp01(intensity);
		ChangeVignetteIntensity(0f);
	}

	public void ChangeVignetteIntensity(float vignetteIntensity)
	{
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
	}
}
