public interface INetMessageHandler
{
	void RegisterClientMessageHandlers();

	void UnRegisterClientMessageHandlers();

	void RegisterServerMessageHandlers();

	void UnRegisterServerMessageHandlers();
}
