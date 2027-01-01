using System;
using System.IO;
using Dissonance.Datastructures;
using JetBrains.Annotations;
using Mirror;

namespace Dissonance.Integrations.MirrorIgnorance
{
	internal static class DissonanceNetworkMessageExtensions
	{
		internal const int BufferLength = 1024;

		internal static readonly Dissonance.Datastructures.ConcurrentPool<byte[]> SerializationBuffers = new Dissonance.Datastructures.ConcurrentPool<byte[]>(8, () => new byte[1024]);

		public static void Serialize([NotNull] this NetworkWriter writer, DissonanceNetworkMessage value)
		{
			try
			{
				if (value.Data.Count > 1024 || value.Data.Array == null)
				{
					throw new ArgumentException("Invalid Dissonance packet buffer", "value");
				}
				writer.WriteUShort((ushort)value.Data.Count);
				writer.WriteBytes(value.Data.Array, value.Data.Offset, value.Data.Count);
			}
			finally
			{
				value.Dispose();
			}
		}

		public static DissonanceNetworkMessage Deserialize([NotNull] this NetworkReader reader)
		{
			ushort num = reader.ReadUShort();
			if (num > 1024 || num > reader.Remaining)
			{
				throw new InvalidDataException("Invalid Dissonance packet length");
			}
			byte[] array = SerializationBuffers.Get();
			try
			{
				reader.ReadBytes(array, num);
				return new DissonanceNetworkMessage
				{
					Data = new ArraySegment<byte>(array, 0, num)
				};
			}
			catch
			{
				SerializationBuffers.Put(array);
				throw;
			}
		}
	}
}
