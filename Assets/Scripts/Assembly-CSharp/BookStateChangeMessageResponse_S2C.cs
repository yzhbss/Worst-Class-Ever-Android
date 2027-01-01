using Mirror;

public struct BookStateChangeMessageResponse_S2C : NetworkMessage
{
	public uint requestID;

	public ulong requesterUID;

	public MountingPointDataNet mount;

	public bool turnPage;

	public EBookSubject subject;

	public int page;

	public ulong bookUID;

	public ulong chairUID;

	public ulong holderUID;

	public EBookState State;
}
