using Mirror;

public struct ConveyorItemBorn_S2C : NetworkMessage
{
	public ulong beltUID;

	public ulong unitUID;

	public int itemID;

	public float pathDistance;

	public bool useToiletFoodLogic;
}
