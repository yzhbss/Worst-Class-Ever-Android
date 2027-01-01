[Scene(ESceneKind.Test)]
public class TestScene : AbstractScene
{
	protected override void OnEnter()
	{
		SingletonT<AppFacade>.Init();
		mQueue.Enqueue(new OpenLoadingUIJob(5));
		if (SceneHelper.PreSceneIsLogin())
		{
			mQueue.Enqueue(new LoadSceneJob(30));
			mQueue.Enqueue(new InitRoomDataJob(30));
			mQueue.Enqueue(new LoadPlayerModelsJob(10));
		}
		else
		{
			mQueue.Enqueue(new ClearNonPlayerUnitsJob(30));
			mQueue.Enqueue(new LoadSceneJob(30));
			mQueue.Enqueue(new LoadPlayerModelsJob(10));
		}
		mQueue.Enqueue(new LoadMainCameraJob(10));
		mQueue.Enqueue(new LoadBattleMainUIJob(10));
		mQueue.Enqueue(new CloseLoadingUIJob(5));
	}

	protected override void OnExit()
	{
	}

	protected override void OnComplete()
	{
	}
}
