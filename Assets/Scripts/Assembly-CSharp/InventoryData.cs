public class InventoryData : IUnitData
{
	public const int MAX_INVENTORY_SLOTS = 4;

	public ItemData[] Slots { get; set; }

	public InventoryData()
	{
		Slots = new ItemData[4];
	}

	protected override void OnRecycle()
	{
		if (Slots == null)
		{
			return;
		}
		for (int i = 0; i < Slots.Length; i++)
		{
			if (Slots[i] != null)
			{
				Slots[i].Back();
				Slots[i] = null;
			}
		}
	}

	public int GetFirstEmptySlot()
	{
		for (int i = 0; i < 4; i++)
		{
			if (Slots[i] == null)
			{
				return i;
			}
		}
		return -1;
	}

	public bool IsFull()
	{
		return GetFirstEmptySlot() == -1;
	}

	public bool IsEmpty()
	{
		for (int i = 0; i < 4; i++)
		{
			if (Slots[i] != null)
			{
				return false;
			}
		}
		return true;
	}
}
