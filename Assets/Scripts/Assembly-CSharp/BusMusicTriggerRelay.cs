using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(BoxCollider), typeof(Rigidbody))]
public sealed class BusMusicTriggerRelay : MonoBehaviour
{
	[SerializeField]
	private BusBoardingArea area;

	private readonly Dictionary<Collider, ulong> contacts = new Dictionary<Collider, ulong>();

	private void OnEnable()
	{
		area?.InvalidateListenerSample();
	}

	private void OnTriggerEnter(Collider other)
	{
		if (!base.isActiveAndEnabled || area == null || !MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return;
		}
		Unit unit = ConeCollision3D.TryGetUnit(other);
		if (unit == null || (!unit.isPlayer && !unit.IsStudent && !unit.IsTeacher))
		{
			return;
		}
		if (contacts.TryGetValue(other, out var value))
		{
			if (value == unit.UID)
			{
				return;
			}
			area.ChangeMusicContact(value, -1);
		}
		contacts[other] = unit.UID;
		area.ChangeMusicContact(unit.UID, 1);
	}

	private void OnTriggerExit(Collider other)
	{
		if (contacts.Remove(other, out var value) && area != null)
		{
			area.ChangeMusicContact(value, -1);
		}
	}

	private void OnDisable()
	{
		if (area != null)
		{
			area.InvalidateListenerSample();
			foreach (ulong value in contacts.Values)
			{
				area.ChangeMusicContact(value, -1);
			}
		}
		contacts.Clear();
	}
}
