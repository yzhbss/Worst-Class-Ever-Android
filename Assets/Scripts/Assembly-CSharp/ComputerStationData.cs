public class ComputerStationData : IUnitData
{
	public ulong LinkedChairUID;

	public ulong SeatedPlayerUID;

	public ulong SessionOwnerUID;

	public int ForegroundAppID;

	public int PageID;

	public int SelectedIconIndex;

	public uint Revision;

	protected override void OnRecycle()
	{
		LinkedChairUID = 0uL;
		SeatedPlayerUID = 0uL;
		SessionOwnerUID = 0uL;
		ForegroundAppID = 0;
		PageID = 0;
		SelectedIconIndex = 0;
		Revision = 0u;
	}
}
