using System;
using Cysharp.Threading.Tasks;

public class InitLoginJob : SceneJob
{
	public InitLoginJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(InitData()).Forget();
	}

	private async UniTask InitData()
	{
		mProgress = 0f;
		GameRoot.Inst.tempCamera.SafeSetActive(active: true);
		UIWindow obj = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Login, null, base.CancellationToken);
		base.CancellationToken.ThrowIfCancellationRequested();
		if (obj == null)
		{
			throw new InvalidOperationException("登录界面加载失败。");
		}
		await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.PopNotice, null, base.CancellationToken);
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
