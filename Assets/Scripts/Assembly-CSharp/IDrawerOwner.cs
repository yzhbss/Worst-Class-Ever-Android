using System.Collections.Generic;
using UnityEngine;

public interface IDrawerOwner
{
	Unit DrawerOccupant { get; }

	bool AllowDrawerItemGeneration { get; }

	List<Transform> DrawerItemPositions { get; }

	List<int> GetInitialRandomPoolIds();

	int GetRefillRandomPoolId();
}
