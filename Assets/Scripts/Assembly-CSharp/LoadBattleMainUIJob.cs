using System;
using Cysharp.Threading.Tasks;

public class LoadBattleMainUIJob : SceneJob
{
	public LoadBattleMainUIJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(LoadUI()).Forget();
	}

	private async UniTask LoadUI()
	{
		mProgress = 0f;
		UIWindow obj = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.BattleMain, null, base.CancellationToken);
		base.CancellationToken.ThrowIfCancellationRequested();
		UIBattleMainView uIBattleMainView = obj as UIBattleMainView;
		if (uIBattleMainView != null)
		{
			uIBattleMainView.ResetUIState();
			await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.PopNotice, null, base.CancellationToken);
			base.CancellationToken.ThrowIfCancellationRequested();
			mProgress = 1f;
			return;
		}
		throw new InvalidOperationException("战斗主界面加载失败。");
	}

	public override void Finish()
	{
	}

	public override void Update()
	{
	}
}
