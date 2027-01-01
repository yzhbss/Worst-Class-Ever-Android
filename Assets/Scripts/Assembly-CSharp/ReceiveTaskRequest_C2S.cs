using System.Collections.Generic;
using Mirror;

public struct ReceiveTaskRequest_C2S : NetworkMessage
{
	public List<int> taskID;
}
