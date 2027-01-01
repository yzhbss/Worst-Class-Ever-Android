using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

public class ObjectManager : SingletonT<ObjectManager>
{
	public delegate void OnSceneObjCreated(bool sucess, MonoObject obj);

	public static PoolDic comPools = new PoolDic();

	public static ObjectPoolDic<LogicObject> objPool = new ObjectPoolDic<LogicObject>();

	public static MonoObjectPoolDic<MonoObject> monoObjPool = new MonoObjectPoolDic<MonoObject>();

	public static async UniTask<MonoObject> Get(int id, string bundleName, Transform parent, OnSceneObjCreated actOnAwake = null, OnSceneObjCreated actOnActive = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		MonoObject mono = monoObjPool.Get(id);
		bool activated = false;
		try
		{
			if (mono == null)
			{
				GameObject gameObject = await AssetsMgr.LoadAssetAsync<GameObject>(bundleName).AttachExternalCancellation(cancellationToken);
				cancellationToken.ThrowIfCancellationRequested();
				if (gameObject == null)
				{
					DebugUtil.LogE($"Load resource failed ID:{id}, path:{bundleName}");
					actOnAwake?.Invoke(sucess: false, null);
					actOnActive?.Invoke(sucess: false, null);
					return null;
				}
				GameObject gameObject2 = Object.Instantiate(gameObject, parent, worldPositionStays: false);
				mono = gameObject2.GetComponent<MonoObject>();
				if (mono == null)
				{
					Object.Destroy(gameObject2);
					DebugUtil.LogE(bundleName + "is not Unit!!!");
					actOnAwake?.Invoke(sucess: false, null);
					actOnActive?.Invoke(sucess: false, null);
					return null;
				}
				mono.m_ID = id;
			}
			else
			{
				GameUtility.SetParent(mono.transform, parent);
			}
			cancellationToken.ThrowIfCancellationRequested();
			actOnAwake?.Invoke(sucess: true, mono);
			cancellationToken.ThrowIfCancellationRequested();
			activated = true;
			mono.SetVisible(value: true);
			cancellationToken.ThrowIfCancellationRequested();
			actOnActive?.Invoke(sucess: true, mono);
			cancellationToken.ThrowIfCancellationRequested();
			return mono;
		}
		catch
		{
			if (mono != null)
			{
				if (activated)
				{
					mono.Back();
				}
				else
				{
					mono.gameObject.SafeSetActive(isActive: false);
					PushMonoObj(mono);
				}
			}
			throw;
		}
	}

	public static void PushMonoObj(MonoObject obj)
	{
		if (!(obj == null))
		{
			GameUtility.SetParent(obj.transform, GameRoot.Inst.ObjPoolRoot);
			monoObjPool.Push(obj.m_ID, obj);
		}
	}
}
