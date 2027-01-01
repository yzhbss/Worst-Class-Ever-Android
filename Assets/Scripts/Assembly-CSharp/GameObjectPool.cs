using System;
using UnityEngine;

public class GameObjectPool<T> : ObjectPool<T> where T : Component, IRecycle
{
	public override void Push(T instance)
	{
		instance.Recycle();
		if (_pool.Count >= _capacity)
		{
			UnityEngine.Object.Destroy(instance.gameObject);
			return;
		}
		_pool.Push(instance);
		if (instance.gameObject.activeSelf)
		{
			instance.gameObject.SetActive(value: false);
		}
	}

	public override void Release(int keep = 0)
	{
		if (keep < 0 || keep > _capacity)
		{
			throw new ArgumentOutOfRangeException("keep");
		}
		if (keep != 0)
		{
			for (int num = _pool.Count - keep; num > 0; num--)
			{
				UnityEngine.Object.Destroy(_pool.Pop().gameObject);
			}
		}
		else
		{
			while (_pool.Count > 0)
			{
				UnityEngine.Object.Destroy(_pool.Pop().gameObject);
			}
		}
	}

	public override void Dispose()
	{
		while (_pool.Count > 0)
		{
			T val = _pool.Pop();
			if (val != null)
			{
				UnityEngine.Object.Destroy(val.gameObject);
			}
		}
		_pool.Clear();
	}
}
