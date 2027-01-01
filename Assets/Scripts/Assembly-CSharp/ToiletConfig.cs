using UnityEngine;

public class ToiletConfig : MonoBehaviour
{
	[Tooltip("本隔间马桶的 ObjectModel。")]
	public ObjectModel toiletObject;

	[Tooltip("本隔间门的 ObjectModel。")]
	public ObjectModel doorObject;

	[Tooltip("本隔间抽屉的 ObjectModel。")]
	public ObjectModel drawerUnit;

	[Min(0f)]
	[Tooltip("消耗后剩余道具不超过这个数量时，补一件。")]
	public int refillRemainingThreshold;

	public Unit GetToiletUnit()
	{
		if (!(toiletObject == null))
		{
			return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(toiletObject.UID);
		}
		return null;
	}

	public Unit GetDrawerUnit()
	{
		if (!(drawerUnit == null))
		{
			return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(drawerUnit.UID);
		}
		return null;
	}

	public ToiletDoorComponent GetDoor()
	{
		if (!(doorObject == null))
		{
			return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(doorObject.UID)?.GetComponent<ToiletDoorComponent>();
		}
		return null;
	}
}
