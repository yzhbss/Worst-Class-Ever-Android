using Mirror;
using UnityEngine;

public struct ClassroomDrawerItemBorn_S2C : NetworkMessage
{
	public const byte GridSlot = byte.MaxValue;

	public ulong drawerUID;

	public ulong unitUID;

	public int itemID;

	public byte slot;

	public bool useToiletFoodLogic;

	public int gridID;

	public Vector3 localPosition;

	public Vector3 localRotation;
}
