using System;

namespace School.Net.Serialization
{
	[AttributeUsage(AttributeTargets.Struct, Inherited = false)]
	public sealed class ValidateCustomSyncSerializationAttribute : Attribute
	{
		public Type SerializationClass { get; }

		public string WriteMethod { get; }

		public string ReadMethod { get; }

		public ValidateCustomSyncSerializationAttribute(Type serializationClass, string writeMethod, string readMethod)
		{
			SerializationClass = serializationClass;
			WriteMethod = writeMethod;
			ReadMethod = readMethod;
		}
	}
}
