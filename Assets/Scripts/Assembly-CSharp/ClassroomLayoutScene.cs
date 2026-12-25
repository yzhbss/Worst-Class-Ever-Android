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

	internal static async UniTask<Scene> LoadAsync(string path, Func<bool> isCurrent)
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
					libx.Assets.UnloadScene(request);
					request = null;
					return default;
				}
				await UniTask.Yield();
			}
			if (!string.IsNullOrEmpty(request.error))
			{
				Debug.LogError("[Port] 布局场景加载失败：" + path + " : " + request.error);
				libx.Assets.UnloadScene(request);
				request = null;
				return default;
			}
			// 场景激活后再等一帧，确保场景对象可用
			await UniTask.Yield();
			if (!isCurrent())
			{
				libx.Assets.UnloadScene(request);
				request = null;
				return default;
			}

			Scene loaded = FindLoadedScene(path);
			if (!loaded.IsValid() || !loaded.isLoaded)
			{
				Debug.LogError("[Port] 布局场景加载后未找到已加载场景：" + path);
				libx.Assets.UnloadScene(request);
				request = null;
				return default;
			}
			requests[loaded.handle] = request;
			result = loaded;
			return result;
		}
		catch (Exception exception)
		{
			Debug.LogException(exception);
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
					Debug.LogWarning("[Port] 卸载布局场景请求异常: " + exception.Message);
				}
			}
		}
		if (scene.isLoaded)
		{
			UnityEngine.SceneManagement.SceneManager.UnloadSceneAsync(scene);
		}
	}
}
