public sealed class UnitUIDAllocator
{
	public uint JoinId { get; private set; }

	public uint LastSequence { get; private set; }

	public bool TryInitialize(uint joinId)
	{
		if (joinId == 0 || (JoinId != 0 && JoinId != joinId))
		{
			return false;
		}
		if (JoinId == 0)
		{
			JoinId = joinId;
			LastSequence = 1u;
		}
		return true;
	}

	public bool TryAllocate(out ulong uid)
	{
		uid = 0uL;
		if (JoinId == 0 || LastSequence == uint.MaxValue)
		{
			return false;
		}
		uid = UnitUID.Compose(JoinId, ++LastSequence);
		return true;
	}

	public void Reset()
	{
		JoinId = 0u;
		LastSequence = 0u;
	}
}
