using System;
using System.Collections.Generic;
using UnityEngine;

public static class DrawerGridLayout
{
	public struct Item
	{
		public Vector2Int size;

		public Vector2Int rotatedSize;

		public bool allowRotate;
	}

	public struct Placement
	{
		public int itemIndex;

		public RectInt cells;

		public bool rotated;
	}

	private sealed class Search
	{
		private readonly int columns;

		private readonly int rows;

		private readonly List<Item> items;

		private readonly bool[] occupied;

		private readonly System.Random random = new System.Random(UnityEngine.Random.Range(0, int.MaxValue));

		private readonly List<Placement> current = new List<Placement>();

		private List<Placement> best = new List<Placement>();

		private int bestArea;

		private int bestBounds = int.MaxValue;

		private int remainingSearchSteps = 30000;

		public Search(int columns, int rows, List<Item> items)
		{
			this.columns = columns;
			this.rows = rows;
			this.items = items;
			occupied = new bool[columns * rows];
		}

		public List<Placement> Run(bool spreadItems)
		{
			List<int> list = new List<int>();
			for (int i = 0; i < items.Count; i++)
			{
				list.Add(i);
			}
			Greedy(list);
			if (!spreadItems && best.Count == items.Count)
			{
				return best;
			}
			list.Sort((int a, int b) => CompareArea(a, b, ascending: false));
			Greedy(list);
			if (!spreadItems && best.Count == items.Count)
			{
				return SortByItemIndex();
			}
			list.Sort((int a, int b) => CompareArea(a, b, ascending: true));
			Greedy(list);
			if (!spreadItems && best.Count == items.Count)
			{
				return SortByItemIndex();
			}
			list.Sort((int a, int b) =>
			{
				int num = Mathf.Max(items[b].size.x, items[b].size.y).CompareTo(Mathf.Max(items[a].size.x, items[a].size.y));
				return (num == 0) ? a.CompareTo(b) : num;
			});
			Greedy(list);
			if (best.Count < items.Count && items.Count <= 24 && columns * rows <= 1024)
			{
				list.Sort((int a, int b) => CompareArea(a, b, ascending: false));
				Array.Clear(occupied, 0, occupied.Length);
				current.Clear();
				Explore(list, 0);
			}
			if (spreadItems)
			{
				best = Loosen(best);
			}
			return SortByItemIndex();
		}

		private List<Placement> SortByItemIndex()
		{
			best.Sort((Placement a, Placement b) => a.itemIndex.CompareTo(b.itemIndex));
			return best;
		}

		private List<Placement> Loosen(List<Placement> layout)
		{
			int num = 0;
			foreach (Placement item2 in layout)
			{
				int num2 = num;
				RectInt cells = item2.cells;
				int width = cells.width;
				cells = item2.cells;
				num = num2 + width * cells.height;
			}
			int num3 = columns * rows - num;
			if (layout.Count == 0 || num3 <= 0)
			{
				return layout;
			}
			List<Placement> list = new List<Placement>(layout);
			List<Placement> result = new List<Placement>(layout);
			Array.Clear(occupied, 0, occupied.Length);
			foreach (Placement item3 in list)
			{
				SetOccupied(item3.cells, value: true);
			}
			float num4 = GetLooseScore(list);
			int num5 = Mathf.Clamp(32 + num3 * 2, 32, 192);
			for (int i = 0; i < num5; i++)
			{
				int index = random.Next(list.Count);
				Placement placement2 = list[index];
				SetOccupied(placement2.cells, value: false);
				Placement value = placement2;
				int num6 = 1;
				Item item = items[placement2.itemIndex];
				for (int j = 0; j < 16; j++)
				{
					bool flag = item.allowRotate && random.NextDouble() < 0.5;
					Vector2Int vector2Int = (flag ? item.rotatedSize : item.size);
					if (vector2Int.x <= 0 || vector2Int.y <= 0 || vector2Int.x > columns || vector2Int.y > rows)
					{
						continue;
					}
					RectInt rectInt = new RectInt(random.Next(columns - vector2Int.x + 1), random.Next(rows - vector2Int.y + 1), vector2Int.x, vector2Int.y);
					if (Fits(rectInt))
					{
						num6++;
						if (random.Next(num6) == 0)
						{
							value = new Placement
							{
								itemIndex = placement2.itemIndex,
								cells = rectInt,
								rotated = flag
							};
						}
					}
				}
				list[index] = value;
				SetOccupied(value.cells, value: true);
				float looseScore = GetLooseScore(list);
				if (looseScore > num4)
				{
					num4 = looseScore;
					result = new List<Placement>(list);
				}
			}
			return result;
		}

		private float GetLooseScore(List<Placement> layout)
		{
			int num = columns;
			int num2 = rows;
			int num3 = 0;
			int num4 = 0;
			int num5 = 0;
			float num6 = 0f;
			float num7 = 0f;
			int num8 = 0;
			float num9 = 0f;
			int num10 = 0;
			int num11 = 0;
			for (int i = 0; i < layout.Count; i++)
			{
				RectInt cells = layout[i].cells;
				num = Mathf.Min(num, cells.xMin);
				num2 = Mathf.Min(num2, cells.yMin);
				num3 = Mathf.Max(num3, cells.xMax);
				num4 = Mathf.Max(num4, cells.yMax);
				int num12 = cells.width * cells.height;
				num5 += num12;
				float num13 = (float)cells.x + (float)cells.width * 0.5f;
				float num14 = (float)cells.y + (float)cells.height * 0.5f;
				num6 += num13 * (float)num12;
				num7 += num14 * (float)num12;
				if (cells.xMin == 0)
				{
					num8++;
				}
				if (cells.xMax == columns)
				{
					num8++;
				}
				if (cells.yMin == 0)
				{
					num8++;
				}
				if (cells.yMax == rows)
				{
					num8++;
				}
				for (int j = 0; j < i; j++)
				{
					RectInt cells2 = layout[j].cells;
					float num15 = (num13 - ((float)cells2.x + (float)cells2.width * 0.5f)) / (float)columns;
					float num16 = (num14 - ((float)cells2.y + (float)cells2.height * 0.5f)) / (float)rows;
					num9 += num15 * num15 + num16 * num16;
					num10++;
					if (cells.xMax == cells2.xMin || cells2.xMax == cells.xMin)
					{
						num11 += Mathf.Max(0, Mathf.Min(cells.yMax, cells2.yMax) - Mathf.Max(cells.yMin, cells2.yMin));
					}
					if (cells.yMax == cells2.yMin || cells2.yMax == cells.yMin)
					{
						num11 += Mathf.Max(0, Mathf.Min(cells.xMax, cells2.xMax) - Mathf.Max(cells.xMin, cells2.xMin));
					}
				}
			}
			float num17 = (float)(num3 - num) / (float)columns;
			float num18 = (float)(num4 - num2) / (float)rows;
			float num19 = Mathf.Abs(num6 / (float)num5 - (float)columns * 0.5f) / (float)columns + Mathf.Abs(num7 / (float)num5 - (float)rows * 0.5f) / (float)rows;
			float num20 = ((num10 > 0) ? (num9 / (float)num10) : 0f);
			return (num17 + num18) * 25f + num20 * 15f - num19 * 10f - (float)num11 * 2f - (float)num8 * 0.5f + (float)random.NextDouble() * 3f;
		}

		private int CompareArea(int a, int b, bool ascending)
		{
			int num = Area(a).CompareTo(Area(b));
			if (!ascending)
			{
				num = -num;
			}
			if (num == 0)
			{
				return a.CompareTo(b);
			}
			return num;
		}

		private int Area(int index)
		{
			return items[index].size.x * items[index].size.y;
		}

		private void Greedy(List<int> order)
		{
			Array.Clear(occupied, 0, occupied.Length);
			current.Clear();
			foreach (int item3 in order)
			{
				bool flag = false;
				Placement item = default;
				int num2 = int.MaxValue;
				int num3 = -1;
				Item item2 = items[item3];
				for (int i = 0; i < ((!item2.allowRotate) ? 1 : 2); i++)
				{
					Vector2Int vector2Int = ((i == 0) ? item2.size : item2.rotatedSize);
					for (int j = 0; j <= rows - vector2Int.y; j++)
					{
						for (int k = 0; k <= columns - vector2Int.x; k++)
						{
							RectInt rectInt = new RectInt(k, j, vector2Int.x, vector2Int.y);
							if (Fits(rectInt))
							{
								int boundsArea = GetBoundsArea(rectInt);
								int contact = GetContact(rectInt);
								if (!flag || boundsArea < num2 || (boundsArea == num2 && contact > num3))
								{
									flag = true;
									num2 = boundsArea;
									num3 = contact;
									item = new Placement
									{
										itemIndex = item3,
										cells = rectInt,
										rotated = (i != 0)
									};
								}
							}
						}
					}
				}
				if (flag)
				{
					SetOccupied(item.cells, value: true);
					current.Add(item);
				}
			}
			SaveBest();
		}

		private void Explore(List<int> order, int depth)
		{
			if (--remainingSearchSteps <= 0 || current.Count + order.Count - depth < best.Count)
			{
				return;
			}
			SaveBest();
			if (depth >= order.Count || best.Count == items.Count)
			{
				return;
			}
			int num = order[depth];
			Item item = items[num];
			for (int i = 0; i < ((!item.allowRotate) ? 1 : 2); i++)
			{
				Vector2Int vector2Int = ((i == 0) ? item.size : item.rotatedSize);
				for (int j = 0; j <= rows - vector2Int.y; j++)
				{
					for (int k = 0; k <= columns - vector2Int.x; k++)
					{
						if (--remainingSearchSteps <= 0 || best.Count == items.Count)
						{
							return;
						}
						RectInt rectInt = new RectInt(k, j, vector2Int.x, vector2Int.y);
						if (Fits(rectInt))
						{
							SetOccupied(rectInt, value: true);
							current.Add(new Placement
							{
								itemIndex = num,
								cells = rectInt,
								rotated = (i != 0)
							});
							Explore(order, depth + 1);
							current.RemoveAt(current.Count - 1);
							SetOccupied(rectInt, value: false);
						}
					}
				}
			}
			Explore(order, depth + 1);
		}

		private bool Fits(RectInt rect)
		{
			if (rect.width <= 0 || rect.height <= 0 || rect.xMin < 0 || rect.yMin < 0 || rect.xMax > columns || rect.yMax > rows)
			{
				return false;
			}
			for (int i = rect.yMin; i < rect.yMax; i++)
			{
				for (int j = rect.xMin; j < rect.xMax; j++)
				{
					if (occupied[i * columns + j])
					{
						return false;
					}
				}
			}
			return true;
		}

		private void SetOccupied(RectInt rect, bool value)
		{
			for (int i = rect.yMin; i < rect.yMax; i++)
			{
				for (int j = rect.xMin; j < rect.xMax; j++)
				{
					occupied[i * columns + j] = value;
				}
			}
		}

		private int GetBoundsArea(RectInt extra)
		{
			int num = extra.xMax;
			int num2 = extra.yMax;
			foreach (Placement item in current)
			{
				int a = num;
				RectInt cells = item.cells;
				num = Mathf.Max(a, cells.xMax);
				int a2 = num2;
				cells = item.cells;
				num2 = Mathf.Max(a2, cells.yMax);
			}
			return num * num2;
		}

		private int GetContact(RectInt rect)
		{
			int num = 0;
			for (int i = rect.xMin; i < rect.xMax; i++)
			{
				if (rect.yMin == 0 || occupied[(rect.yMin - 1) * columns + i])
				{
					num++;
				}
				if (rect.yMax == rows || occupied[rect.yMax * columns + i])
				{
					num++;
				}
			}
			for (int j = rect.yMin; j < rect.yMax; j++)
			{
				if (rect.xMin == 0 || occupied[j * columns + rect.xMin - 1])
				{
					num++;
				}
				if (rect.xMax == columns || occupied[j * columns + rect.xMax])
				{
					num++;
				}
			}
			return num;
		}

		private void SaveBest()
		{
			int num = 0;
			foreach (Placement item in current)
			{
				num += Area(item.itemIndex);
			}
			int boundsArea = GetBoundsArea(default);
			if (current.Count > best.Count || (current.Count == best.Count && num > bestArea) || (current.Count == best.Count && num == bestArea && boundsArea < bestBounds))
			{
				best = new List<Placement>(current);
				bestArea = num;
				bestBounds = boundsArea;
			}
		}
	}

	public static List<Placement> Pack(int columns, int rows, List<Item> items, bool spreadItems = true)
	{
		if (columns <= 0 || rows <= 0 || items == null || items.Count == 0)
		{
			return new List<Placement>();
		}
		return new Search(columns, rows, items).Run(spreadItems);
	}

	internal static bool TryPlaceInitialItem(int columns, int rows, Item item, List<RectInt> occupied, bool compact, out Placement placement)
	{
		if (occupied.Count > 0)
		{
			return TryPlaceSingle(columns, rows, item, occupied, out placement);
		}
		placement = default;
		bool flag = FitsGrid(item.size);
		bool flag2 = item.allowRotate && FitsGrid(item.rotatedSize);
		if (!flag && !flag2)
		{
			return false;
		}
		bool flag3 = !flag || ((!compact & flag2) && UnityEngine.Random.Range(0, 2) == 1);
		Vector2Int vector2Int = (flag3 ? item.rotatedSize : item.size);
		int xMin = ((!compact) ? UnityEngine.Random.Range(0, columns - vector2Int.x + 1) : 0);
		int yMin = ((!compact) ? UnityEngine.Random.Range(0, rows - vector2Int.y + 1) : 0);
		placement = new Placement
		{
			cells = new RectInt(xMin, yMin, vector2Int.x, vector2Int.y),
			rotated = flag3
		};
		return true;
		bool FitsGrid(Vector2Int footprint)
		{
			if (footprint.x > 0 && footprint.y > 0 && footprint.x <= columns)
			{
				return footprint.y <= rows;
			}
			return false;
		}
	}

	internal static bool TryPlaceDrawerItem(int columns, int rows, Item item, List<RectInt> occupied, int capacity, int storedCount, out Placement placement)
	{
		placement = default;
		if (columns <= 0 || rows <= 0 || storedCount >= capacity)
		{
			return false;
		}
		bool flag = occupied.Count == 0;
		if (flag && capacity == 1)
		{
			return TryPlaceInitialItem(columns, rows, item, occupied, compact: false, out placement);
		}
		int[,] array = (flag ? null : BuildOccupiedPrefix(columns, rows, occupied));
		bool flag2 = capacity - storedCount > 1;
		int[] array2 = null;
		int[] array3 = null;
		int[] array4 = null;
		int[] array5 = null;
		if (flag2 && !flag)
		{
			int[] array6 = new int[Mathf.Max(columns, rows)];
			int[] stack = new int[array6.Length];
			array2 = FreeAreaByDepth(array, alongX: true, reverse: false, array6, stack);
			array3 = FreeAreaByDepth(array, alongX: true, reverse: true, array6, stack);
			array4 = FreeAreaByDepth(array, alongX: false, reverse: false, array6, stack);
			array5 = FreeAreaByDepth(array, alongX: false, reverse: true, array6, stack);
		}
		int num = int.MaxValue;
		int num2 = -1;
		int num3 = 0;
		for (int i = 0; i < ((!item.allowRotate) ? 1 : 2); i++)
		{
			Vector2Int vector2Int = ((i == 0) ? item.size : item.rotatedSize);
			int num4 = columns - vector2Int.x;
			int num5 = rows - vector2Int.y;
			if (vector2Int.x <= 0 || vector2Int.y <= 0 || num4 < 0 || num5 < 0)
			{
				continue;
			}
			int num6 = ((!flag) ? 1 : Mathf.Max(1, num4));
			int num7 = ((!flag) ? 1 : Mathf.Max(1, num5));
			for (int j = 0; j <= num5; j += num7)
			{
				for (int k = 0; k <= num4; k += num6)
				{
					RectInt rectInt = new RectInt(k, j, vector2Int.x, vector2Int.y);
					int num8 = ((!flag) ? CountOccupied(array, rectInt) : 0);
					if (num8 > num)
					{
						continue;
					}
					int num9 = 0;
					if (flag2)
					{
						num9 = (flag ? Mathf.Max(num4 * rows, num5 * columns) : Mathf.Max(Mathf.Max(array2[k], array3[num4 - k]), Mathf.Max(array4[j], array5[num5 - j])));
					}
					if (num8 != num || num9 >= num2)
					{
						if (num8 < num || num9 > num2)
						{
							num3 = 0;
						}
						num = num8;
						num2 = num9;
						if (++num3 == 1 || UnityEngine.Random.Range(0, num3) == 0)
						{
							placement = new Placement
							{
								cells = rectInt,
								rotated = (i != 0)
							};
						}
					}
				}
			}
		}
		return num3 > 0;
	}

	private static int[] FreeAreaByDepth(int[,] prefix, bool alongX, bool reverse, int[] heights, int[] stack)
	{
		int num = prefix.GetLength((!alongX) ? 1 : 0) - 1;
		int num2 = prefix.GetLength(alongX ? 1 : 0) - 1;
		int[] array = new int[num + 1];
		Array.Clear(heights, 0, num2);
		for (int i = 0; i < num; i++)
		{
			int num3 = (reverse ? (num - 1 - i) : i);
			int num4 = array[i];
			int num5 = 0;
			for (int j = 0; j <= num2; j++)
			{
				int num6 = 0;
				if (j < num2)
				{
					int xMin = (alongX ? num3 : j);
					int yMin = (alongX ? j : num3);
					bool flag = CountOccupied(prefix, new RectInt(xMin, yMin, 1, 1)) == 0;
					num6 = (heights[j] = (flag ? (heights[j] + 1) : 0));
				}
				while (num5 > 0 && heights[stack[num5 - 1]] > num6)
				{
					int num7 = heights[stack[--num5]];
					int num8 = ((num5 != 0) ? (stack[num5 - 1] + 1) : 0);
					num4 = Mathf.Max(num4, num7 * (j - num8));
				}
				if (j < num2)
				{
					stack[num5++] = j;
				}
			}
			array[i + 1] = num4;
		}
		return array;
	}

	public static bool TryPlaceRefill(int columns, int rows, Item item, IEnumerable<RectInt> occupiedCells, out Placement placement)
	{
		placement = default;
		if (columns <= 0 || rows <= 0)
		{
			return false;
		}
		int[,] occupied = BuildOccupiedPrefix(columns, rows, occupiedCells);
		RectInt freeArea = FindLargestFreeArea(columns, rows, occupied);
		return TryPlaceRefill(columns, rows, item, occupied, freeArea, out placement);
	}

	private static bool TryPlaceRefill(int columns, int rows, Item item, int[,] occupied, RectInt freeArea, out Placement placement)
	{
		placement = default;
		Vector2 vector = ((freeArea.width > 0) ? freeArea.center : new Vector2((float)columns * 0.5f, (float)rows * 0.5f));
		int num = -1;
		float num2 = float.MaxValue;
		float num3 = float.MaxValue;
		for (int i = 0; i < ((!item.allowRotate) ? 1 : 2); i++)
		{
			Vector2Int vector2Int = ((i == 0) ? item.size : item.rotatedSize);
			if (vector2Int.x <= 0 || vector2Int.y <= 0 || vector2Int.x > columns || vector2Int.y > rows)
			{
				continue;
			}
			for (int j = 0; j <= rows - vector2Int.y; j++)
			{
				for (int k = 0; k <= columns - vector2Int.x; k++)
				{
					RectInt rectInt = new RectInt(k, j, vector2Int.x, vector2Int.y);
					int num4 = Mathf.Max(0, Mathf.Min(rectInt.xMax, freeArea.xMax) - Mathf.Max(k, freeArea.x)) * Mathf.Max(0, Mathf.Min(rectInt.yMax, freeArea.yMax) - Mathf.Max(j, freeArea.y));
					float num5 = (float)CountOccupied(occupied, rectInt) / (float)(vector2Int.x * vector2Int.y);
					float sqrMagnitude = (rectInt.center - vector).sqrMagnitude;
					if (num4 >= num && (num4 != num || (!(num5 > num2) && (num5 != num2 || !(sqrMagnitude >= num3)))))
					{
						num = num4;
						num2 = num5;
						num3 = sqrMagnitude;
						placement = new Placement
						{
							cells = rectInt,
							rotated = (i != 0)
						};
					}
				}
			}
		}
		return num >= 0;
	}

	public static RectInt FindLargestFreeArea(int columns, int rows, IEnumerable<RectInt> occupiedCells)
	{
		if (columns <= 0 || rows <= 0)
		{
			return default;
		}
		return FindLargestFreeArea(columns, rows, BuildOccupiedPrefix(columns, rows, occupiedCells));
	}

	private static RectInt FindLargestFreeArea(int columns, int rows, int[,] occupied)
	{
		RectInt result = default;
		int num = 0;
		float num2 = float.MaxValue;
		Vector2 vector = new Vector2((float)columns * 0.5f, (float)rows * 0.5f);
		for (int i = 0; i < rows; i++)
		{
			for (int j = i + 1; j <= rows; j++)
			{
				int num3 = 0;
				for (int k = 0; k <= columns; k++)
				{
					if (k >= columns || CountOccupied(occupied, new RectInt(k, i, 1, j - i)) != 0)
					{
						RectInt rectInt = new RectInt(num3, i, k - num3, j - i);
						int num4 = rectInt.width * rectInt.height;
						float sqrMagnitude = (rectInt.center - vector).sqrMagnitude;
						if (num4 > num || (num4 > 0 && num4 == num && sqrMagnitude < num2))
						{
							result = rectInt;
							num = num4;
							num2 = sqrMagnitude;
						}
						num3 = k + 1;
					}
				}
			}
		}
		return result;
	}

	private static int[,] BuildOccupiedPrefix(int columns, int rows, IEnumerable<RectInt> occupiedCells)
	{
		int[,] array = new int[columns + 1, rows + 1];
		foreach (RectInt occupiedCell in occupiedCells)
		{
			for (int i = Mathf.Max(0, occupiedCell.y); i < Mathf.Min(rows, occupiedCell.yMax); i++)
			{
				for (int j = Mathf.Max(0, occupiedCell.x); j < Mathf.Min(columns, occupiedCell.xMax); j++)
				{
					array[j + 1, i + 1] = 1;
				}
			}
		}
		for (int k = 1; k <= rows; k++)
		{
			for (int l = 1; l <= columns; l++)
			{
				array[l, k] += array[l - 1, k] + array[l, k - 1] - array[l - 1, k - 1];
			}
		}
		return array;
	}

	private static int CountOccupied(int[,] occupied, RectInt area)
	{
		return occupied[area.xMax, area.yMax] - occupied[area.x, area.yMax] - occupied[area.xMax, area.y] + occupied[area.x, area.y];
	}

	public static bool TryPlaceSingle(int columns, int rows, Item item, IEnumerable<RectInt> occupiedCells, out Placement placement, bool preferCorners = false, Vector2Int reservedSize = default(Vector2Int))
	{
		placement = default;
		int num = 0;
		int num2 = int.MaxValue;
		for (int i = 0; i < ((!item.allowRotate) ? 1 : 2); i++)
		{
			Vector2Int vector2Int = ((i == 0) ? item.size : item.rotatedSize);
			if (vector2Int.x <= 0 || vector2Int.y <= 0 || vector2Int.x > columns || vector2Int.y > rows)
			{
				continue;
			}
			for (int j = 0; j <= rows - vector2Int.y; j++)
			{
				for (int k = 0; k <= columns - vector2Int.x; k++)
				{
					RectInt rectInt = new RectInt(k, j, vector2Int.x, vector2Int.y);
					bool flag = false;
					foreach (RectInt occupiedCell in occupiedCells)
					{
						if (rectInt.Overlaps(occupiedCell))
						{
							flag = true;
							break;
						}
					}
					if (flag || (reservedSize.x > 0 && reservedSize.y > 0 && !HasReservedSpace(columns, rows, reservedSize, occupiedCells, rectInt)))
					{
						continue;
					}
					if (preferCorners)
					{
						int num3 = Mathf.Min(k, columns - rectInt.xMax) + Mathf.Min(j, rows - rectInt.yMax);
						if (num3 > num2)
						{
							continue;
						}
						if (num3 < num2)
						{
							num2 = num3;
							num = 0;
						}
					}
					if (UnityEngine.Random.Range(0, ++num) == 0)
					{
						placement = new Placement
						{
							itemIndex = 0,
							cells = rectInt,
							rotated = (i != 0)
						};
					}
				}
			}
		}
		return num > 0;
	}

	private static bool HasReservedSpace(int columns, int rows, Vector2Int size, IEnumerable<RectInt> occupiedCells, RectInt candidate)
	{
		for (int i = 0; i <= rows - size.y; i++)
		{
			for (int j = 0; j <= columns - size.x; j++)
			{
				RectInt rectInt = new RectInt(j, i, size.x, size.y);
				if (rectInt.Overlaps(candidate))
				{
					continue;
				}
				bool flag = false;
				foreach (RectInt occupiedCell in occupiedCells)
				{
					if (rectInt.Overlaps(occupiedCell))
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					return true;
				}
			}
		}
		return false;
	}
}
