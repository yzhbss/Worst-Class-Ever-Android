using Mirror;

public struct BookStateChangeMessageRequest_C2S : NetworkMessage
{
	public uint requestID;

	public bool turnPage;

	public int expectedPage;

	public ulong bookUID;

	public ulong chairUID;

	public ulong userUID;

	public bool isHeld;

	public EBookState State;
}
