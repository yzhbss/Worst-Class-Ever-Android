using System;
using System.Collections.Generic;

public class ObjectPoolDic<T> where T : IMonoBehaviour, IRecycle
{
	public Dictionary<Type, ObjectPoolT<T>> _dic;

	public ObjectPoolDic()
	{
		_dic = new Dictionary<Type, ObjectPoolT<T>>();
	}

	public T Get()
	{
		Type typeFromHandle = typeof(T);
		if (!_dic.TryGetValue(typeFromHandle, out var value))
		{
			value = new ObjectPoolT<T>();
			value.Init(500);
		}
		return value.Get();
	}

	public void Push(T v)
	{
		Type typeFromHandle = typeof(T);
		if (!_dic.TryGetValue(typeFromHandle, out var value))
		{
			value = new ObjectPoolT<T>();
			value.Init(500);
			_dic.Add(typeFromHandle, value);
		}
		value.Push(v);
	}

	public void Dispose()
	{
		foreach (ObjectPoolT<T> value in _dic.Values)
		{
			value.Dispose();
		}
		_dic = null;
	}
}
