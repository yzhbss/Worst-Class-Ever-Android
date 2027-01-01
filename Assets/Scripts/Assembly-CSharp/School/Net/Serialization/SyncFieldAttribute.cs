using System;

namespace School.Net.Serialization
{
	[AttributeUsage(AttributeTargets.Field, Inherited = false)]
	public sealed class SyncFieldAttribute : Attribute
	{
		public int Order { get; }

		public int Group { get; set; } = -1;

		public string WhenField { get; set; }

		public int WhenEquals { get; set; }

		public SyncFieldAttribute(int order)
		{
			Order = order;
		}
	}
}
