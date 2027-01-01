using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class BusBoardingArea : MonoBehaviour
{
	internal const string BusRoofBlendParameter = "BusRoofBlend";

	[SerializeField]
	[Tooltip("车厢的本地范围，包括上下两层和楼梯。")]
	private Bounds cabin;

	[SerializeField]
	[Tooltip("一层车厢范围。框内可以操作电视，并使用车内混音。")]
	private BoxCollider[] musicTriggers;

	[Tooltip("正式上课时，车外学生传送到这个点。位置对齐玩家脚底。")]
	public Transform studentBoardingPoint;

	[Tooltip("校巴上的学生 NPC 使用这个行为池。")]
	public StudentNPCBehaviorPool npcBehaviorPool;

	private readonly Dictionary<ulong, int> musicContacts = new Dictionary<ulong, int>();

	private float nextListenerCheck;

	private ulong listenerUID;

	private uint listenerPoseVersion;

	private int listenerFloor;

	private bool listenerOutside;

	private BoxCollider sampledActiveTrigger;

	private readonly List<BoxCollider> sampledDisabledTriggers = new List<BoxCollider>();

	internal Vector3 CabinCenter => base.transform.TransformPoint(cabin.center);

	internal event Action<ulong, bool> MusicCabinChanged;

	internal bool IsUnitOutsideMusicCabin(Unit unit)
	{
		if (!musicContacts.ContainsKey(unit.UID))
		{
			return IsOutsideMusicTriggers(unit.Position);
		}
		return false;
	}

	internal void ChangeMusicContact(ulong uid, int delta)
	{
		musicContacts.TryGetValue(uid, out var value);
		int num = value + delta;
		if (num > 0)
		{
			musicContacts[uid] = num;
		}
		else
		{
			musicContacts.Remove(uid);
		}
		if (value > 0 != num > 0)
		{
			if (uid == listenerUID)
			{
				InvalidateListenerSample();
			}
			MusicCabinChanged?.Invoke(uid, num > 0);
		}
	}

	internal bool Contains(Vector3 worldPosition)
	{
		return cabin.Contains(base.transform.InverseTransformPoint(worldPosition));
	}

	private void OnEnable()
	{
		InvalidateListenerSample();
	}

	internal void InvalidateListenerSample()
	{
		nextListenerCheck = float.NegativeInfinity;
	}

	internal bool IsListenerOutside(Unit listener)
	{
		float unscaledTime = Time.unscaledTime;
		uint localRepositionVersion = SyncTransformComponet.LocalRepositionVersion;
		int num = ClassroomConfig.Active?.VisibleFloor ?? 0;
		if (unscaledTime >= nextListenerCheck || listenerUID != listener.UID || listenerPoseVersion != localRepositionVersion || listenerFloor != num || ListenerTriggerChanged())
		{
			sampledActiveTrigger = null;
			sampledDisabledTriggers.Clear();
			listenerOutside = !ContainsLowerDeck(listener.Position, out var hasActiveTrigger, trackListener: true) & hasActiveTrigger;
			listenerUID = listener.UID;
			listenerPoseVersion = localRepositionVersion;
			listenerFloor = num;
			nextListenerCheck = unscaledTime + 0.1f;
		}
		return listenerOutside;
	}

	private bool ListenerTriggerChanged()
	{
		if ((object)sampledActiveTrigger != null && (sampledActiveTrigger == null || !sampledActiveTrigger.enabled))
		{
			return true;
		}
		foreach (BoxCollider sampledDisabledTrigger in sampledDisabledTriggers)
		{
			if (sampledDisabledTrigger != null && sampledDisabledTrigger.enabled)
			{
				return true;
			}
		}
		return false;
	}

	internal bool IsOutsideMusicTriggers(Vector3 worldPosition)
	{
		bool hasActiveTrigger;
		return !ContainsLowerDeck(worldPosition, out hasActiveTrigger) & hasActiveTrigger;
	}

	internal bool ContainsLowerDeck(Vector3 worldPosition, out bool hasActiveTrigger)
	{
		return ContainsLowerDeck(worldPosition, out hasActiveTrigger, trackListener: false);
	}

	private bool ContainsLowerDeck(Vector3 worldPosition, out bool hasActiveTrigger, bool trackListener)
	{
		hasActiveTrigger = false;
		if (musicTriggers == null)
		{
			return false;
		}
		BoxCollider[] array = musicTriggers;
		foreach (BoxCollider boxCollider in array)
		{
			if (boxCollider == null || !boxCollider.gameObject.activeInHierarchy)
			{
				continue;
			}
			if (!boxCollider.enabled)
			{
				if (trackListener)
				{
					sampledDisabledTriggers.Add(boxCollider);
				}
				continue;
			}
			hasActiveTrigger = true;
			if (trackListener)
			{
				sampledActiveTrigger = boxCollider;
			}
			Vector3 point = boxCollider.transform.InverseTransformPoint(worldPosition);
			if (new Bounds(boxCollider.center, boxCollider.size).Contains(point))
			{
				return true;
			}
		}
		return false;
	}

	private void OnDrawGizmosSelected()
	{
		Matrix4x4 matrix = Gizmos.matrix;
		Color color = Gizmos.color;
		Gizmos.matrix = base.transform.localToWorldMatrix;
		Gizmos.color = Color.cyan;
		Gizmos.DrawWireCube(cabin.center, cabin.size);
		Gizmos.color = Color.green;
		if (studentBoardingPoint != null)
		{
			Gizmos.DrawWireSphere(base.transform.InverseTransformPoint(studentBoardingPoint.position), 0.15f);
		}
		Gizmos.matrix = matrix;
		Gizmos.color = color;
	}
}
