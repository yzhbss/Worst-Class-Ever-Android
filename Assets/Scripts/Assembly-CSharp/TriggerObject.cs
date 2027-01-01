using System;
using UnityEngine;

public class TriggerObject : MonoObject
{
	[SerializeField]
	private ObjectModel mObjectModel;

	public bool IsEnable = true;

	public bool CheckInParent;

	[NonSerialized]
	public bool ReceivePhysicsCallbacks = true;

	private void OnTriggerEnter(Collider other)
	{
		if (!IsEnable || !ReceivePhysicsCallbacks || mObjectModel == null || mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID == null)
		{
			return;
		}
		ObjectModel component = other.GetComponent<ObjectModel>();
		if (component != null)
		{
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
			unitByUID.OnTriggerEnter(unitByUID2, other);
		}
		else if (CheckInParent)
		{
			ObjectModel componentInParent = other.GetComponentInParent<ObjectModel>();
			if (componentInParent != null)
			{
				Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID);
				unitByUID.OnTriggerEnter(unitByUID3, other);
			}
			else
			{
				unitByUID.OnTriggerEnter(other);
			}
		}
		else
		{
			unitByUID.OnTriggerEnter(other);
		}
	}

	public void OnNextFrameEnter(Collider other)
	{
		if (!IsEnable || mObjectModel == null || mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID == null)
		{
			return;
		}
		ObjectModel component = other.GetComponent<ObjectModel>();
		if (component != null)
		{
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
			unitByUID.OnTriggerEnter(unitByUID2, other);
		}
		else if (CheckInParent)
		{
			ObjectModel componentInParent = other.GetComponentInParent<ObjectModel>();
			if (componentInParent != null)
			{
				Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(componentInParent.UID);
				unitByUID.OnTriggerEnter(unitByUID3, other);
			}
			else
			{
				unitByUID.OnTriggerEnter(other);
			}
		}
		else
		{
			unitByUID.OnTriggerEnter(other);
		}
	}

	private void OnTriggerExit(Collider other)
	{
		if (!IsEnable || !ReceivePhysicsCallbacks || mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID != null)
		{
			ObjectModel component = other.GetComponent<ObjectModel>();
			if (component != null)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
				unitByUID.OnTriggerExit(unitByUID2, other);
			}
			else
			{
				unitByUID.OnTriggerExit(other);
			}
		}
	}

	private void OnTriggerStay(Collider other)
	{
		if (!IsEnable || !ReceivePhysicsCallbacks || mObjectModel == null || mObjectModel.UID == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mObjectModel.UID);
		if (unitByUID != null)
		{
			ObjectModel component = other.GetComponent<ObjectModel>();
			if (component != null)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(component.UID);
				unitByUID.OnTriggerStay(unitByUID2, other);
			}
			else
			{
				unitByUID.OnTriggerStay(other);
			}
		}
	}
}
