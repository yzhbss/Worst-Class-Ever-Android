[Scene(ESceneKind.Login)]
public class LoginScene : AbstractScene
{
	protected override void OnEnter()
	{
		MonoSingletonT<AudioManager>.Instance.StopAmbient();
		MonoSingletonT<AudioManager>.Instance.PlayBGM(AudioEvents.bgm_bgm);
		mQueue.Enqueue(new OpenLoadingUIJob(10));
		mQueue.Enqueue(new ClearRoomDataJob(10));
		mQueue.Enqueue(new LoadSceneJob(60));
		mQueue.Enqueue(new InitLoginJob(10));
		mQueue.Enqueue(new CloseLoadingUIJob(10));
	}

	protected override void OnExit()
	{
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Login);
	}

	protected override void OnComplete()
	{
		MonoSingletonT<AudioManager>.Instance.PlayBGM(AudioEvents.bgm_bgm);
	}
}
