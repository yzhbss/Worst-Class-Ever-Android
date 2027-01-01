using cfg;

public class RoleData : IUnitData
{
	public cfg.Unit UnitTable;

	public UnitDataNet NetData;

	public string PlayerID;

	protected override void OnRecycle()
	{
		UnitTable = null;
		NetData = default;
		PlayerID = null;
	}
}
