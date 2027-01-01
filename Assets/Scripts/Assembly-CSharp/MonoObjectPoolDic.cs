using System.Collections.Generic;

public class MonoObjectPoolDic<T> where T : MonoObject, IRecycle
{
	public Dictionary<int, ObjectPoolT<T>> _dic;

	public MonoObjectPoolDic()
	{
		_dic = new Dictionary<int, ObjectPoolT<T>>();
	}

	public T Get(int id)
	{
		if (!_dic.TryGetValue(id, out var value))
		{
			value = new ObjectPoolT<T>();
			value.Init(500);
		}
		return value.Get();
	}

	public void Push(int id, T v)
	{
		if (!_dic.TryGetValue(id, out var value))
		{
			value = new ObjectPoolT<T>();
			value.Init(500);
			_dic.Add(id, value);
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
