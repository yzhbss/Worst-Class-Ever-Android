using System;
using System.Collections.Generic;
using System.Runtime.ExceptionServices;
using System.Threading;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public abstract class AbstractScene
{
	protected Queue<SceneJob> mQueue = new Queue<SceneJob>();

	private SceneJob mJob;

	private float mCurrentProgress;

	protected float mTotalProgress;

	protected bool mIsComplete;

	private CancellationTokenSource mLoadCancellation;

	private bool mHasFailed;

	public Volume sceneVolume;

	public Vignette vignette;

	public ESceneKind SceneKind { get; set; }
	public string DebugStage
	{
		get
		{
			string job = ((mJob != null) ? mJob.GetType().Name : "-");
			string fail = ((mJob != null && mJob.Failure != null) ? (" FAIL:" + mJob.Failure.GetType().Name + ":" + mJob.Failure.Message) : "");
			return job + " " + (mTotalProgress * 100f).ToString("F0") + "%" + fail;
		}
	}


	public SceneData SceneData { get; private set; }

	public void Enter(SceneData sceneData)
	{
		StopLoading();
		SceneData = sceneData;
		mCurrentProgress = 0f;
		mTotalProgress = 0f;
		mIsComplete = false;
		mHasFailed = false;
		mLoadCancellation = new CancellationTokenSource();
		OnEnter();
		mJob = mQueue.Peek();
		mJob.Begin(SceneData, mLoadCancellation.Token);
	}

	public void Exit()
	{
		StopLoading();
		try
		{
			OnExit();
		}
		finally
		{
			mTotalProgress = 0f;
			mIsComplete = false;
		}
	}

	public void StopLoading()
	{
		mHasFailed = true;
		if (mLoadCancellation != null)
		{
			mLoadCancellation.Cancel();
			mLoadCancellation.Dispose();
			mLoadCancellation = null;
		}
		mJob = null;
		mQueue.Clear();
	}

	public void Update()
	{
		if (mQueue.Count == 0 || mIsComplete || mHasFailed)
		{
			return;
		}
		try
		{
			UpdateLoading();
		}
		catch (Exception exception)
		{
			string jobName = ((mJob != null) ? mJob.GetType().Name : "场景完成回调");
			MonoSingletonT<SceneManager>.Instance.HandleSceneLoadFailure(SceneData.ID, jobName, exception);
		}
	}

	private void UpdateLoading()
	{
		if (mJob.Failure != null)
		{
			ExceptionDispatchInfo.Capture(mJob.Failure).Throw();
		}
		if (mJob.IsDone)
		{
			mCurrentProgress += mJob.Percent;
			mTotalProgress = mCurrentProgress;
			mJob.Finish();
			mQueue.Dequeue();
			if (mQueue.Count > 0)
			{
				mJob = mQueue.Peek();
				mJob.Begin(SceneData, mLoadCancellation.Token);
			}
			else
			{
				Complete();
			}
		}
		else
		{
			mJob.Tick();
			if (mJob.Failure != null)
			{
				ExceptionDispatchInfo.Capture(mJob.Failure).Throw();
			}
			mTotalProgress = mCurrentProgress + mJob.Progress;
		}
		MsgCenter.Broadcast(MsgID.SceneLoadProgress, mTotalProgress);
	}

	private void Complete()
	{
		mIsComplete = true;
		OnComplete();
		MonoSingletonT<SceneManager>.Instance.OnSceneLoadComplete(this);
	}

	protected abstract void OnEnter();

	protected abstract void OnExit();

	protected abstract void OnComplete();
}
