public class InterectData
{
	public eCmdType cmdType;

	public eCmdType? displayCommand;

	public string desc;

	public bool useHold;

	public bool needHoldCheck;

	public float holdCheckTime;

	public string DescPre;

	public InterectData(eCmdType type, string desc, bool hold = false, bool holdCheck = false, float checkTime = 0f, string descPre = "")
	{
		cmdType = type;
		this.desc = desc;
		useHold = hold;
		needHoldCheck = holdCheck;
		holdCheckTime = checkTime;
		DescPre = descPre;
	}
}
