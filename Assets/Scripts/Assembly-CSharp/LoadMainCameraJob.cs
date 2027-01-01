using System;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class LoadMainCameraJob : SceneJob
{
	private const string CAMERA_NODE_PATH = "Assets/Pack/Model/Camera/Camera_node.prefab";

	public LoadMainCameraJob(int percentage)
		: base(percentage)
	{
	}

	public override void Start(SceneData data)
	{
		RunAsync(LoadMainCamera()).Forget();
	}

	private async UniTask LoadMainCamera()
	{
		mProgress = 0f;
		GameRoot.Inst.tempCamera.gameObject.SetActive(value: false);
		GameObject gameObject = await AssetsMgr.LoadAssetAsync<GameObject>("Assets/Pack/Model/Camera/Camera_node.prefab").AttachExternalCancellation(base.CancellationToken);
		base.CancellationToken.ThrowIfCancellationRequested();
		if (gameObject == null)
		{
			throw new InvalidOperationException("主相机资源加载失败。");
		}
		AsyncInstantiateOperation<GameObject> handle = UnityEngine.Object.InstantiateAsync(gameObject);
		await handle.ToUniTask();
		GameObject[] result;
		if (base.CancellationToken.IsCancellationRequested)
		{
			if (handle.Result != null)
			{
				result = handle.Result;
				for (int i = 0; i < result.Length; i++)
				{
					UnityEngine.Object.Destroy(result[i]);
				}
			}
			base.CancellationToken.ThrowIfCancellationRequested();
		}
		result = handle.Result;
		if (result != null && result.Length > 0)
		{
			GameObject gameObject2 = handle.Result[0];
			MonoSingletonT<SceneManager>.Instance.CameraCtr = gameObject2.GetComponent<CameraCtr>();
			if (MonoSingletonT<SceneManager>.Instance.CameraCtr == null)
			{
				throw new InvalidOperationException("主相机缺少 CameraCtr 组件。");
			}
			mProgress = 1f;
			return;
		}
		throw new InvalidOperationException("主相机实例化失败。");
	}

	public override void Update()
	{
	}

	public override void Finish()
	{
	}
}
