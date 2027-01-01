using Mirror;

public struct HotPotState_S2C : NetworkMessage
{
	public ulong ItemUID;

	public ulong RequestUserUID;

	public bool CookedEvent;

	public bool Rejected;

	public HotPotIngredientNet State;
}
