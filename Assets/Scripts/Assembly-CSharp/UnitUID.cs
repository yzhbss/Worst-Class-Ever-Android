public static class UnitUID
{
	public const uint PlayerSequence = 1u;

	public static ulong Compose(uint joinId, uint sequence)
	{
		return ((ulong)joinId << 32) | sequence;
	}

	public static uint GetJoinId(ulong uid)
	{
		return (uint)(uid >> 32);
	}

	public static uint GetSequence(ulong uid)
	{
		return (uint)(uid & 0xFFFFFFFFu);
	}

	public static bool TryNextJoinId(ref uint lastJoinId, out uint joinId)
	{
		joinId = 0u;
		if (lastJoinId == uint.MaxValue)
		{
			return false;
		}
		joinId = ++lastJoinId;
		return true;
	}
}
