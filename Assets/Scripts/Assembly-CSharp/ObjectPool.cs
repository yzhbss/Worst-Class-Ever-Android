using System;
using System.Collections.Generic;
using UnityEngine;

public class ObjectPool<T> : PoolT where T : IRecycle
{
	protected readonly Stack<T> _pool;

	protected int _capacity;

	protected Func<T> _factoryMethod;

	public ObjectPool()
	{
		_pool = new Stack<T>(_capacity);
	}

	public override void Init(int capacity)
	{
		_capacity = capacity;
	}

	public void SetFactoryFunc(Func<T> func)
	{
		_factoryMethod = func;
	}

	public T Get()
	{
		if (_pool.Count > 0)
		{
			return _pool.Pop();
		}
		return CreateInstance();
	}

	public virtual void Push(T instance)
	{
		instance.Recycle();
		if (_pool.Count < _capacity)
		{
			_pool.Push(instance);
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
				_pool.Pop();
			}
		}
		else
		{
			while (_pool.Count > 0)
			{
				_pool.Pop();
			}
		}
	}

	public override void Populate(int amount)
	{
		amount = Mathf.Min(amount, _capacity - 1);
		while (amount > _pool.Count)
		{
			_pool.Push(CreateInstance());
		}
	}

	private T CreateInstance()
	{
		if (_factoryMethod != null)
		{
			return _factoryMethod();
		}
		return default;
	}

	public override void Dispose()
	{
		_pool.Clear();
	}
}
