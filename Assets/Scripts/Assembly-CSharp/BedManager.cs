using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

public static class BedManager
{
	private struct Reservation
	{
		public ulong user;

		public float expires;
	}

	private static readonly Dictionary<ulong, BedComponent> beds = new Dictionary<ulong, BedComponent>();

	private static readonly Dictionary<ulong, Reservation> reservations = new Dictionary<ulong, Reservation>();

	private static readonly Dictionary<ulong, ulong> bedByUser = new Dictionary<ulong, ulong>();

	internal static uint ReservationRevision { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	public static void Reset()
	{
		beds.Clear();
		reservations.Clear();
		bedByUser.Clear();
		ReservationRevision++;
	}

	public static void Register(BedComponent bed)
	{
		beds[bed.owner.UID] = bed;
	}

	public static void Unregister(BedComponent bed)
	{
		ulong uID = bed.owner.UID;
		if (beds.TryGetValue(uID, out var value) && value == bed)
		{
			beds.Remove(uID);
			if (reservations.TryGetValue(uID, out var value2))
			{
				ReleaseReservation(value2.user);
			}
		}
	}

	public static BedComponent Find(ulong uid)
	{
		if (!beds.TryGetValue(uid, out var value))
		{
			return null;
		}
		return value;
	}

	public static bool CanOccupy(BedComponent bed, ulong user)
	{
		if (bed == null || !bed.Ready || bed.OccupantUID != 0L)
		{
			return false;
		}
		if (reservations.TryGetValue(bed.owner.UID, out var value) && !(value.expires <= Time.unscaledTime))
		{
			return value.user == user;
		}
		return true;
	}

	public static BedComponent TryReserve(Unit npc, float seconds = 15f, Predicate<BedComponent> filter = null)
	{
		if (!NetRuntime.IsServer || npc == null)
		{
			return null;
		}
		ReleaseReservation(npc.UID);
		List<BedComponent> value;
		using (CollectionPool<List<BedComponent>, BedComponent>.Get(out value))
		{
			foreach (BedComponent value2 in beds.Values)
			{
				if (value2.Ready && (!(value2.Config.Room != null) || value2.Config.Room.allowNPC) && CanOccupy(value2, npc.UID) && (filter == null || filter(value2)))
				{
					value.Add(value2);
				}
			}
			if (value.Count == 0)
			{
				return null;
			}
			BedComponent bedComponent = value[UnityEngine.Random.Range(0, value.Count)];
			SetReservation(bedComponent.owner.UID, npc.UID, seconds);
			return bedComponent;
		}
	}

	public static bool RenewReservation(BedComponent bed, Unit npc, float seconds = 15f)
	{
		if (!NetRuntime.IsServer || npc == null || !CanOccupy(bed, npc.UID))
		{
			return false;
		}
		SetReservation(bed.owner.UID, npc.UID, seconds);
		return true;
	}

	private static void SetReservation(ulong bed, ulong user, float seconds)
	{
		if (!bedByUser.TryGetValue(user, out var value) || value != bed)
		{
			ReleaseReservation(user);
			if (reservations.TryGetValue(bed, out var value2))
			{
				bedByUser.Remove(value2.user);
			}
			bedByUser[user] = bed;
			ReservationRevision++;
		}
		reservations[bed] = new Reservation
		{
			user = user,
			expires = Time.unscaledTime + Mathf.Max(1f, seconds)
		};
	}

	public static void ReleaseReservation(ulong user)
	{
		if (bedByUser.Remove(user, out var value))
		{
			reservations.Remove(value);
			ReservationRevision++;
		}
	}
}
