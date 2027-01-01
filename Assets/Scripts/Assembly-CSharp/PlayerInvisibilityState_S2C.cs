using Mirror;

public struct PlayerInvisibilityState_S2C : NetworkMessage
{
	public ulong UnitUID;

	public bool Invisible;

	public double PotionEndsAt;
}
