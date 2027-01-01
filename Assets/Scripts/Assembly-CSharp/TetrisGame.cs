using System;
using UnityEngine;

public sealed class TetrisGame
{
	public const int Width = 10;

	public const int Height = 20;

	public readonly int[,] Board = new int[10, 20];

	public readonly bool[,] ItemCells = new bool[10, 20];

	private float _itemChance;

	private Vector2Int _position;

	private int _rotation;

	private int _bagIndex = 7;

	private readonly int[] _bag = new int[7];

	private readonly System.Random _random = new System.Random();

	private static readonly Vector2Int[][] Shapes = new Vector2Int[7][]
	{
		new Vector2Int[4]
		{
			new Vector2Int(0, 2),
			new Vector2Int(1, 2),
			new Vector2Int(2, 2),
			new Vector2Int(3, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(1, 1),
			new Vector2Int(2, 1),
			new Vector2Int(1, 2),
			new Vector2Int(2, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(0, 1),
			new Vector2Int(1, 1),
			new Vector2Int(2, 1),
			new Vector2Int(1, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(0, 1),
			new Vector2Int(1, 1),
			new Vector2Int(1, 2),
			new Vector2Int(2, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(1, 1),
			new Vector2Int(2, 1),
			new Vector2Int(0, 2),
			new Vector2Int(1, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(0, 1),
			new Vector2Int(1, 1),
			new Vector2Int(2, 1),
			new Vector2Int(0, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(0, 1),
			new Vector2Int(1, 1),
			new Vector2Int(2, 1),
			new Vector2Int(2, 2)
		}
	};

	private static readonly Vector2Int[][] Kicks = new Vector2Int[4][]
	{
		new Vector2Int[4]
		{
			new Vector2Int(-1, 0),
			new Vector2Int(-1, 1),
			new Vector2Int(0, -2),
			new Vector2Int(-1, -2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(1, 0),
			new Vector2Int(1, -1),
			new Vector2Int(0, 2),
			new Vector2Int(1, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(1, 0),
			new Vector2Int(1, 1),
			new Vector2Int(0, -2),
			new Vector2Int(1, -2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(-1, 0),
			new Vector2Int(-1, -1),
			new Vector2Int(0, 2),
			new Vector2Int(-1, 2)
		}
	};

	private static readonly Vector2Int[][] IKicks = new Vector2Int[4][]
	{
		new Vector2Int[4]
		{
			new Vector2Int(-2, 0),
			new Vector2Int(1, 0),
			new Vector2Int(-2, -1),
			new Vector2Int(1, 2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(-1, 0),
			new Vector2Int(2, 0),
			new Vector2Int(-1, 2),
			new Vector2Int(2, -1)
		},
		new Vector2Int[4]
		{
			new Vector2Int(2, 0),
			new Vector2Int(-1, 0),
			new Vector2Int(2, 1),
			new Vector2Int(-1, -2)
		},
		new Vector2Int[4]
		{
			new Vector2Int(1, 0),
			new Vector2Int(-2, 0),
			new Vector2Int(1, -2),
			new Vector2Int(-2, 1)
		}
	};

	public int ItemCellIndex { get; private set; } = -1;

	public int ClearedItemCount { get; private set; }

	public bool IsDead { get; private set; }

	public bool IsRunning { get; private set; }

	public int Lines { get; private set; }

	public int Piece { get; private set; }

	public int ColorIndex { get; private set; }

	public void Reset()
	{
		Array.Clear(Board, 0, Board.Length);
		Array.Clear(ItemCells, 0, ItemCells.Length);
		ItemCellIndex = -1;
		ClearedItemCount = 0;
		_itemChance = 0f;
		IsDead = false;
		IsRunning = false;
		Lines = 0;
		Piece = 0;
		ColorIndex = 0;
		_position = Vector2Int.zero;
		_rotation = 0;
		_bagIndex = 7;
	}

	public void StartOrResume(float itemChance = 0f)
	{
		if (IsDead || !IsRunning)
		{
			Reset();
			_itemChance = itemChance;
			IsRunning = true;
			ColorIndex = _random.Next(1, 8);
			Spawn();
		}
	}

	public Vector2Int GetCell(int index)
	{
		return _position + GetOffset(index, _rotation);
	}

	private Vector2Int GetOffset(int index, int rotation)
	{
		Vector2Int result = Shapes[Piece - 1][index];
		if (Piece == 2)
		{
			return result;
		}
		for (int i = 0; i < rotation; i++)
		{
			result = ((Piece == 1) ? new Vector2Int(result.y, 3 - result.x) : new Vector2Int(result.y, 2 - result.x));
		}
		return result;
	}

	private bool CanPlace(Vector2Int position, int rotation)
	{
		for (int i = 0; i < 4; i++)
		{
			Vector2Int vector2Int = position + GetOffset(i, rotation);
			if (vector2Int.x < 0 || vector2Int.x >= 10 || vector2Int.y < 0 || vector2Int.y >= 24 || (vector2Int.y < 20 && Board[vector2Int.x, vector2Int.y] != 0))
			{
				return false;
			}
		}
		return true;
	}

	public bool Move(int x, int y)
	{
		if (!IsRunning || IsDead || !CanPlace(_position + new Vector2Int(x, y), _rotation))
		{
			return false;
		}
		_position += new Vector2Int(x, y);
		return true;
	}

	public void RotateClockwise()
	{
		if (!IsRunning || IsDead)
		{
			return;
		}
		int rotation = (_rotation + 1) % 4;
		if (CanPlace(_position, rotation))
		{
			_rotation = rotation;
			return;
		}
		Vector2Int[] array = ((Piece == 1) ? IKicks[_rotation] : Kicks[_rotation]);
		foreach (Vector2Int vector2Int in array)
		{
			if (CanPlace(_position + vector2Int, rotation))
			{
				_position += vector2Int;
				_rotation = rotation;
				break;
			}
		}
	}

	public int Step(bool hardDrop, float itemChance = 0f)
	{
		ClearedItemCount = 0;
		_itemChance = itemChance;
		if (!IsRunning || IsDead)
		{
			return 0;
		}
		if (hardDrop)
		{
			while (Move(0, -1))
			{
			}
		}
		else if (Move(0, -1))
		{
			return 0;
		}
		for (int i = 0; i < 4; i++)
		{
			if (GetCell(i).y >= 20)
			{
				IsDead = true;
				IsRunning = false;
				return 0;
			}
		}
		for (int j = 0; j < 4; j++)
		{
			Vector2Int cell = GetCell(j);
			Board[cell.x, cell.y] = Piece;
			ItemCells[cell.x, cell.y] = j == ItemCellIndex;
		}
		int num = ClearLines();
		Lines += num;
		Spawn();
		return num;
	}

	private int ClearLines()
	{
		int num = 0;
		for (int i = 0; i < 20; i++)
		{
			bool flag = true;
			for (int j = 0; j < 10; j++)
			{
				flag &= Board[j, i] != 0;
			}
			if (flag)
			{
				for (int k = 0; k < 10; k++)
				{
					if (ItemCells[k, i])
					{
						ClearedItemCount++;
					}
				}
			}
			else
			{
				for (int l = 0; l < 10; l++)
				{
					Board[l, num] = Board[l, i];
					ItemCells[l, num] = ItemCells[l, i];
				}
				num++;
			}
		}
		for (int m = num; m < 20; m++)
		{
			for (int n = 0; n < 10; n++)
			{
				Board[n, m] = 0;
				ItemCells[n, m] = false;
			}
		}
		return 20 - num;
	}

	private void Spawn()
	{
		if (_bagIndex >= 7)
		{
			for (int i = 0; i < 7; i++)
			{
				_bag[i] = i + 1;
			}
			for (int num = 6; num > 0; num--)
			{
				int num2 = _random.Next(num + 1);
				int num3 = _bag[num];
				_bag[num] = _bag[num2];
				_bag[num2] = num3;
			}
			_bagIndex = 0;
		}
		Piece = _bag[_bagIndex++];
		_rotation = 0;
		_position = new Vector2Int(3, 17);
		IsDead = !CanPlace(_position, _rotation);
		IsRunning = !IsDead;
		ItemCellIndex = ((!IsDead && _random.NextDouble() < (double)_itemChance) ? _random.Next(4) : (-1));
	}
}
