using System.Collections.Generic;
using UnityEngine;

public class BedDrawerConfig : MonoBehaviour, IDrawerOwner
{
	public bool generateItems = true;

	public List<Transform> itemPositions = new List<Transform>();

	public BedConfig Bed { get; private set; }

	public Unit DrawerOccupant
	{
		get
		{
			if (Bed?.Bed != null)
			{
				return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(Bed.Bed.OccupantUID);
			}
			return null;
		}
	}

	public bool AllowDrawerItemGeneration
	{
		get
		{
			if (generateItems)
			{
				if (DrawerOccupant != null)
				{
					return DrawerOccupant.isPlayer;
				}
				return true;
			}
			return false;
		}
	}

	public List<Transform> DrawerItemPositions => itemPositions;

	public void BindBed(BedConfig bed)
	{
		Bed = bed;
	}

	public List<int> GetInitialRandomPoolIds()
	{
		return StudentRandomPoolIds.GetInitialPoolIds(MonoSingletonT<ClassroomManager>.Instance.currentFloor, MonoSingletonT<UnitManager>.Instance.StudentCount);
	}

	public int GetRefillRandomPoolId()
	{
		return StudentRandomPoolIds.GetDrawerRefillId(MonoSingletonT<ClassroomManager>.Instance.currentFloor, MonoSingletonT<UnitManager>.Instance.StudentCount);
	}
}
