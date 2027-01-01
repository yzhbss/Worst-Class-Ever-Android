using UnityEngine;

[DisallowMultipleComponent]
public sealed class CampusDeliveryConfig : AutoSyncObject
{
	[InspectorName("交货范围")]
	public BoxCollider zone;

	[InspectorName("交货后返回位置")]
	public Transform shopSpawn;
}
