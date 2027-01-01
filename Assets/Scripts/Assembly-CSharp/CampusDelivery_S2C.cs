using Mirror;

public struct CampusDelivery_S2C : NetworkMessage
{
	public UnitTeleportPositionMessageResponse_S2C teleport;

	public CampusDeliveryItem[] items;

	public float score;

	public bool studentVictory;
}
