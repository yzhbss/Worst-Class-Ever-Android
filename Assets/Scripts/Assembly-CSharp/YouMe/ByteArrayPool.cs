using System;
using System.Collections.Concurrent;

namespace YouMe
{
	public static class ByteArrayPool
	{
		private static readonly ConcurrentDictionary<int, ConcurrentBag<byte[]>> _pools = new ConcurrentDictionary<int, ConcurrentBag<byte[]>>();

		private const int MAX_RETAINED_PER_SIZE = 20;

		private const int MAX_SIZE_TO_POOL = 65536;

		public static byte[] Rent(int minSize)
		{
			if (minSize <= 0)
			{
				return Array.Empty<byte>();
			}
			if (minSize > 65536)
			{
				return new byte[minSize];
			}
			int nextPowerOfTwo = GetNextPowerOfTwo(minSize);
			if (_pools.GetOrAdd(nextPowerOfTwo, (int _) => new ConcurrentBag<byte[]>()).TryTake(out var result))
			{
				return result;
			}
			return new byte[nextPowerOfTwo];
		}

		public static void Return(byte[] array)
		{
			if (array != null && array.Length != 0 && array.Length <= 65536)
			{
				ConcurrentBag<byte[]> orAdd = _pools.GetOrAdd(array.Length, (int _) => new ConcurrentBag<byte[]>());
				if (orAdd.Count < 20)
				{
					orAdd.Add(array);
				}
			}
		}

		private static int GetNextPowerOfTwo(int v)
		{
			v--;
			v |= v >> 1;
			v |= v >> 2;
			v |= v >> 4;
			v |= v >> 8;
			v |= v >> 16;
			return v + 1;
		}
	}
}
