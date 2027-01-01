using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class CampusDeliveryComponent : UnitComponent
{
	private CampusDeliveryConfig config;

	private CampusZoneScanTimer scanTimer;

	private readonly List<Unit> carriedItems = new List<Unit>();

	private readonly List<CampusDeliveryItem> receipt = new List<CampusDeliveryItem>();

	private readonly HashSet<ulong> studentsInDeliveryZone = new HashSet<ulong>();

	private readonly List<ulong> candidates = new List<ulong>();

	private Predicate<ulong> isAbsent;

	private CampusZoneTrigger trigger;

	private float nextRefresh;

	private Bounds bounds;

	private Bounds outerBounds;

	private Matrix4x4 worldToZone;

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (NetRuntime.IsServer && config != null)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		config = (CampusDeliveryConfig)obj;
		if (isAbsent == null)
		{
			isAbsent = (ulong uid) => !candidates.Contains(uid);
		}
		trigger = (NetRuntime.IsServer ? CampusZoneTrigger.Bind(config.zone) : null);
		nextRefresh = 0f;
		BoxCollider zone = config.zone;
		if (!(zone == null))
		{
			bounds = new Bounds(zone.center, zone.size);
			worldToZone = zone.transform.worldToLocalMatrix;
			outerBounds = bounds;
			outerBounds.Expand(0.001f);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		trigger = null;
		candidates.Clear();
		studentsInDeliveryZone.Clear();
		receipt.Clear();
		carriedItems.Clear();
		scanTimer = default;
		config = null;
	}

	private bool ContainsStudent(Vector3 body)
	{
		if (outerBounds.Contains(worldToZone.MultiplyPoint3x4(body)))
		{
			return bounds.Contains(config.zone.transform.InverseTransformPoint(body));
		}
		return false;
	}

	public override void OnFixedUpdate(float dt)
	{
		if (!scanTimer.Advance(dt))
		{
			return;
		}
		BoxCollider zone = config.zone;
		if (zone == null || !zone.gameObject.activeInHierarchy || config.shopSpawn == null)
		{
			return;
		}
		if (trigger == null || !trigger.isActiveAndEnabled || !zone.enabled || trigger.ConsumeChange() || Time.time >= nextRefresh)
		{
			RefreshCandidates(zone);
			nextRefresh = Time.time + 0.25f;
		}
		if (candidates.Count == 0)
		{
			return;
		}
		CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
		if (activeLayout == null)
		{
			return;
		}
		for (int i = 0; i < candidates.Count; i++)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(candidates[i]);
			if (unitByUID == null || !unitByUID.IsStudent || unitByUID.IsDead || !unitByUID.isActived || unitByUID.backNextFrame)
			{
				continue;
			}
			Transform transform = unitByUID.transform;
			if (transform == null)
			{
				continue;
			}
			Vector3 body = transform.position + Vector3.up * 0.5f;
			if (!ContainsStudent(body))
			{
				studentsInDeliveryZone.Remove(unitByUID.UID);
			}
			else
			{
				if (unitByUID.BodyActionsBlocked || unitByUID.GetComponent<BeCatchedComponent>()?.catcher != null || !studentsInDeliveryZone.Add(unitByUID.UID))
				{
					continue;
				}
				Vector3 landing;
				if (unitByUID.isPlayer)
				{
					landing = config.shopSpawn.position + Vector3.up * 0.07f;
				}
				else
				{
					StudentNPCComponent component = unitByUID.GetComponent<StudentNPCComponent>();
					if (component == null || !component.TryReturnToCampusShop(activeLayout, config.shopSpawn.position, out landing))
					{
						studentsInDeliveryZone.Remove(unitByUID.UID);
						continue;
					}
				}
				Deliver(unitByUID, landing, activeLayout);
				if (MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
				{
					break;
				}
			}
		}
	}

	private void RefreshCandidates(BoxCollider zone)
	{
		candidates.Clear();
		Bounds bounds = zone.bounds;
		bounds.Expand(2f);
		List<Unit> npcCharacters = MonoSingletonT<UnitManager>.Instance.NpcCharacters;
		for (int i = 0; i < npcCharacters.Count; i++)
		{
			Unit unit = npcCharacters[i];
			if (unit.IsStudent && !(unit.transform == null) && (!zone.enabled || bounds.Contains(unit.transform.position + Vector3.up * 0.5f)))
			{
				candidates.Add(unit.UID);
			}
		}
		if (studentsInDeliveryZone.Count != 0)
		{
			studentsInDeliveryZone.RemoveWhere(isAbsent);
		}
	}

	private void Deliver(Unit student, Vector3 landing, CampusGateLayoutComponent layout)
	{
		CampusCarriedItems.CollectForDelivery(student, carriedItems);
		receipt.Clear();
		RoomManager instance = MonoSingletonT<RoomManager>.Instance;
		UnitMessageHandler unitMessageHandler = instance.GetUnitMessageHandler();
		foreach (Unit carriedItem in carriedItems)
		{
			bool num = carriedItem.ID == 6124;
			if (student.isPlayer)
			{
				receipt.Add(new CampusDeliveryItem
				{
					id = carriedItem.ID,
					points = layout.GetDeliveryScore(carriedItem.ID)
				});
			}
			UnitDestroyMessageResponse_S2C unitDestroyMessageResponse_S2C = new UnitDestroyMessageResponse_S2C
			{
				unitUID = carriedItem.UID
			};
			unitMessageHandler.OnUnitDestroyMessageResponse(unitDestroyMessageResponse_S2C);
			instance.BroadcastToAllExceptHost(unitDestroyMessageResponse_S2C);
			if (num)
			{
				layout.OnSpeakerDelivered(unitDestroyMessageResponse_S2C.unitUID);
			}
		}
		carriedItems.Clear();
		if (student.isPlayer)
		{
			layout.OnPlayerDelivered();
		}
		Vector3 eulerAngles = config.shopSpawn.eulerAngles;
		if (!student.isPlayer || !instance.GetClassroomMessageHandler().TrySettleCampusDelivery(student.UID, landing, eulerAngles, receipt))
		{
			MonoSingletonT<ClassroomManager>.Instance.TeleportClassPlayer(student, landing, eulerAngles);
		}
	}
}
