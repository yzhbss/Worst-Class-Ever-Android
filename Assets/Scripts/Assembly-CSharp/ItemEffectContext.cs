using UnityEngine;
using cfg;

public sealed class ItemEffectContext
{
	public Unit User { get; private set; }

	public Unit TargetUnit { get; private set; }

	public Unit HoldUnit { get; private set; }

	public GameObject TargetObject { get; private set; }

	public Vector3 TargetPosition { get; private set; }

	public ItemData Item { get; private set; }

	public Item ItemConfig { get; private set; }

	public bool IsToSelf { get; private set; }

	public int ItemID
	{
		get
		{
			if (Item == null)
			{
				return ItemConfig?.Id ?? 0;
			}
			return Item.ItemID;
		}
	}

	public ulong UserUID
	{
		get
		{
			if (User == null)
			{
				return 0uL;
			}
			return User.UID;
		}
	}

	public ulong TargetUID
	{
		get
		{
			if (TargetUnit == null)
			{
				return 0uL;
			}
			return TargetUnit.UID;
		}
	}

	public bool IsLocalUser => UserUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;

	public bool IsLocalTarget => TargetUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;

	public static ItemEffectContext FromRuntime(Unit user, ItemData item, (GameObject, Unit, Vector3) targetInfo, Unit holdUnit, bool isToSelf)
	{
		return new ItemEffectContext
		{
			User = user,
			TargetUnit = targetInfo.Item2,
			HoldUnit = holdUnit,
			TargetObject = targetInfo.Item1,
			TargetPosition = targetInfo.Item3,
			Item = item,
			ItemConfig = item?.GetItemCfg(),
			IsToSelf = isToSelf
		};
	}

	public static ItemEffectContext FromNetwork(ulong fromUID, int itemId, ulong targetUID)
	{
		Unit targetUnit = ((targetUID != 0L) ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(targetUID) : null);
		return new ItemEffectContext
		{
			User = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(fromUID),
			TargetUnit = targetUnit,
			ItemConfig = Tables.TbItem.GetOrDefault(itemId)
		};
	}
}
