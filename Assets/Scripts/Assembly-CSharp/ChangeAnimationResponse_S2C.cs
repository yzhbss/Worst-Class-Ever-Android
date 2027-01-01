using Mirror;
using School.Net.Serialization;

[GenerateSyncSerialization("ChangeAnimationResponse", SerializationClass = "AnimationMessageSerialization")]
public struct ChangeAnimationResponse_S2C : NetworkMessage
{
	[SyncField(0)]
	public ulong UnitUID;

	[SyncField(1)]
	public int ParamHash;

	[SyncField(2)]
	public byte ParamTypeValue;

	[SyncField(3)]
	public byte Flags;

	[SyncField(4, WhenField = "ParamTypeValue", WhenEquals = 3)]
	public int IntValue;

	[SyncField(5, WhenField = "ParamTypeValue", WhenEquals = 2)]
	public float FloatValue;

	private const byte ClearBeforeActFlag = 1;

	private const byte BoolValueFlag = 2;

	public ESyncAnimType ParamType
	{
		get
		{
			return (ESyncAnimType)ParamTypeValue;
		}
		set
		{
			ParamTypeValue = (byte)value;
		}
	}

	public bool ClearBeforeAct
	{
		get
		{
			return (Flags & 1) != 0;
		}
		set
		{
			Flags = (value ? ((byte)(Flags | 1)) : ((byte)(Flags & -2)));
		}
	}

	public bool BoolValue
	{
		get
		{
			return (Flags & 2) != 0;
		}
		set
		{
			Flags = (value ? ((byte)(Flags | 2)) : ((byte)(Flags & -3)));
		}
	}
}
