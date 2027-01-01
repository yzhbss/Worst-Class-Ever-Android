using System;
using Cysharp.Threading.Tasks;

public class CloseLoadingUIJob : SceneJob
{
	public CloseLoadingUIJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(CloseAsync()).Forget();
	}

	private async UniTask CloseAsync()
	{
		await UniTask.Delay(TimeSpan.FromSeconds(1.0), DelayType.Realtime, PlayerLoopTiming.Update, base.CancellationToken);
		GameRoot.Inst.LoadingUI?.SafeSetActive(active: false);
		mProgress = 1f;
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}
}
