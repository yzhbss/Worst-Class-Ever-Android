using System;
using System.Collections.Generic;

public class PoolDic
{
	public Dictionary<Type, PoolT> _dic;

	private PoolT objPool;

	public PoolDic()
	{
		_dic = new Dictionary<Type, PoolT>();
	}

	public ObjectPoolT<T> GetObjPool<T>(int capacity = 100) where T : IDisposable, IRecycle, new()
	{
		Type typeFromHandle = typeof(T);
		if (!_dic.TryGetValue(typeFromHandle, out objPool))
		{
			ObjectPoolT<T> objectPoolT = new ObjectPoolT<T>();
			objectPoolT.Init(capacity);
			objectPoolT.SetFactoryFunc(() => new T());
			objPool = objectPoolT;
			_dic.Add(typeFromHandle, objPool);
		}
		return (ObjectPoolT<T>)objPool;
	}

	public T Get<T>() where T : IDisposable, IRecycle, new()
	{
		return GetObjPool<T>().Get();
	}

	public void Push<T>(T inObj) where T : IDisposable, IRecycle, new()
	{
		if (inObj != null)
		{
			GetObjPool<T>().Push(inObj);
		}
	}

	public void Dispose()
	{
		foreach (PoolT value in _dic.Values)
		{
			value.Dispose();
		}
		_dic = null;
	}
}
