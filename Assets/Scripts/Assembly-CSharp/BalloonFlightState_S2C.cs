using Mirror;
using School.Net.Serialization;

[GenerateSyncSerialization("BalloonFlightState", SerializationClass = "BalloonMessageSerialization")]
public struct BalloonFlightState_S2C : NetworkMessage
{
	[SyncField(0)]
	public ulong balloonUID;

	[SyncField(1)]
	public uint sequence;

	[SyncField(2)]
	public float elapsed;

	[SyncField(3)]
	public float sentOffset;

	public double GetSentAt(double launchSentAt)
	{
		return launchSentAt + (double)sentOffset;
	}
}
