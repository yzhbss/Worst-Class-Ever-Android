using UnityEngine;

public sealed class TaserBallistics : SphereSweep
{
	private static int? collisionMask;

	public static int CollisionMask
	{
		get
		{
			int valueOrDefault = collisionMask.GetValueOrDefault();
			if (!collisionMask.HasValue)
			{
				valueOrDefault = ~LayerMask.GetMask("Interaction");
				collisionMask = valueOrDefault;
				return valueOrDefault;
			}
			return valueOrDefault;
		}
	}

	public static Unit GetUnit(Collider collider)
	{
		ObjectModel objectModel = ((collider != null) ? collider.GetComponentInParent<ObjectModel>() : null);
		if (!(objectModel != null))
		{
			return null;
		}
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(objectModel.UID);
	}

	public static bool Accepts(Collider collider, ulong userUID, ulong itemUID)
	{
		if (collider == null)
		{
			return false;
		}
		DroneComponent drone = DroneCombat.GetDrone(collider);
		if (drone != null)
		{
			return drone.PilotUID != userUID;
		}
		Unit unit = GetUnit(collider);
		if (unit != null)
		{
			if (unit.UID == userUID || unit.UID == itemUID)
			{
				return false;
			}
			if (unit.IsStudent || unit.IsTeacher)
			{
				if (!unit.isActived || unit.IsDead)
				{
					return false;
				}
				int layer = collider.gameObject.layer;
				if (layer != LayerMask.NameToLayer("HitBox") && layer != LayerMask.NameToLayer("HitBox_Self"))
				{
					if (!collider.isTrigger)
					{
						if (layer != LayerMask.NameToLayer("Player"))
						{
							return layer == LayerMask.NameToLayer("PlayerSelf");
						}
						return true;
					}
					return false;
				}
				return true;
			}
		}
		return !collider.isTrigger;
	}
}
