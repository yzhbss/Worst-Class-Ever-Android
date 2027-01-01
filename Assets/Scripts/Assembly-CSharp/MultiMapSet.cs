using System.Collections.Generic;
using System.Linq;

public class MultiMapSet<T, K> : SortedDictionary<T, HashSet<K>>
{
	private readonly HashSet<K> Empty = new HashSet<K>();

	public new HashSet<K> this[T t]
	{
		get
		{
			TryGetValue(t, out var value);
			return value ?? Empty;
		}
	}

	public void Add(T t, K k)
	{
		TryGetValue(t, out var value);
		if (value == null)
		{
			value = new HashSet<K>();
			Add(t, value);
		}
		value.Add(k);
	}

	public bool Remove(T t, K k)
	{
		TryGetValue(t, out var value);
		if (value == null)
		{
			return false;
		}
		if (!value.Remove(k))
		{
			return false;
		}
		if (value.Count == 0)
		{
			Remove(t);
		}
		return true;
	}

	public K[] GetAll(T t)
	{
		TryGetValue(t, out var value);
		if (value == null)
		{
			return new K[0];
		}
		return value.ToArray();
	}

	public K GetOne(T t)
	{
		TryGetValue(t, out var value);
		if (value != null && value.Count > 0)
		{
			return value.FirstOrDefault();
		}
		return default;
	}

	public bool Contains(T t, K k)
	{
		TryGetValue(t, out var value);
		return value?.Contains(k) ?? false;
	}
}
