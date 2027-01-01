using System;

namespace School.Net.Serialization
{
	[AttributeUsage(AttributeTargets.Struct, AllowMultiple = true, Inherited = false)]
	public sealed class SyncGroupAttribute : Attribute
	{
		public int Bit { get; }

		public ESyncGroupMode Mode { get; set; }

		public SyncGroupAttribute(int bit)
		{
			Bit = bit;
		}
	}
}
