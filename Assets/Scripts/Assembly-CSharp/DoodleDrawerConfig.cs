using System.Collections.Generic;
using UnityEngine;

public sealed class DoodleDrawerConfig : MonoBehaviour, IDrawerOwner
{
	public Unit DrawerOccupant => GetComponentInParent<TableConfig>()?.DrawerOccupant;

	public bool AllowDrawerItemGeneration => false;

	public List<Transform> DrawerItemPositions => null;

	public List<int> GetInitialRandomPoolIds()
	{
		return null;
	}

	public int GetRefillRandomPoolId()
	{
		return 0;
	}
}
