using System.Collections.Generic;

namespace YouMe
{
	internal sealed class ByteArrayEqualityComparer : IEqualityComparer<byte[]>
	{
		public static readonly ByteArrayEqualityComparer Instance = new ByteArrayEqualityComparer();

		public bool Equals(byte[] x, byte[] y)
		{
			if (x == y)
			{
				return true;
			}
			if (x == null || y == null)
			{
				return false;
			}
			if (x.Length != y.Length)
			{
				return false;
			}
			for (int i = 0; i < x.Length; i++)
			{
				if (x[i] != y[i])
				{
					return false;
				}
			}
			return true;
		}

		public int GetHashCode(byte[] obj)
		{
			if (obj == null)
			{
				return 0;
			}
			int num = 17;
			for (int i = 0; i < obj.Length; i++)
			{
				num = num * 31 + obj[i];
			}
			return num;
		}
	}
}
