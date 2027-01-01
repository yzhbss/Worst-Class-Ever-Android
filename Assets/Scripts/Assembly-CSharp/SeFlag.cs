public class SeFlag
{
	private int miFlag;

	public SeFlag(int iFlag = 0)
	{
		miFlag = iFlag;
	}

	public bool HasFlag(int iFlag)
	{
		return (miFlag & iFlag) != 0;
	}

	public void SetFlag(int iFlag)
	{
		miFlag |= iFlag;
	}

	public void ClearFlag(int iFlag)
	{
		miFlag &= ~iFlag;
	}

	public void Clear()
	{
		miFlag = 0;
	}

	public int GetAllFlag()
	{
		return miFlag;
	}
}
