using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using libx;

public class AssetsMgr : MonoSingletonT<AssetsMgr>
{
	public static SceneAssetRequestAsync CurActiveScene;

	private ManifestRequest initRequest;

	private List<SandboxManifestRequest> sandBoxManifests;

	public static bool IsComplete
	{
		get
		{
			if (MonoSingletonT<AssetsMgr>.Instance.sandBoxManifests == null || MonoSingletonT<AssetsMgr>.Instance.sandBoxManifests.Count == 0)
			{
				if (MonoSingletonT<AssetsMgr>.Instance.initRequest != null)
				{
					return MonoSingletonT<AssetsMgr>.Instance.initRequest.isDone;
				}
				return false;
			}
			bool flag = true;
			int count = MonoSingletonT<AssetsMgr>.Instance.sandBoxManifests.Count;
			for (int i = 0; i < count; i++)
			{
				if (!MonoSingletonT<AssetsMgr>.Instance.sandBoxManifests[i].isDone)
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				flag = MonoSingletonT<AssetsMgr>.Instance.initRequest != null && MonoSingletonT<AssetsMgr>.Instance.initRequest.isDone;
			}
			return flag;
		}
	}

	protected override void OnInit()
	{
		base.OnInit();
		MonoSingletonT<AssetsMgr>.Instance.gameObject.AddComponent<Assets>();
		initRequest = Assets.Initialize();
		sandBoxManifests = Assets.LoadSandBoxManifest();
	}

	public static SceneAssetRequestAsync LoadSceneAsyn(string path, bool addictive = false, Action<AssetRequest> complete = null)
	{
		CurActiveScene = Assets.LoadSceneAsync(path, addictive);
		return CurActiveScene;
	}

	public static void UnloadScene()
	{
		if (CurActiveScene != null)
		{
			Assets.UnloadScene(CurActiveScene);
		}
	}

	public static AssetRequest Load<T>(string path, Action<AssetRequest> complete = null)
	{
		return Assets.LoadAsset(path, typeof(T), complete);
	}

	public static AssetRequest LoadAsync<T>(string path, Action<AssetRequest> complete = null)
	{
		return Assets.LoadAssetAsync(path, typeof(T), complete);
	}

	public static UniTask<T> LoadAssetAsync<T>(string path) where T : UnityEngine.Object
	{
		AssetRequest assetRequest = Assets.LoadAssetAsync(path, typeof(T));
		AutoResetUniTaskCompletionSource<T> tcs = AutoResetUniTaskCompletionSource<T>.Create();
		if (assetRequest.isDone)
		{
			tcs.TrySetResult(assetRequest.asset as T);
			return tcs.Task;
		}
		assetRequest.completed = (Action<AssetRequest>)Delegate.Combine(assetRequest.completed, (Action<AssetRequest>)((AssetRequest arq) =>
		{
			tcs.TrySetResult(arq.asset as T);
		}));
		return tcs.Task;
	}

	public static void Unload(AssetRequest asset)
	{
		Assets.UnloadAsset(asset);
	}
}
