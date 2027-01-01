using System;
using System.Collections.Concurrent;
using System.Threading;

namespace YouMe
{
	internal class YouMeObjectPool<T> where T : class, new()
	{
		private readonly ConcurrentBag<T> m_pool = new ConcurrentBag<T>();

		private readonly int m_maxRetained;

		private int m_count;

		public YouMeObjectPool(int maxRetained = 100)
		{
			m_maxRetained = Math.Max(0, maxRetained);
		}

		public T Get()
		{
			if (m_pool.TryTake(out var result))
			{
				Interlocked.Decrement(ref m_count);
				return result;
			}
			return new T();
		}

		public void Return(T obj)
		{
			if (obj != null)
			{
				if (Interlocked.Increment(ref m_count) <= m_maxRetained)
				{
					m_pool.Add(obj);
				}
				else
				{
					Interlocked.Decrement(ref m_count);
				}
			}
		}
	}
}
