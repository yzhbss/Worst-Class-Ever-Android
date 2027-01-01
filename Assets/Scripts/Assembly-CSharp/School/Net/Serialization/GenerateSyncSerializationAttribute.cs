using System;

namespace School.Net.Serialization
{
	[AttributeUsage(AttributeTargets.Struct, Inherited = false)]
	public sealed class GenerateSyncSerializationAttribute : Attribute
	{
		public string MethodSuffix { get; }

		public string SerializationClass { get; set; }

		public int OptionalMaskOrder { get; set; } = -1;

		public GenerateSyncSerializationAttribute(string methodSuffix)
		{
			MethodSuffix = methodSuffix;
		}
	}
}
