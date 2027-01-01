using UnityEngine;

internal static class DroneCombat
{
	public static DroneComponent GetDrone(Collider collider)
	{
		ObjectModel objectModel = ((collider != null) ? collider.GetComponentInParent<ObjectModel>() : null);
		DroneComponent droneComponent = ((!(objectModel != null)) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID)?.GetComponent<DroneComponent>());
		if (droneComponent == null || !droneComponent.IsFlying || !(droneComponent.Hull == collider))
		{
			return null;
		}
		return droneComponent;
	}
}
