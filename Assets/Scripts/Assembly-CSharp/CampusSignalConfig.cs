using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusSignalConfig : AutoSyncObject
{
	[InspectorName("红灯")]
	public GameObject redLight;

	[InspectorName("绿灯")]
	public GameObject greenLight;

	[InspectorName("车辆红灯")]
	public GameObject vehicleRedLight;

	[InspectorName("车辆绿灯")]
	public GameObject vehicleGreenLight;
}
