using System.Collections.Generic;
using UnityEngine;

public class BreakoutComponent : UnitComponent
{
	public readonly BreakoutGame game = new BreakoutGame();

	private TableConfig _tableConfig;

	private ComputerStationComponent station;

	private float _leftInput;

	private float _rightInput;

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (game.IsStarted && !game.IsFinished && station?.data != null)
			{
				return station.data.SeatedPlayerUID != 0;
			}
			return false;
		}
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		game.Reset();
		ClearInput();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		station = base.owner.GetComponent<ComputerStationComponent>();
		_tableConfig = obj.GetComponentInParent<TableConfig>();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		_tableConfig = null;
		ClearInput();
		base.OnDisBindObj(obj);
	}

	public override void OnActive()
	{
		base.OnActive();
		station = base.owner.GetComponent<ComputerStationComponent>();
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
		MsgCenter.Register<int>(201, OnShowUI);
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if (state == EClassroomState.ClassFinish)
		{
			ClearInput();
		}
	}

	private void OnShowUI(int windowType)
	{
		ClearInput();
	}

	public void ClearInput()
	{
		_leftInput = 0f;
		_rightInput = 0f;
	}

	public void SetMoveInput(bool left, float value)
	{
		if (left)
		{
			_leftInput = Mathf.Clamp01(value);
		}
		else
		{
			_rightInput = Mathf.Clamp01(value);
		}
	}

	public void StartOrResume()
	{
		game.StartOrResume(ConfigManager.PlayerEffectSetting.breakoutItemSpawnChance);
		ClearInput();
		RefreshView();
	}

	public void Launch()
	{
		if (!game.IsStarted || game.IsFinished)
		{
			StartOrResume();
			return;
		}
		game.Launch(ConfigManager.PlayerEffectSetting.breakoutBallSpeed);
		RefreshView(refreshBricks: false);
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!base.IsActive || station?.data == null || station.IsClassScreenLocked || station.data.SeatedPlayerUID == 0L || station.data.SeatedPlayerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			ClearInput();
			return;
		}
		if (!station.IsBreakoutForeground)
		{
			ClearInput();
		}
		PlayerEffectSetting playerEffectSetting = ConfigManager.PlayerEffectSetting;
		int lives = game.Lives;
		game.Step(iDt, _rightInput - _leftInput, playerEffectSetting.breakoutBallSpeed, playerEffectSetting.breakoutPaddleSpeed);
		if (game.HitCount > 0)
		{
			station.PlayGameSound((game.ItemHitCount > 0) ? AudioEvents.sfx_GameAddItem_sfx : AudioEvents.sfx_GameAddScore_sfx, 4);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(station.data.SeatedPlayerUID);
			if (unitByUID != null && unitByUID.isLocalPlayer && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent)
			{
				int itemHitCount = game.ItemHitCount;
				if (playerEffectSetting.breakoutBrickTrickCount > 0f)
				{
					MonoSingletonT<ClassroomManager>.Instance?.AddTrickCount(unitByUID.UID, (float)game.HitCount * playerEffectSetting.breakoutBrickTrickCount);
				}
				GrantItems(itemHitCount);
			}
		}
		if (game.Lives < lives)
		{
			station.PlayGameSound(AudioEvents.sfx_GamOver_sfx, 4);
		}
		bool flag = game.HitCount > 0;
		RefreshView(flag, flag || game.Lives != lives);
	}

	private void GrantItems(int count)
	{
		if (count <= 0)
		{
			return;
		}
		DrawerComponent drawerComponent = _tableConfig?.GetDrawerUnit()?.GetComponent<DrawerComponent>();
		if (drawerComponent == null)
		{
			return;
		}
		int id = StudentRandomPoolIds.GetId(5, MonoSingletonT<UnitManager>.Instance.StudentCount, 3);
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

	private void RefreshView(bool refreshBricks = true, bool refreshLabels = true)
	{
		if (station != null && station.IsBreakoutForeground)
		{
			station.computerManager?.UpdateBreakoutView(station, refreshBricks, refreshLabels);
		}
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(201, this);
		ClearInput();
		base.OnPassive();
	}

	public override void OnResetData()
	{
		base.OnResetData();
		game.Reset();
		ClearInput();
		RefreshView();
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(201, this);
		game.Reset();
		ClearInput();
		_tableConfig = null;
		station = null;
		base.owner = null;
		base.OnRecycle();
	}
}
