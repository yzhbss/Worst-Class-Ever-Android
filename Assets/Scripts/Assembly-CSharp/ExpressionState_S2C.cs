using Mirror;

public struct ExpressionState_S2C : NetworkMessage
{
	public ulong UnitUID { get; set; }

	public uint Revision { get; set; }

	public uint InterruptEpoch { get; set; }

	public int ExpressionId { get; set; }

	public uint PlaybackId { get; set; }

	public uint LastRequestId { get; set; }

	public uint ReplyRequestId { get; set; }

	public bool Accepted { get; set; }
}
