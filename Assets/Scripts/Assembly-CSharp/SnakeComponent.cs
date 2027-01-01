using System.Collections.Generic;
using UnityEngine;

public class SnakeComponent : UnitComponent
{
	private const int NormalFoodID = 1;

	public SnakeGameData data;

	private readonly List<Vector2Int> _body = new List<Vector2Int>();

	private Vector2Int _food;

	private bool _isItemFood;

	private TableConfig _tableConfig;

	private float _stepTimer;

	private Vector2Int _pendingDirection;

	public static int BoardWidth => ConfigManager.GameSetting.SnakeBoardWidth;

	public static int BoardHeight => ConfigManager.GameSetting.SnakeBoardHeight;

	public bool IsRunning
	{
		get
		{
			if (data != null)
			{
				return data.IsRunning;
			}
			return false;
		}
	}

	public bool IsDead
	{
		get
		{
			if (data != null)
			{
				return data.IsDead;
			}
			return false;
		}
	}

	public bool IsItemFood => _isItemFood;

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (IsRunning)
			{
				return !IsDead;
			}
			return false;
		}
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		data = owner.GetData<SnakeGameData>();
		ResetGame();
	}

	public override void OnFixedUpdate(float iDt)
	{
		base.OnFixedUpdate(iDt);
		if (!IsRunning || IsDead)
		{
			return;
		}
		_stepTimer += iDt;
		if (_stepTimer < ConfigManager.PlayerEffectSetting.snakeStepInterval)
		{
			return;
		}
		while (_stepTimer >= ConfigManager.PlayerEffectSetting.snakeStepInterval)
		{
			_stepTimer -= ConfigManager.PlayerEffectSetting.snakeStepInterval;
			Step();
			if (IsDead)
			{
				break;
			}
		}
		RefreshView();
	}

	public void StartOrResume()
	{
		if (data != null)
		{
			if (data.IsDead)
			{
				ResetGame();
			}
			data.IsRunning = true;
			RefreshView();
		}
	}

	public void StopDisplayOnly()
	{
		RefreshView();
	}

	public void ChangeDirection(int x, int y)
	{
		if (data != null && (x != 0 || y != 0))
		{
			Vector2Int vector2Int = new Vector2Int(x, y);
			Vector2Int vector2Int2 = new Vector2Int(data.DirectionX, data.DirectionY);
			if (!(vector2Int == -vector2Int2) && !(vector2Int == vector2Int2))
			{
				_pendingDirection = vector2Int;
			}
		}
	}

	public IReadOnlyList<Vector2Int> GetBody()
	{
		return _body;
	}

	public Vector2Int GetFood()
	{
		return _food;
	}

	private void Step()
	{
		if (_pendingDirection != Vector2Int.zero)
		{
			data.DirectionX = _pendingDirection.x;
			data.DirectionY = _pendingDirection.y;
			_pendingDirection = Vector2Int.zero;
		}
		Vector2Int vector2Int = new Vector2Int(data.DirectionX, data.DirectionY);
		Vector2Int vector2Int2 = _body[0] + vector2Int;
		if (vector2Int2.x < 0 || vector2Int2.x >= BoardWidth || vector2Int2.y < 0 || vector2Int2.y >= BoardHeight || _body.Contains(vector2Int2))
		{
			data.IsDead = true;
			data.IsRunning = false;
			PlayGameSound(AudioEvents.sfx_GamOver_sfx);
			return;
		}
		_body.Insert(0, vector2Int2);
		if (vector2Int2 == _food)
		{
			data.Score++;
			ulong num = base.owner.GetData<ComputerStationData>()?.SeatedPlayerUID ?? 0;
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
			if (_isItemFood)
			{
				PlayGameSound(AudioEvents.sfx_GameAddItem_sfx);
			}
			else
			{
				PlayGameSound(AudioEvents.sfx_GameAddScore_sfx);
			}
			if (((GameRoot.Inst != null) ? ConfigManager.PlayerSetting : null) != null && ConfigManager.PlayerEffectSetting.snakeGameFoodCount > 0 && data.Score % ConfigManager.PlayerEffectSetting.snakeGameFoodCount == 0 && unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent)
			{
				MonoSingletonT<ClassroomManager>.Instance?.AddTrickCount(num, ConfigManager.PlayerEffectSetting.snakeGameTrickCount);
			}
			if (_isItemFood)
			{
				GrantItem();
			}
			SpawnFood();
		}
		else
		{
			_body.RemoveAt(_body.Count - 1);
		}
	}

	private void GrantItem()
	{
		DrawerComponent drawerComponent = _tableConfig?.GetDrawerUnit()?.GetComponent<DrawerComponent>();
		int existingId = StudentRandomPoolIds.GetExistingId(5, MonoSingletonT<UnitManager>.Instance.StudentCount, 1);
		if (drawerComponent == null || existingId == 0)
		{
			return;
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>();
		IReadOnlyDictionary<int, float> currentMultipliers = StudentItemWeights.GetCurrentMultipliers();
		if (currentMultipliers != null)
		{
			foreach (KeyValuePair<int, float> item in currentMultipliers)
			{
				dictionary[item.Key] = item.Value;
			}
		}
		dictionary[1] = 0f;
		IReadOnlyDictionary<int, float> weightMultipliers = dictionary;
		List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(existingId, 1, null, null, 1f, weightMultipliers);
		if (randomWithCfg != null && randomWithCfg.Count > 0 && randomWithCfg[0] > 1)
		{
			drawerComponent.CreateTargetItem(randomWithCfg[0]);
		}
	}

	private void PlayGameSound(AudioEvents audioEvent)
	{
		base.owner?.GetComponent<ComputerStationComponent>()?.PlayGameSound(audioEvent, 1);
	}

	private void ResetGame()
	{
		if (data != null)
		{
			_body.Clear();
			_body.Add(new Vector2Int(BoardWidth / 2, BoardHeight / 2));
			_body.Add(new Vector2Int(BoardWidth / 2 - 1, BoardHeight / 2));
			SpawnFood();
			_stepTimer = 0f;
			_pendingDirection = Vector2Int.zero;
			data.IsDead = false;
			data.Score = 0;
			data.DirectionX = 1;
			data.DirectionY = 0;
		}
	}

	private void SpawnFood()
	{
		int num = BoardWidth * BoardHeight - _body.Count;
		if (num <= 0)
		{
			return;
		}
		int num2 = Random.Range(0, num);
		int num3 = 0;
		for (int i = 0; i < BoardHeight; i++)
		{
			for (int j = 0; j < BoardWidth; j++)
			{
				Vector2Int vector2Int = new Vector2Int(j, i);
				if (!_body.Contains(vector2Int))
				{
					if (num3 == num2)
					{
						_food = vector2Int;
						float num4 = Mathf.Clamp01(ConfigManager.PlayerEffectSetting.snakeItemSpawnChance);
						_isItemFood = num4 >= 1f || Random.value < num4;
						return;
					}
					num3++;
				}
			}
		}
	}

	private void RefreshView()
	{
		ComputerStationComponent computerStationComponent = base.owner?.GetComponent<ComputerStationComponent>();
		if (computerStationComponent != null && computerStationComponent.IsSnakeForeground)
		{
			computerStationComponent.computerManager?.RefreshSnakeView(computerStationComponent, this);
		}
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

	public override void OnResetData()
	{
		base.OnResetData();
		ResetGame();
		if (data != null)
		{
			data.IsRunning = false;
		}
		RefreshView();
	}

	public override void OnRecycle()
	{
		_body.Clear();
		_food = Vector2Int.zero;
		_isItemFood = false;
		_tableConfig = null;
		_stepTimer = 0f;
		_pendingDirection = Vector2Int.zero;
		data = null;
		base.owner = null;
		base.OnRecycle();
	}
}
