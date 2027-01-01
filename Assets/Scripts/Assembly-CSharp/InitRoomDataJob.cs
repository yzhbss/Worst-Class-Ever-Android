using Cysharp.Threading.Tasks;

public class InitRoomDataJob : SceneJob
{
	public InitRoomDataJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(CreateRoomPlayers()).Forget();
	}

	private async UniTask CreateRoomPlayers()
	{
		mProgress = 0f;
		MonoSingletonT<NetManager>.Instance?.SetRoomStarted(started: false);
		MonoSingletonT<RoomManager>.Instance.CreateRoomPlayers();
		while (!MonoSingletonT<RoomManager>.Instance.CreatePlayersComplete)
		{
			await UniTask.DelayFrame(1, PlayerLoopTiming.Update, base.CancellationToken);
		}
		base.CancellationToken.ThrowIfCancellationRequested();
		mProgress = 1f;
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}
}
