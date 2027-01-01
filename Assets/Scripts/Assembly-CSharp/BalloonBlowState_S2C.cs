using System;
using Mirror;
using School.Net.Serialization;

[GenerateSyncSerialization("BalloonBlowState", SerializationClass = "BalloonMessageSerialization", OptionalMaskOrder = 4)]
[SyncGroup(0, Mode = ESyncGroupMode.OmitZero)]
public struct BalloonBlowState_S2C : NetworkMessage
{
	[SyncField(0)]
	public ulong playerUID;

	[SyncField(1)]
	public ulong balloonUID;

	[SyncField(2)]
	public byte progressValue;

	[SyncField(3)]
	public byte stateFlags;

	[SyncField(5, Group = 0)]
	public float cooldownRemaining;

	public int completedRounds
	{
		get
		{
			return stateFlags & 7;
		}
		set
		{
			if (value < 0 || value > 7)
			{
				throw new ArgumentOutOfRangeException("value", "气球轮数超出三位编码范围，请升级协议。");
			}
			stateFlags = (byte)((stateFlags & -8) | value);
		}
	}

	public float progress
	{
		get
		{
			return (float)(int)progressValue / 255f;
		}
		set
		{
			progressValue = (byte)((value > 0f) ? ((value >= 1f) ? byte.MaxValue : ((byte)(value * 255f + 0.5f))) : 0);
		}
	}

	public bool isBlowing
	{
		get
		{
			return (stateFlags & 8) != 0;
		}
		set
		{
			stateFlags = (value ? ((byte)(stateFlags | 8)) : ((byte)(stateFlags & -9)));
		}
	}
}
