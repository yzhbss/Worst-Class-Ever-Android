using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public abstract class SceneJob
{
	private float mStartTime;

	protected float mProgress;

	public bool IsDone
	{
		get
		{
			if (Failure == null)
			{
				return mProgress >= 1f;
			}
			return false;
		}
	}

	public Exception Failure { get; private set; }

	protected CancellationToken CancellationToken { get; private set; }

	protected virtual float jobTimeOutSec => 60f;

	public float Progress => mProgress * Percent;

	public float Percent { get; private set; }

	public SceneJob(int percentage)
	{
		Percent = (float)percentage / 100f;
	}

	public void Begin(SceneData data, CancellationToken cancellationToken)
	{
		CancellationToken = cancellationToken;
		mStartTime = Time.realtimeSinceStartup;
		mProgress = 0f;
		Failure = null;
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			Start(data);
		}
		catch (Exception failure)
		{
			Failure = failure;
		}
	}

	protected async UniTask RunAsync(UniTask task)
	{
		try
		{
			await task.AttachExternalCancellation(CancellationToken);
		}
		catch (OperationCanceledException) when (CancellationToken.IsCancellationRequested)
		{
		}
		catch (Exception failure)
		{
			if (!CancellationToken.IsCancellationRequested)
			{
				Failure = failure;
			}
		}
	}

	public void Tick()
	{
		if (Failure == null && !IsDone && !CancellationToken.IsCancellationRequested)
		{
			if (Time.realtimeSinceStartup - mStartTime >= jobTimeOutSec)
			{
				Failure = new TimeoutException($"场景加载任务 {GetType().Name} 超过 {jobTimeOutSec} 秒未完成。");
			}
			else
			{
				Update();
			}
		}
	}

	public abstract void Start(SceneData data);

	public abstract void Finish();

	public abstract void Update();
}
