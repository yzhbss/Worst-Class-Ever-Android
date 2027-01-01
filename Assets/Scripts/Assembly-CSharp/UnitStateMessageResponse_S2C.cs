using Mirror;
using School.Net.Serialization;
using UnityEngine;

[GenerateSyncSerialization("UnitStateResponse", SerializationClass = "UnitStateMessageSerialization", OptionalMaskOrder = 3)]
[SyncGroup(0, Mode = ESyncGroupMode.OmitZero)]
[SyncGroup(1, Mode = ESyncGroupMode.OmitZero)]
[SyncGroup(2, Mode = ESyncGroupMode.OmitZero)]
public struct UnitStateMessageResponse_S2C : NetworkMessage
{
	[SyncField(0)]
	public ulong UnitUID;

	[SyncField(1)]
	public byte StateIDValue;

	[SyncField(2)]
	public byte Flags;

	[SyncField(4, Group = 0)]
	public ulong ParamUIntVal1;

	[SyncField(5, Group = 1)]
	public int ParamIntVal1;

	[SyncField(6, Group = 2)]
	public float ParamPositionX;

	[SyncField(7, Group = 2)]
	public float ParamPositionY;

	[SyncField(8, Group = 2)]
	public float ParamPositionZ;

	private const byte ForceOnLocalFlag = 1;

	private const byte ParamBoolVal1Flag = 2;

	public Vector3 ParamVec3Val1
	{
		get
		{
			return new Vector3(ParamPositionX, ParamPositionY, ParamPositionZ);
		}
		set
		{
			ParamPositionX = value.x;
			ParamPositionY = value.y;
			ParamPositionZ = value.z;
		}
	}

	public int StateID
	{
		get
		{
			return StateIDValue;
		}
		set
		{
			StateIDValue = (byte)value;
		}
	}

	public FSMChangeStateParam FSMChangeStateParam
	{
		get
		{
			return new FSMChangeStateParam
			{
				uintVal1 = ParamUIntVal1,
				intVal1 = ParamIntVal1,
				boolVal1 = ((Flags & 2) != 0),
				vec3Val1 = ParamVec3Val1
			};
		}
		set
		{
			ParamUIntVal1 = value.uintVal1;
			ParamIntVal1 = value.intVal1;
			ParamVec3Val1 = value.vec3Val1;
			if (value.boolVal1)
			{
				Flags |= 2;
			}
			else
			{
				Flags = (byte)(Flags & -3);
			}
		}
	}

	public bool forceOnLocal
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
}
