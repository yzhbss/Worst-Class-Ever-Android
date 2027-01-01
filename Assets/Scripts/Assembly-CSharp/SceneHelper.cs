public static class SceneHelper
{
	public static bool CurSceneIsRoom()
	{
		AbstractScene currentScene = MonoSingletonT<SceneManager>.Instance.CurrentScene;
		if (currentScene == null)
		{
			return false;
		}
		ESceneKind sceneKind = currentScene.SceneKind;
		return sceneKind == ESceneKind.Room || sceneKind == ESceneKind.Test;
	}

	public static bool CurSceneIsLogin()
	{
		AbstractScene currentScene = MonoSingletonT<SceneManager>.Instance.CurrentScene;
		if (currentScene == null)
		{
			return false;
		}
		return currentScene.SceneKind == ESceneKind.Login;
	}

	public static bool PreSceneIsLogin()
	{
		return MonoSingletonT<SceneManager>.Instance.PreSceneType == ESceneKind.Login;
	}
}
