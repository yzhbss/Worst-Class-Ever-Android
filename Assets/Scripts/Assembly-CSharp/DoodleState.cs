using Mirror;

public struct DoodleState : NetworkMessage
{
	public ulong boardUID;

	public ulong studentUID;

	public uint revision;

	public uint edit;

	public uint prankRound;

	public uint homeRound;

	public int homePicture;

	public byte completionPercent;

	public bool prankPage;

	public float homeFill;

	public float prankFill;

	public float npcFillPerSecond;

	public int subject;

	internal float CompletionFill => (float)(int)completionPercent / 100f;

	internal bool IsComplete(bool prank)
	{
		if (completionPercent > 0)
		{
			if (!prank)
			{
				if (homePicture != 0)
				{
					return homeFill >= CompletionFill;
				}
				return false;
			}
			if (subject != 0)
			{
				return prankFill >= CompletionFill;
			}
			return false;
		}
		return false;
	}
}
