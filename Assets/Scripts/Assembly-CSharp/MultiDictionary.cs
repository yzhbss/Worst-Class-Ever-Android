using System.Collections.Generic;

public class MultiDictionary<T, M, N> : Dictionary<T, Dictionary<M, N>>
{
	public bool TryGetDic(T t, out Dictionary<M, N> k)
	{
		return TryGetValue(t, out k);
	}

	public bool TryGetValue(T t, M m, out N n)
	{
		n = default;
		if (!TryGetValue(t, out var value))
		{
			return false;
		}
		return value.TryGetValue(m, out n);
	}

	public void Add(T t, M m, N n)
	{
		TryGetValue(t, out var value);
		if (value == null)
		{
			value = (base[t] = new Dictionary<M, N>());
		}
		value.Add(m, n);
	}

	public bool Remove(T t, M m)
	{
		TryGetValue(t, out var value);
		if (value == null || !value.Remove(m))
		{
			return false;
		}
		if (value.Count == 0)
		{
			Remove(t);
		}
		return true;
	}

	public bool ContainSubKey(T t, M m)
	{
		TryGetValue(t, out var value);
		return value?.ContainsKey(m) ?? false;
	}

	public bool ContainValue(T t, M m, N n)
	{
		TryGetValue(t, out var value);
		if (value == null)
		{
			return false;
		}
		if (!value.ContainsKey(m))
		{
			return false;
		}
		return value.ContainsValue(n);
	}

	public new void Clear()
	{
		foreach (Dictionary<M, N> value in base.Values)
		{
			value.Clear();
		}
		base.Clear();
	}
}
