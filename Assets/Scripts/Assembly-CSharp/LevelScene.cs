[Scene(ESceneKind.Level)]
public class LevelScene : AbstractScene
{
	protected override void OnEnter()
	{
		mQueue.Enqueue(new OpenLoadingUIJob(5));
		mQueue.Enqueue(new ClearNonPlayerUnitsJob(5));
		mQueue.Enqueue(new LoadSceneJob(20));
		mQueue.Enqueue(new LoadPlayerModelsJob(30));
		mQueue.Enqueue(new LoadMainCameraJob(30));
		mQueue.Enqueue(new LoadBattleMainUIJob(5));
		mQueue.Enqueue(new CloseLoadingUIJob(5));
	}

	protected override void OnExit()
	{
	}

	protected override void OnComplete()
	{
	}
}
