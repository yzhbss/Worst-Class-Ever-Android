using System.Collections.Generic;
using UnityEngine;

public class TetrisComponent : UnitComponent
{
	public readonly TetrisGame game = new TetrisGame();

	private float _stepTimer;

	private bool _softDrop;

	private TableConfig _tableConfig;

	internal override bool ShouldRunFixedUpdate => game.IsRunning;

	public override void Init(Unit owner)
	{
		base.Init(owner);
		game.Reset();
		_stepTimer = 0f;
		_softDrop = false;
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		_tableConfig = obj.GetComponentInParent<TableConfig>();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		_tableConfig = null;
	}

	public override void OnActive()
	{
		base.OnActive();
		MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
		MsgCenter.Register<int>(201, OnShowUI);
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		if (state == EClassroomState.ClassFinish)
		{
			SetSoftDrop(enabled: false);
		}
	}

	private void OnShowUI(int windowType)
	{
		if (windowType == 350)
		{
			SetSoftDrop(enabled: false);
		}
	}

	public void StartOrResume()
	{
		if (game.IsDead || !game.IsRunning)
		{
			_stepTimer = 0f;
			_softDrop = false;
		}
		game.StartOrResume(Mathf.Clamp01(ConfigManager.PlayerEffectSetting.tetrisItemSpawnChance));
		RefreshView();
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		ComputerStationComponent computerStationComponent = base.owner?.GetComponent<ComputerStationComponent>();
		if (base.IsActive && game.IsRunning && computerStationComponent != null && !computerStationComponent.IsClassScreenLocked && computerStationComponent.data.SeatedPlayerUID != 0L && computerStationComponent.data.SeatedPlayerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			if (!computerStationComponent.IsTetrisForeground)
			{
				_softDrop = false;
			}
			float tetrisSoftDropMultiplier = ConfigManager.PlayerEffectSetting.tetrisSoftDropMultiplier;
			_stepTimer += iDt * (_softDrop ? Mathf.Max(1f, tetrisSoftDropMultiplier) : 1f);
			float num = Mathf.Max(0.05f, ConfigManager.PlayerEffectSetting.tetrisStepInterval);
			while (_stepTimer >= num && game.IsRunning)
			{
				_stepTimer -= num;
				Step();
			}
		}
	}

	public void Move(int direction)
	{
		if (game.Move(direction, 0))
		{
			RefreshView(fullBoard: false);
		}
	}

	public void RotateClockwise()
	{
		game.RotateClockwise();
		RefreshView(fullBoard: false);
	}

	public void SetSoftDrop(bool enabled)
	{
		_softDrop = enabled;
	}

	private void Step()
	{
		bool isDead = game.IsDead;
		int num = game.Step(hardDrop: false, Mathf.Clamp01(ConfigManager.PlayerEffectSetting.tetrisItemSpawnChance));
		int tetrisLineTrickCount = ConfigManager.PlayerEffectSetting.tetrisLineTrickCount;
		if (num > 0)
		{
			base.owner.GetComponent<ComputerStationComponent>()?.PlayGameSound((game.ClearedItemCount > 0) ? AudioEvents.sfx_GameAddItem_sfx : AudioEvents.sfx_GameAddScore_sfx, 3);
			ulong num2 = base.owner.GetData<ComputerStationData>()?.SeatedPlayerUID ?? 0;
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num2);
			if (unitByUID != null && unitByUID.isLocalPlayer && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent)
			{
				if (tetrisLineTrickCount > 0)
				{
					MonoSingletonT<ClassroomManager>.Instance?.AddTrickCount(num2, num * tetrisLineTrickCount);
				}
				GrantItems(game.ClearedItemCount);
			}
		}
		if (!isDead && game.IsDead)
		{
			base.owner.GetComponent<ComputerStationComponent>()?.PlayGameSound(AudioEvents.sfx_GamOver_sfx, 3);
		}
		RefreshView(num > 0 || game.IsDead);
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
		int id = StudentRandomPoolIds.GetId(5, MonoSingletonT<UnitManager>.Instance.StudentCount, 2);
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

	private void RefreshView(bool fullBoard = true)
	{
		ComputerStationComponent computerStationComponent = base.owner?.GetComponent<ComputerStationComponent>();
		if (computerStationComponent != null && computerStationComponent.IsTetrisForeground)
		{
			computerStationComponent.computerManager?.UpdateTetrisView(computerStationComponent, fullBoard);
		}
	}

	public override void OnPassive()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(201, this);
		_softDrop = false;
		base.OnPassive();
	}

	public override void OnResetData()
	{
		base.OnResetData();
		game.Reset();
		_stepTimer = 0f;
		_softDrop = false;
		RefreshView();
	}

	public override void OnRecycle()
	{
		MsgCenter.UnRegister(301, this);
		MsgCenter.UnRegister(201, this);
		game.Reset();
		_stepTimer = 0f;
		_softDrop = false;
		_tableConfig = null;
		base.owner = null;
		base.OnRecycle();
	}
}
