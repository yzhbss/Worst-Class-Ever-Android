using System.Collections.Generic;

public class GoldMinerComponent : UnitComponent
{
	public readonly GoldMinerGame game = new GoldMinerGame();

	private TableConfig _tableConfig;

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (game.IsPrepared)
			{
				if (game.CollectedCount <= 0)
				{
					if (game.State != GoldMinerGame.Phase.Ready)
					{
						return game.State != GoldMinerGame.Phase.Complete;
					}
					return false;
				}
				return true;
			}
			return false;
		}
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		game.Reset();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		_tableConfig = obj.GetComponentInParent<TableConfig>();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		_tableConfig = null;
		base.OnDisBindObj(obj);
	}

	public void Open()
	{
		game.Prepare(ConfigManager.PlayerEffectSetting.goldMinerItemSpawnChance);
		RefreshView();
	}

	public void Interact()
	{
		GoldMinerGame.Phase state = game.State;
		bool refreshLayout = !game.IsPrepared || state == GoldMinerGame.Phase.Ready || state == GoldMinerGame.Phase.Complete;
		game.Interact(ConfigManager.PlayerEffectSetting.goldMinerItemSpawnChance);
		if (game.State != state)
		{
			RefreshView(refreshLayout);
		}
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		ComputerStationComponent computerStationComponent = base.owner?.GetComponent<ComputerStationComponent>();
		if (!base.IsActive || computerStationComponent?.data == null || computerStationComponent.IsClassScreenLocked || computerStationComponent.data.SeatedPlayerUID == 0L || computerStationComponent.data.SeatedPlayerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			return;
		}
		PlayerEffectSetting playerEffectSetting = ConfigManager.PlayerEffectSetting;
		game.Step(iDt, playerEffectSetting.goldMinerSwingSpeed, playerEffectSetting.goldMinerLaunchSpeed, playerEffectSetting.goldMinerSmallReturnSpeed, playerEffectSetting.goldMinerMediumReturnSpeed, playerEffectSetting.goldMinerLargeReturnSpeed);
		if (game.CollectedCount > 0)
		{
			int collectedItemCount = game.CollectedItemCount;
			computerStationComponent.PlayGameSound((collectedItemCount > 0) ? AudioEvents.sfx_GameAddItem_sfx : AudioEvents.sfx_GameAddScore_sfx, 5);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(computerStationComponent.data.SeatedPlayerUID);
			if (unitByUID != null && unitByUID.isLocalPlayer && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent)
			{
				float num = playerEffectSetting.goldMinerSmallGoldTrickCount;
				switch (game.CollectedSize)
				{
				case GoldMinerGame.GoldSize.Medium:
					num = playerEffectSetting.goldMinerMediumGoldTrickCount;
					break;
				case GoldMinerGame.GoldSize.Large:
					num = playerEffectSetting.goldMinerLargeGoldTrickCount;
					break;
				}
				if (num > 0f)
				{
					MonoSingletonT<ClassroomManager>.Instance?.AddTrickCount(unitByUID.UID, (float)game.CollectedCount * num);
				}
				GrantItems(collectedItemCount);
			}
		}
		if (computerStationComponent.IsGoldMinerForeground)
		{
			computerStationComponent.computerManager?.UpdateGoldMinerView(computerStationComponent, game.CollectedCount > 0);
		}
	}

	private void GrantItems(int count)
	{
		DrawerComponent drawerComponent = _tableConfig?.GetDrawerUnit()?.GetComponent<DrawerComponent>();
		if (count <= 0 || drawerComponent == null)
		{
			return;
		}
		int id = StudentRandomPoolIds.GetId(5, MonoSingletonT<UnitManager>.Instance.StudentCount, 4);
		for (int i = 0; i < count; i++)
		{
			IReadOnlyDictionary<int, float> currentMultipliers = StudentItemWeights.GetCurrentMultipliers();
			List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(id, 1, null, null, 1f, currentMultipliers);
			if (randomWithCfg != null && randomWithCfg.Count > 0 && randomWithCfg[0] > 0)
			{
				drawerComponent.CreateTargetItem(randomWithCfg[0]);
			}
		}
	}

	private void RefreshView(bool refreshLayout = true)
	{
		ComputerStationComponent computerStationComponent = base.owner?.GetComponent<ComputerStationComponent>();
		if (computerStationComponent != null && computerStationComponent.IsGoldMinerForeground)
		{
			computerStationComponent.computerManager?.UpdateGoldMinerView(computerStationComponent, refreshLayout);
		}
	}

	public override void OnResetData()
	{
		base.OnResetData();
		game.Reset();
		RefreshView();
	}

	public override void OnRecycle()
	{
		game.Reset();
		_tableConfig = null;
		base.owner = null;
		base.OnRecycle();
	}
}
