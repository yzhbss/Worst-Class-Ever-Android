using Mirror;

public struct ExpressionRequest_C2S : NetworkMessage
{
	public EExpressionCommand Command { get; set; }

	public uint RequestId { get; set; }

	public uint InterruptEpoch { get; set; }

	public int ExpressionId { get; set; }

	public uint CancelThroughRequestId { get; set; }
}
