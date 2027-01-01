using System.Collections.Generic;
using Mirror;

public struct ReceiveTaskResponse_S2C : NetworkMessage
{
	public List<int> taskID;
}
