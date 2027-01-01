using UnityEngine;

public class ColliderObject : MonoObject
{
	[SerializeField]
	private ObjectModel mObjectModel;

	private void OnCollisionEnter(Collision other)
	{
		if (mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID == null)
		{
			return;
		}
		ObjectModel component = other.transform.GetComponent<ObjectModel>();
		if (component != null)
		{
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
			unitByUID.OnCollisionEnter(unitByUID2, other);
			return;
		}
		ObjectModel componentInParent = other.transform.GetComponentInParent<ObjectModel>();
		if (componentInParent != null)
		{
			Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID);
			unitByUID.OnCollisionEnter(unitByUID3, other);
		}
		unitByUID.OnCollisionEnter(other);
	}

	private void OnCollisionExit(Collision other)
	{
		if (mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID != null)
		{
			ObjectModel component = other.transform.GetComponent<ObjectModel>();
			if (component != null)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
				unitByUID.OnCollisionExit(unitByUID2, other);
			}
			else
			{
				unitByUID.OnCollisionExit(other);
			}
		}
	}

	private void OnCollisionStay(Collision other)
	{
		if (mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID != null)
		{
			ObjectModel component = other.transform.GetComponent<ObjectModel>();
			if (component != null)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
				unitByUID.OnCollisionStay(unitByUID2, other);
			}
			else
			{
				unitByUID.OnCollisionStay(other);
			}
		}
	}
}
