using cfg;

public class ItemData : IUnitData
{
	public ulong ItemUID;

	public int ItemID;

	public float CurrentDurability;

	public Item GetItemCfg()
	{
		return Tables.TbItem.GetOrDefault(ItemID);
	}

	public bool IsInfiniteUse(EStudentItemUseType useType)
	{
		Item itemCfg = GetItemCfg();
		if (itemCfg == null)
		{
			return false;
		}
		return useType switch
		{
			EStudentItemUseType.Type1 => itemCfg.UseType1Duration == -1f, 
			EStudentItemUseType.Type2 => itemCfg.UseType2Duration == -1f, 
			_ => false, 
		};
	}

	protected override void OnRecycle()
	{
		ItemUID = 0uL;
		ItemID = 0;
		CurrentDurability = 0f;
	}
}
