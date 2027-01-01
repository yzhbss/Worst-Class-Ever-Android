using System;
using System.Collections.Generic;
using UnityEngine;

internal static class CampusTrafficDropCollisions
{
	private static readonly HashSet<Collider> vehicles = new HashSet<Collider>();

	private static readonly Dictionary<ObjectModel, Collider[]> drops = new Dictionary<ObjectModel, Collider[]>();

	private static readonly HashSet<(Collider item, Collider vehicle)> ignoredPairs = new HashSet<(Collider, Collider)>();

	internal static void RegisterVehicle(Collider vehicle)
	{
		if (vehicle != null && vehicles.Add(vehicle))
		{
			RefreshVehicle(vehicle);
		}
	}

	internal static void UnregisterVehicle(Collider vehicle)
	{
		if (!vehicles.Remove(vehicle))
		{
			return;
		}
		foreach (Collider[] value in drops.Values)
		{
			for (int i = 0; i < value.Length; i++)
			{
				Restore(value[i], vehicle);
			}
		}
	}

	internal static void RefreshVehicle(Collider vehicle)
	{
		if (!vehicles.Contains(vehicle))
		{
			return;
		}
		foreach (Collider[] value in drops.Values)
		{
			for (int i = 0; i < value.Length; i++)
			{
				Ignore(value[i], vehicle);
			}
		}
	}

	internal static void SetDrop(ObjectModel model, bool ignore)
	{
		Collider[] array;
		if (!ignore)
		{
			if (!drops.Remove(model, out var value))
			{
				return;
			}
			array = value;
			foreach (Collider item in array)
			{
				foreach (Collider vehicle in vehicles)
				{
					Restore(item, vehicle);
				}
			}
			return;
		}
		if (!drops.TryGetValue(model, out var value2))
		{
			value2 = Array.FindAll(model.GetComponentsInChildren<Collider>(includeInactive: true), (Collider collider) => collider.GetComponentInParent<ObjectModel>(includeInactive: true) == model);
			drops.Add(model, value2);
		}
		array = value2;
		foreach (Collider item2 in array)
		{
			foreach (Collider vehicle2 in vehicles)
			{
				Ignore(item2, vehicle2);
			}
		}
	}

	private static void Ignore(Collider item, Collider vehicle)
	{
		if (!(item == null) && !item.isTrigger && item.enabled && item.gameObject.activeInHierarchy && !(vehicle == null) && vehicle.enabled && vehicle.gameObject.activeInHierarchy && !Physics.GetIgnoreCollision(item, vehicle))
		{
			Physics.IgnoreCollision(item, vehicle, ignore: true);
			ignoredPairs.Add((item, vehicle));
		}
	}

	private static void Restore(Collider item, Collider vehicle)
	{
		if (ignoredPairs.Remove((item, vehicle)) && item != null && vehicle != null && Physics.GetIgnoreCollision(item, vehicle))
		{
			Physics.IgnoreCollision(item, vehicle, ignore: false);
		}
	}
}
