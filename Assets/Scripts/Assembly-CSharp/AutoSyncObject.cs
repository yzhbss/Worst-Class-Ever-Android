public class AutoSyncObject : ObjectModel
{
	public int randomID;

	public uint syncUID;

	public void SetUidFromEditor(uint uid)
	{
		syncUID = uid;
	}
}
