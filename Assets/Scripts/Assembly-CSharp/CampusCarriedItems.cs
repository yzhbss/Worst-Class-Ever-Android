using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;

internal static class CampusCarriedItems
{
	private const float ScatterSideSpeed = 0.9f;

	private const float ScatterAngleStep = 137.5f;

	internal static void CollectForDelivery(Unit student, List<Unit> items)
	{
		Collect(student, items, includeEquipped: true);
	}

	internal static void Collect(Unit carrier, List<Unit> carriedItems, bool includeEquipped = false, bool forDrop = false)
	{
		carriedItems.Clear();
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		Unit unit = ((!forDrop) ? null : carrier.GetComponent<StudentItemUseComponent>()?.currentHoldUnit);
		IReadOnlyList<Unit> mountedUnits = instance.GetMountedUnits(carrier.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit2 = mountedUnits[i];
			if (!unit2.isActived || unit2.IsDead || unit2.backNextFrame)
			{
				continue;
			}
			MountingPointDataNet mountingPointNet = unit2.GetData<RoleData>().NetData.MountingPointNet;
			if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != carrier.UID)
			{
				continue;
			}
			if (mountingPointNet.MountingPoint == EUnitPartType.BackpackWear && unit2.UnitSubType == EUnitSubType.Backpack)
			{
				IReadOnlyList<Unit> mountedUnits2 = instance.GetMountedUnits(unit2.UID);
				for (int j = 0; j < mountedUnits2.Count; j++)
				{
					Unit unit3 = mountedUnits2[j];
					if (unit3.isActived && !unit3.IsDead && !unit3.backNextFrame && (forDrop || unit3.GetComponent<StudentItemComponent>() != null) && unit3.GetData<RoleData>().NetData.MountingPointNet.MountingPoint == EUnitPartType.BackpackContents)
					{
						carriedItems.Add(unit3);
					}
				}
			}
			else if (unit2 == unit || IsCarriedInHand(unit2, mountingPointNet.MountingPoint) || (includeEquipped && mountingPointNet.MountingPoint == EUnitPartType.Mouth && BackpackComponent.IsSlotMouthItem(unit2)))
			{
				carriedItems.Add(unit2);
			}
		}
	}

	internal static bool CarriesContraband(Unit carrier, List<Unit> carriedItems)
	{
		CampusGateLayoutComponent activeLayout = CampusGateLayoutComponent.ActiveLayout;
		if (activeLayout == null || !carrier.IsStudent)
		{
			return false;
		}
		CollectForDelivery(carrier, carriedItems);
		foreach (Unit carriedItem in carriedItems)
		{
			if (activeLayout.IsDeliveryItem(carriedItem.ID))
			{
				return true;
			}
		}
		return false;
	}

	internal static bool IsCarriedInHand(Unit item, EUnitPartType point)
	{
		if (point == EUnitPartType.HandPosition || point == EUnitPartType.HandPosition_L || point == EUnitPartType.StudentSnake || (point == EUnitPartType.PlayerAnim_Pen && item.UnitSubType == EUnitSubType.Pen))
		{
			return item.GetComponent<StudentItemComponent>() != null;
		}
		return false;
	}

	internal static bool IsCarryPoint(EUnitPartType point)
	{
		if (point != EUnitPartType.HandPosition && point != EUnitPartType.HandPosition_L && point != EUnitPartType.StudentSnake && point != EUnitPartType.PlayerAnim_Pen && point != EUnitPartType.Mouth)
		{
			return point == EUnitPartType.BackpackContents;
		}
		return true;
	}

	internal static void DropAll(Unit carrier, CampusCarComponent car = null)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		List<Unit> value;
		using (CollectionPool<List<Unit>, Unit>.Get(out value))
		{
			Collect(carrier, value, includeEquipped: true, forDrop: true);
			if (value.Count == 0)
			{
				return;
			}
			List<(ulong, MountingPointDataNet, Vector3)> value2;
			using (CollectionPool<List<(ulong, MountingPointDataNet, Vector3)>, (ulong, MountingPointDataNet, Vector3)>.Get(out value2))
			{
				ulong carrierUID = carrier.UID;
				float y = carrier.Rotation.y;
				string reason = ((car != null) ? "撞车" : "上柱");
				for (int i = 0; i < value.Count; i++)
				{
					Unit unit = value[i];
					try
					{
						if (!unit.isActived || unit.IsDead || unit.backNextFrame)
						{
							continue;
						}
						MountingPointDataNet mountingPointNet = unit.GetData<RoleData>().NetData.MountingPointNet;
						bool flag = mountingPointNet.MountingPoint == EUnitPartType.BackpackContents;
						if (flag)
						{
							MountingPointDataNet valueOrDefault = (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.GetData<RoleData>()?.NetData.MountingPointNet).GetValueOrDefault();
							if (valueOrDefault.MountingPoint == EUnitPartType.BackpackWear && valueOrDefault.MountingUID == carrierUID)
							{
								goto IL_013b;
							}
						}
						else if (mountingPointNet.MountingUID == carrierUID)
						{
							goto IL_013b;
						}
						goto end_IL_0074;
						IL_013b:
						Vector3 vector = Quaternion.AngleAxis(y + 137.5f * (float)i, Vector3.up) * Vector3.forward;
						bool flag2 = car != null && unit.ID == 6124;
						if (flag2)
						{
							car.DropSpeaker(unit, carrier);
						}
						else
						{
							Detach(unit, carrier, flag, vector, car != null);
						}
						MountingPointDataNet mountingPointNet2 = unit.GetData<RoleData>().NetData.MountingPointNet;
						if (mountingPointNet2.MountingUID != 0L)
						{
							Warn(reason, carrierUID, unit, $"解绑失败，挂点={mountingPointNet2.MountingPoint} 父级={mountingPointNet2.MountingUID}");
							continue;
						}
						if (!flag2)
						{
							value2.Add((unit.UID, mountingPointNet2, vector * 0.9f));
						}
						StudentItemUseComponent component = carrier.GetComponent<StudentItemUseComponent>();
						StudentItemComponent component2 = unit.GetComponent<StudentItemComponent>();
						if (component2 == null)
						{
							Warn(reason, carrierUID, unit, "已解绑，缺少 StudentItemComponent");
							if (component?.currentHoldUnit == unit)
							{
								component.ClearHandItem(backItem: false);
							}
						}
						else
						{
							component?.ReconcileItemMount(unit, mountingPointNet2, reconcileHeldItem: true);
							if (component2.holder == carrier)
							{
								component2.holder = null;
							}
						}
						end_IL_0074:;
					}
					catch (Exception arg)
					{
						Warn(reason, carrierUID, unit, $"解除挂载异常 {arg}");
					}
				}
				foreach (var launch in value2)
				{
					MonoSingletonT<UnitManager>.Instance.GetUnitByUID(launch.Item1)?.WhenModelBound((Unit bound) =>
					{
						Launch(bound, carrierUID, launch.Item2, launch.Item3, reason);
					});
				}
			}
		}
	}

	private static void Detach(Unit item, Unit carrier, bool stored, Vector3 direction, bool traffic)
	{
		HotPotPlateComponent component = item.GetComponent<HotPotPlateComponent>();
		HotPotIngredientComponent component2 = item.GetComponent<HotPotIngredientComponent>();
		if (component != null || component2 != null)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().DropHotPotForTraffic(new HotPotRequest_C2S
			{
				ItemUID = item.UID,
				UserUID = carrier.UID,
				Operation = HotPotOperation.Drop,
				Version = (component?.State.Version ?? component2.State.Version)
			});
			return;
		}
		Vector3 localPosition = ((stored || item.transform == null) ? (carrier.Position + Vector3.up * 1.25f + direction * 0.35f) : item.Position);
		item.SetMountingPoint(new MountingPointDataNet
		{
			HaveValue = true,
			IsInteraction = true,
			isSync = true,
			ServerSimulatedDrop = item.isLocal,
			IgnoreCampusTraffic = traffic,
			LayerName = "Interaction",
			UseLocalPose = true,
			LocalPosition = localPosition,
			LocalRotation = ((item.transform != null) ? item.Rotation : carrier.Rotation),
			LocalScale = Vector3.one
		});
	}

	private static void Launch(Unit item, ulong carrierUID, MountingPointDataNet dropped, Vector3 velocity, string reason)
	{
		try
		{
			if (item.isActived && !item.IsDead && !item.backNextFrame && item.GetData<RoleData>().NetData.MountingPointNet.Matches(dropped))
			{
				ForceComponent component = item.GetComponent<ForceComponent>();
				if (component?.rigidBody == null)
				{
					Warn(reason, carrierUID, item, "已解绑，缺少 ForceComponent 或 Rigidbody，跳过弹射");
					return;
				}
				component.IgnoreThrowerCollisions(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(carrierUID));
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().ApplyForcedDrop(item, velocity);
			}
		}
		catch (Exception arg)
		{
			Warn(reason, carrierUID, item, $"已解绑，弹射异常 {arg}");
		}
	}

	private static void Warn(string reason, ulong carrierUID, Unit item, string message)
	{
		Debug.LogWarning($"[CampusDrop] {reason} 角色={carrierUID} 物品ID={item.ID} UID={item.UID} {message}");
	}
}
