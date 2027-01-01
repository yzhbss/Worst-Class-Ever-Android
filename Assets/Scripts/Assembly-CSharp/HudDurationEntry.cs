public struct HudDurationEntry
{
	public HudDurationKind Kind;

	public int ID;

	public string Title;

	public double Remaining;

	public double Duration;

	public double AcquiredAt;

	public double EndsAt;

	public (HudDurationKind Kind, int ID) Key => (Kind: Kind, ID: ID);
}
