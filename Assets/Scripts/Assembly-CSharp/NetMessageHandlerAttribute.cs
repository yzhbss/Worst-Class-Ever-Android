using System;

[AttributeUsage(AttributeTargets.Class)]
public class NetMessageHandlerAttribute : Attribute
{
	public ENetMessageHandlerType HandlerType { get; }

	public NetMessageHandlerAttribute(ENetMessageHandlerType handlerType)
	{
		HandlerType = handlerType;
	}
}
