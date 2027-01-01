using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ModelComponent : UnitComponent
{
	private static readonly GameplayProbe BindMarker = new GameplayProbe("Unit.Model.Bind");

	public ObjectModel model;

	private int mLoadVersion;

	private UniTaskCompletionSource mLoadingSource;

	public bool IsModelLoaded => model != null;

	public override void Init(Unit unit)
	{
		base.Init(unit);
		mLoadVersion++;
	}

	public UniTask LoadModel(bool fromPool)
	{
		if (mLoadingSource != null)
		{
			return mLoadingSource.Task;
		}
		if (IsModelLoaded)
		{
			return UniTask.CompletedTask;
		}
		if (base.owner == null || !base.owner.isActived)
		{
			return UniTask.FromCanceled();
		}
		UniTaskCompletionSource uniTaskCompletionSource = (mLoadingSource = new UniTaskCompletionSource());
		LoadModelAsync(fromPool, uniTaskCompletionSource, ++mLoadVersion, base.owner, base.owner.UID).Forget();
		return uniTaskCompletionSource.Task;
	}

	private async UniTask LoadModelAsync(bool fromPool, UniTaskCompletionSource loadingSource, int loadVersion, Unit loadOwner, ulong ownerUID)
	{
		ObjectModel loadedModel = null;
		bool bindingStarted = false;
		bool completed = false;
		Exception failure = null;
		try
		{
			string path = loadOwner.GetData<RoleData>().UnitTable.ModelPath;
			if (!string.IsNullOrEmpty(path))
			{
				loadedModel = await MonoSingletonT<UnitManager>.Instance.LoadModel(path, fromPool);
				CheckLoadCurrent(loadVersion, loadOwner, ownerUID);
				if (loadedModel == null)
				{
					throw new InvalidOperationException($"模型加载未返回对象，path={path}，unitUID={ownerUID}");
				}
				bindingStarted = true;
				using (BindMarker.Auto(loadOwner, path))
				{
					loadOwner.BindObject(loadedModel);
				}
				CheckLoadCurrent(loadVersion, loadOwner, ownerUID);
				if (loadOwner.isPlayer)
				{
					loadOwner.RefreshBodyMesh();
				}
				CheckLoadCurrent(loadVersion, loadOwner, ownerUID);
			}
			completed = true;
		}
		catch (Exception ex)
		{
			failure = ex;
		}
		finally
		{
			try
			{
				if (!completed && loadedModel != null)
				{
					if (!bindingStarted)
					{
						UnityEngine.Object.Destroy(loadedModel.gameObject);
					}
					else if (loadOwner.UID == ownerUID && loadOwner.model == loadedModel)
					{
						try
						{
							loadOwner.DisBindObject(loadedModel);
						}
						catch
						{
							loadedModel.gameObject.SetActive(value: false);
							UnityEngine.Object.Destroy(loadedModel.gameObject);
							throw;
						}
						finally
						{
							if (model == loadedModel)
							{
								model = null;
							}
						}
					}
				}
			}
			catch (Exception ex2)
			{
				failure = ((failure == null) ? ex2 : new AggregateException(failure, ex2));
			}
			if (mLoadingSource == loadingSource)
			{
				mLoadingSource = null;
			}
			if (failure != null)
			{
				loadingSource.TrySetException(failure);
			}
			else
			{
				loadingSource.TrySetResult();
			}
		}
	}

	private void CheckLoadCurrent(int loadVersion, Unit loadOwner, ulong ownerUID)
	{
		if (loadVersion != mLoadVersion || base.owner != loadOwner || loadOwner.UID != ownerUID || !loadOwner.isActived)
		{
			throw new OperationCanceledException();
		}
	}

	private void CancelLoading()
	{
		mLoadVersion++;
		UniTaskCompletionSource uniTaskCompletionSource = mLoadingSource;
		mLoadingSource = null;
		uniTaskCompletionSource?.TrySetCanceled();
	}

	public override void OnPassive()
	{
		CancelLoading();
		base.OnPassive();
	}

	public void UnLoadModel()
	{
		CancelLoading();
		if (!(model == null))
		{
			base.owner.DisBindObject(model);
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		model = obj;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		model = null;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		model = null;
		base.owner = null;
		CancelLoading();
	}

	public void SelectModel(bool select)
	{
		if (model != null)
		{
			model.Select(select);
		}
	}
}
