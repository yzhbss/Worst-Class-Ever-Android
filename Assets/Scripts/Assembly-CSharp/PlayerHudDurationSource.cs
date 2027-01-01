using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using cfg;

internal static class PlayerHudDurationSource
{
	internal static int Version { get; private set; }

	internal static double EffectTime
	{
		get
		{
			if (!NetRuntime.HasSession)
			{
				return Time.timeAsDouble;
			}
			return NetRuntime.SessionTime;
		}
	}

	internal static void Changed(Unit player)
	{
		if (player != null && player.isLocalPlayer)
		{
			Version++;
		}
	}

	internal static void Collect(Unit player, List<HudDurationEntry> entries, List<ExamInspirationNet> inspirations)
	{
		entries.Clear();
		inspirations.Clear();
		if (player == null || !player.isActived || player.IsDead || !player.IsStudent)
		{
			return;
		}
		if (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10 && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			player.GetComponent<StudentExamMemoryComponent>()?.CollectActiveInspirations(inspirations);
		}
		foreach (ExamInspirationNet inspiration in inspirations)
		{
			entries.Add(new HudDurationEntry
			{
				Kind = HudDurationKind.Inspiration,
				ID = inspiration.Number,
				Remaining = Math.Max(0.0, inspiration.ExpiresAt - NetworkTime.time),
				EndsAt = inspiration.ExpiresAt,
				Duration = inspiration.Duration,
				AcquiredAt = (double.IsInfinity(inspiration.ExpiresAt) ? double.MinValue : (inspiration.ExpiresAt - inspiration.Duration))
			});
		}
		RoleData data = player.GetData<RoleData>();
		if (data != null)
		{
			double effectTime = EffectTime;
			UnitDataNet netData = data.NetData;
			if (netData.IsInvisible && netData.InvisibilityPotionEndsAt > effectTime)
			{
				AddItem(entries, 6101, netData.InvisibilityPotionEndsAt, effectTime);
			}
			if (netData.SpeedPotion.ActiveBonus > 0f)
			{
				AddItem(entries, 6013, netData.SpeedPotion.EndsAt, effectTime);
			}
			if (netData.ShrinkPotionEndsAt > 0.0)
			{
				AddItem(entries, 6103, netData.ShrinkPotionEndsAt, effectTime);
			}
			PlayerDroneComponent component = player.GetComponent<PlayerDroneComponent>();
			if (component != null && component.IsPiloting && component.State.token != 0L && component.ItemConfig != null)
			{
				Item itemConfig = component.ItemConfig;
				AddItem(entries, itemConfig.Id, component.State.endsAt, effectTime, itemConfig.DroneDuration);
			}
		}
	}

	private static void AddItem(List<HudDurationEntry> entries, int itemID, double endsAt, double now, float duration = 0f)
	{
		Item item = Tables.TbItem.Get(itemID);
		double num = Math.Max(0.1, (duration > 0f) ? duration : item.BuffDuration);
		entries.Add(new HudDurationEntry
		{
			Kind = HudDurationKind.ItemEffect,
			ID = itemID,
			Title = SingletonT<LocalizationMgr>.Instance.GetText(item.Name),
			Remaining = Math.Max(0.0, endsAt - now),
			EndsAt = endsAt,
			Duration = num,
			AcquiredAt = endsAt - num
		});
	}
}
