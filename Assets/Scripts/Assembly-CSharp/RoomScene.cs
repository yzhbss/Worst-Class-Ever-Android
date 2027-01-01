using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

[Scene(ESceneKind.Room)]
public class RoomScene : AbstractScene
{
	protected override void OnEnter()
	{
		MonoSingletonT<AudioManager>.Instance.StopBGM();
		SingletonT<AppFacade>.Init();
		SyncSceneObjectUIDJob syncSceneObjectUIDJob = new SyncSceneObjectUIDJob(10);
		LoadSceneJob item = new LoadSceneJob(10, syncSceneObjectUIDJob.CollectSceneMarkers);
		mQueue.Enqueue(new OpenLoadingUIJob(5));
		if (SceneHelper.PreSceneIsLogin())
		{
			mQueue.Enqueue(item);
			mQueue.Enqueue(new InitRoomDataJob(20));
			mQueue.Enqueue(new LoadPlayerModelsJob(25));
		}
		else
		{
			mQueue.Enqueue(new ClearNonPlayerUnitsJob(5));
			mQueue.Enqueue(item);
			mQueue.Enqueue(new LoadPlayerModelsJob(40));
		}
		mQueue.Enqueue(new LoadMainCameraJob(10));
		mQueue.Enqueue(new LoadBattleMainUIJob(5));
		mQueue.Enqueue(syncSceneObjectUIDJob);
		mQueue.Enqueue(new CreateMarkUnitJob(5, syncSceneObjectUIDJob.MarkedUnits));
		mQueue.Enqueue(new CloseLoadingUIJob(5));
	}

	protected override void OnExit()
	{
		MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(0f);
	}

	protected override void OnComplete()
	{
		ThreatBlurFeature.Intensity = 0f;
		List<Volume> list = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany((GameObject root) => root.GetComponentsInChildren<Volume>(includeInactive: true))
			.ToList();
		if (!list.IsNullOrEmpty())
		{
			sceneVolume = list[0];
		}
		if (sceneVolume == null || sceneVolume.profile == null || !sceneVolume.profile.TryGet<Vignette>(out vignette) || vignette == null)
		{
			vignette = null;
		}
		else
		{
			MonoSingletonT<SceneManager>.Instance.ChangeThreatBlurIntensity(0f);
		}
	}
}
