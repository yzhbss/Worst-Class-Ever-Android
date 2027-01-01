using Cysharp.Threading.Tasks;

public class LoadPlayerModelsJob : SceneJob
{
	public LoadPlayerModelsJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(LoadModels()).Forget();
	}

	private async UniTask LoadModels()
	{
		mProgress = 0f;
		UnitManager unitManager = MonoSingletonT<UnitManager>.Instance;
		if (unitManager != null)
		{
			await unitManager.LoadPlayerModels().AttachExternalCancellation(base.CancellationToken);
			base.CancellationToken.ThrowIfCancellationRequested();
			unitManager.ResetPlayerData();
			unitManager.HideLocalPlayerMesh();
			if (NetRuntime.IsConnected && unitManager.localPlayer != null)
			{
				SteamTelemetry.MarkOnce(SteamTelemetryEvent.RoomJoined);
			}
		}
		mProgress = 1f;
	}

	public override void Update()
	{
	}

	public override void Finish()
	{
	}
}
