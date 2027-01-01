using System;
using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

internal static class ClassroomLayoutScene
{
	private static readonly HashSet<string> loadingPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private static readonly Dictionary<int, libx.SceneAssetRequestAsync> requests = new Dictionary<int, libx.SceneAssetRequestAsync>();

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	private static void RegisterLightProbeUpdates()
	{
		LightProbes.needsRetetrahedralization -= RebuildWithoutClassroom;
		LightProbes.needsRetetrahedralization += RebuildWithoutClassroom;
	}

	private static void RebuildWithoutClassroom()
	{
		if (ClassroomConfig.Active == null)
		{
			LightProbes.TetrahedralizeAsync();
		}
	}

	internal static async UniTask<Scene> LoadAsync(string path, Func<bool> isCurrent, Action<Scene> onLoaded = null)
	{
		if (!isCurrent())
		{
			return default;
		}
		while (!loadingPaths.Add(path))
		{
			await UniTask.NextFrame();
			if (!isCurrent())
			{
				return default;
			}
		}
		Scene result = default;
		libx.SceneAssetRequestAsync request = null;
		try
		{
			// 移植补丁：原实现直接 UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(path) 只能加载 Build Settings 里的场景，
			// 本工程只保留了入口场景 level0，桌椅/校车等布局场景（Assets/Pack/Scenes/LightmapScene/*.unity，
			// 在资源包 1f9068b6... 中）全部加载失败，导致教室/操场只剩墙体。
			// 改为通过 libx 先加载对应资源包及其依赖，再从包内加载附加场景。
			request = libx.Assets.LoadSceneAsync(path, true);
			if (request == null)
			{
				return default;
			}
			while (!request.isDone)
			{
				if (!isCurrent())
				{
					try { libx.Assets.UnloadScene(request); } catch { }
					request = null;
					return default;
				}
				await UniTask.Yield();
			}
			if (!string.IsNullOrEmpty(request.error))
			{
				try { libx.Assets.UnloadScene(request); } catch { }
				request = null;
				return default;
			}
			// 场景激活后再等一帧，确保场景对象可用
			await UniTask.Yield();
			if (!isCurrent())
			{
				try { libx.Assets.UnloadScene(request); } catch { }
				request = null;
				return default;
			}
			Scene loaded = FindLoadedScene(path);
			if (!loaded.IsValid() || !loaded.isLoaded)
			{
				try { libx.Assets.UnloadScene(request); } catch { }
				request = null;
				return default;
			}
			requests[loaded.handle] = request;
			result = loaded;
			onLoaded?.Invoke(result);
			return result;
		}
		catch (Exception ex)
		{
			if (onLoaded != null && !isCurrent())
			{
				Debug.LogWarning($"取消预载后场景请求结束异常：{path}，{ex}");
				if (request != null)
				{
					try { libx.Assets.UnloadScene(request); } catch { }
					request = null;
				}
				return result;
			}
			Debug.LogException(ex);
			if (request != null)
			{
				try { libx.Assets.UnloadScene(request); } catch { }
				request = null;
			}
			if (result.IsValid() && result.isLoaded)
			{
				UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(result);
			}
			return default;
		}
		finally
		{
			loadingPaths.Remove(path);
		}
	}

	private static Scene FindLoadedScene(string path)
	{
		string sceneName = Path.GetFileNameWithoutExtension(path);
		if (!string.IsNullOrEmpty(sceneName))
		{
			Scene byName = UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);
			if (byName.IsValid() && byName.isLoaded)
			{
				return byName;
			}
		}
		int count = UnityEngine.SceneManagement.SceneManager.sceneCount;
		for (int i = 0; i < count; i++)
		{
			Scene scene = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
			if (!scene.IsValid() || !scene.isLoaded) continue;
			if (string.Equals(scene.path, path, StringComparison.OrdinalIgnoreCase)
				|| (!string.IsNullOrEmpty(sceneName) && string.Equals(scene.name, sceneName, StringComparison.OrdinalIgnoreCase)))
			{
				return scene;
			}
		}
		return default;
	}

	internal static void Unload(Scene scene)
	{
		if (!scene.IsValid())
		{
			return;
		}
		libx.SceneAssetRequestAsync request;
		if (requests.TryGetValue(scene.handle, out request))
		{
			requests.Remove(scene.handle);
			if (request != null)
			{
				try
				{
					libx.Assets.UnloadScene(request);
					return;
				}
				catch (Exception exception)
				{
				}
			}
		}
		BeginUnload(scene);
	}

	internal static AsyncOperation BeginUnload(Scene scene)
	{
		if (!scene.IsValid() || !scene.isLoaded)
		{
			return null;
		}
		return UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
	}
}
