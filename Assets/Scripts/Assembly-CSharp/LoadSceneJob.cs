using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using libx;

public class LoadSceneJob : SceneJob
{
	private SceneAssetRequestAsync mSceneAssetRequest;

	private CancellationTokenRegistration mCancellationRegistration;

	private readonly Action onSceneLoaded;

	public LoadSceneJob(int percentage, Action onSceneLoaded = null)
		: base(percentage)
	{
		this.onSceneLoaded = onSceneLoaded;
	}

	public override void Start(SceneData data)
	{
		mProgress = 0f;
		mSceneAssetRequest = AssetsMgr.LoadSceneAsyn(data.Name);
		mCancellationRegistration = base.CancellationToken.RegisterWithoutCaptureExecutionContext(() =>
		{
			Assets.CancelScene(mSceneAssetRequest);
		});
	}

	public override void Update()
	{
		if (mSceneAssetRequest == null)
		{
			throw new InvalidOperationException("场景加载请求为空。");
		}
		if (!string.IsNullOrEmpty(mSceneAssetRequest.error))
		{
			throw new InvalidOperationException("场景资源加载失败：" + mSceneAssetRequest.error);
		}
		if (mSceneAssetRequest.isDone)
		{
			mProgress = 1f;
		}
		else
		{
			mProgress = Mathf.Min(mSceneAssetRequest.progress, 0.99f);
		}
	}

	public override void Finish()
	{
		mCancellationRegistration.Dispose();
		onSceneLoaded?.Invoke();
	}
}
