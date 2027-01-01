using System;
using System.Runtime.InteropServices;
using System.Text;

namespace YouMe
{
	internal static class YouMeStringHelper
	{
		private const int MAX_CACHE_SIZE = 500;

		private const int MAX_CACHE_STRING_LENGTH = 64;

		private static readonly LRUCache<byte[], string> _stringCache = new LRUCache<byte[], string>(500, ByteArrayEqualityComparer.Instance);

		private static readonly object _cacheLock = new object();

		public static UnityString GetNSString(IntPtr str)
		{
			if (str == IntPtr.Zero)
			{
				return new UnityString
				{
					buffer = null,
					length = 0
				};
			}
			NativeUnityString nativeUnityString = (NativeUnityString)Marshal.PtrToStructure(str, typeof(NativeUnityString));
			if (nativeUnityString.strLen <= 0)
			{
				return new UnityString
				{
					buffer = null,
					length = 0
				};
			}
			byte[] array = ByteArrayPool.Rent(nativeUnityString.strLen);
			Marshal.Copy(nativeUnityString.strPtr, array, 0, nativeUnityString.strLen);
			return new UnityString
			{
				buffer = array,
				length = nativeUnityString.strLen
			};
		}

		public static void DestroyNSString(UnityString str)
		{
			if (str.length > 0 && str.buffer != null)
			{
				ByteArrayPool.Return(str.buffer);
			}
		}

		public static string GetStringUtf8(NativeUnityString temp, bool useCache)
		{
			if (temp.strLen <= 0)
			{
				return string.Empty;
			}
			byte[] array = ByteArrayPool.Rent(temp.strLen);
			Marshal.Copy(temp.strPtr, array, 0, temp.strLen);
			UnityString str = new UnityString
			{
				buffer = array,
				length = temp.strLen
			};
			string stringUtf = GetStringUtf8(str, useCache);
			DestroyNSString(str);
			return stringUtf;
		}

		public static string GetStringUtf8(IntPtr str, bool useCache)
		{
			UnityString nSString = GetNSString(str);
			string stringUtf = GetStringUtf8(nSString, useCache);
			DestroyNSString(nSString);
			return stringUtf;
		}

		public static string GetStringUtf8(UnityString str, bool useCache)
		{
			if (str.length <= 0)
			{
				return string.Empty;
			}
			if (!useCache || str.length > 64)
			{
				return Encoding.UTF8.GetString(str.buffer, 0, str.length);
			}
			byte[] array = new byte[str.length];
			Array.Copy(str.buffer, 0, array, 0, str.length);
			lock (_cacheLock)
			{
				if (_stringCache.TryGetValue(array, out var value))
				{
					return value;
				}
				string text = Encoding.UTF8.GetString(str.buffer, 0, str.length);
				_stringCache.Add(array, text);
				return text;
			}
		}

		public static void ResetCache()
		{
			lock (_cacheLock)
			{
				_stringCache.Clear();
			}
		}
	}
}
