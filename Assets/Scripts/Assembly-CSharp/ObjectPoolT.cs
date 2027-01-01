using System;

public class ObjectPoolT<T> : ObjectPool<T> where T : IRecycle
{
	public override void Push(T instance)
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

	public override void Dispose()
	{
		_pool.Clear();
	}
}
