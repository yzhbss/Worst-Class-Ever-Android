using System;
using UnityEngine;

public sealed class GoldMinerGame
{
	public enum GoldSize
	{
		Small = 0,
		Medium = 1,
		Large = 2
	}

	public enum Phase
	{
		Ready = 0,
		Swinging = 1,
		Extending = 2,
		Retracting = 3,
		Complete = 4
	}

	public const int GoldCount = 10;

	public const float RestLength = 24f;

	public const float MaxAngle = 65f;

	public const float HookRadius = 7f;

	public static readonly Vector2 HookOrigin = new Vector2(0f, 180f);

	public readonly Vector2[] GoldPositions = new Vector2[10];

	public readonly float[] GoldRadii = new float[10];

	public readonly GoldSize[] GoldSizes = new GoldSize[10];

	public readonly bool[] GoldActive = new bool[10];

	public readonly bool[] ItemGold = new bool[10];

	private readonly System.Random _random = new System.Random();

	private float _swingDirection = 1f;

	private float _targetLength;

	private int _targetGold = -1;

	private Vector2 _caughtOffset;

	public Phase State { get; private set; }

	public bool IsPrepared { get; private set; }

	public float Angle { get; private set; }

	public float RopeLength { get; private set; } = 24f;

	public int CaughtGoldIndex { get; private set; } = -1;

	public int RemainingGold { get; private set; }

	public int CollectedCount { get; private set; }

	public int CollectedItemCount { get; private set; }

	public GoldSize CollectedSize { get; private set; }

	public Vector2 Direction => new Vector2(Mathf.Sin(Angle * (MathF.PI / 180f)), 0f - Mathf.Cos(Angle * (MathF.PI / 180f)));

	public Vector2 HookPosition => HookOrigin + Direction * RopeLength;

	public void Reset()
	{
		Array.Clear(GoldPositions, 0, 10);
		Array.Clear(GoldRadii, 0, 10);
		Array.Clear(GoldSizes, 0, 10);
		Array.Clear(GoldActive, 0, 10);
		Array.Clear(ItemGold, 0, 10);
		State = Phase.Ready;
		IsPrepared = false;
		Angle = 0f;
		RopeLength = 24f;
		CaughtGoldIndex = -1;
		RemainingGold = 0;
		CollectedCount = 0;
		CollectedItemCount = 0;
		CollectedSize = GoldSize.Small;
		_swingDirection = 1f;
		_targetLength = 24f;
		_targetGold = -1;
		_caughtOffset = Vector2.zero;
	}

	public void Prepare(float itemChance)
	{
		if (!IsPrepared)
		{
			Reset();
			IsPrepared = true;
			RemainingGold = 10;
			for (int i = 0; i < 10; i++)
			{
				GoldActive[i] = true;
				ItemGold[i] = _random.NextDouble() < (double)Mathf.Clamp01(itemChance);
				GoldSizes[i] = ((!ItemGold[i]) ? ((GoldSize)_random.Next(3)) : GoldSize.Small);
				GoldRadii[i] = 18f + (float)GoldSizes[i] * 6f;
			}
			PlaceGold();
		}
	}

	private void PlaceGold()
	{
		float num = Mathf.Tan(MathF.PI * 13f / 36f);
		for (int i = 0; i < 32; i++)
		{
			int num2 = 0;
			for (int j = 0; j < 10; j++)
			{
				float num3 = GoldRadii[j];
				bool flag = false;
				for (int k = 0; k < 256; k++)
				{
					Vector2 vector = new Vector2(-210f + num3 + (float)_random.NextDouble() * (420f - 2f * num3), -210f + num3 + (float)_random.NextDouble() * (325f - 2f * num3));
					if (Mathf.Abs(vector.x) > (HookOrigin.y - vector.y) * num)
					{
						continue;
					}
					bool flag2 = false;
					for (int l = 0; l < j; l++)
					{
						float num4 = num3 + GoldRadii[l] + 8f;
						if ((vector - GoldPositions[l]).sqrMagnitude < num4 * num4)
						{
							flag2 = true;
							break;
						}
					}
					if (!flag2)
					{
						GoldPositions[j] = vector;
						flag = true;
						num2++;
						break;
					}
				}
				if (!flag)
				{
					break;
				}
			}
			if (num2 == 10)
			{
				return;
			}
		}
		Vector2[] array = new Vector2[12]
		{
			new Vector2(-140f, 60f),
			new Vector2(-30f, 75f),
			new Vector2(100f, 65f),
			new Vector2(165f, -25f),
			new Vector2(40f, -15f),
			new Vector2(-75f, -20f),
			new Vector2(-170f, -65f),
			new Vector2(-30f, -100f),
			new Vector2(90f, -100f),
			new Vector2(165f, -175f),
			new Vector2(30f, -175f),
			new Vector2(-115f, -165f)
		};
		float num5 = ((_random.Next(2) == 0) ? (-1f) : 1f);
		for (int m = 0; m < 10; m++)
		{
			int num6 = _random.Next(m, array.Length);
			Vector2 vector2 = array[num6];
			array[num6] = array[m];
			GoldPositions[m] = new Vector2(vector2.x * num5, vector2.y);
		}
	}

	public void Interact(float itemChance)
	{
		if (State != Phase.Extending && State != Phase.Retracting)
		{
			if (State == Phase.Complete)
			{
				Reset();
			}
			Prepare(itemChance);
			if (State == Phase.Ready)
			{
				State = Phase.Swinging;
				return;
			}
			FindTarget();
			State = Phase.Extending;
		}
	}

	private void FindTarget()
	{
		Vector2 direction = Direction;
		_targetLength = (-213f - HookOrigin.y) / direction.y;
		if (Mathf.Abs(direction.x) > 0.0001f)
		{
			_targetLength = Mathf.Min(_targetLength, 213f / Mathf.Abs(direction.x));
		}
		_targetGold = -1;
		for (int i = 0; i < 10; i++)
		{
			if (!GoldActive[i])
			{
				continue;
			}
			Vector2 lhs = GoldPositions[i] - HookOrigin;
			float num = Vector2.Dot(lhs, direction);
			float num2 = GoldRadii[i] + 7f;
			float num3 = Mathf.Max(0f, lhs.sqrMagnitude - num * num);
			if (!(num <= 0f) && !(num3 > num2 * num2))
			{
				float num4 = num - Mathf.Sqrt(num2 * num2 - num3);
				if (num4 >= 24f && num4 < _targetLength)
				{
					_targetLength = num4;
					_targetGold = i;
				}
			}
		}
	}

	public Vector2 GetGoldPosition(int index)
	{
		if (index != CaughtGoldIndex)
		{
			return GoldPositions[index];
		}
		return HookPosition + _caughtOffset;
	}

	public void Step(float deltaTime, float swingSpeed, float launchSpeed, float smallReturnSpeed, float mediumReturnSpeed, float largeReturnSpeed)
	{
		CollectedCount = 0;
		CollectedItemCount = 0;
		CollectedSize = GoldSize.Small;
		if (!IsPrepared || deltaTime <= 0f || State == Phase.Ready || State == Phase.Complete)
		{
			return;
		}
		if (State == Phase.Swinging)
		{
			Angle += _swingDirection * Mathf.Clamp(swingSpeed, 5f, 360f) * deltaTime;
			while (Angle > 65f || Angle < -65f)
			{
				if (Angle > 65f)
				{
					Angle = 130f - Angle;
					_swingDirection = -1f;
				}
				else
				{
					Angle = -130f - Angle;
					_swingDirection = 1f;
				}
			}
			return;
		}
		if (State == Phase.Extending)
		{
			float num = Mathf.Clamp(launchSpeed, 50f, 1500f);
			float num2 = (_targetLength - RopeLength) / num;
			if (deltaTime < num2)
			{
				RopeLength += num * deltaTime;
				return;
			}
			deltaTime -= num2;
			RopeLength = _targetLength;
			CaughtGoldIndex = _targetGold;
			_caughtOffset = ((CaughtGoldIndex >= 0) ? (GoldPositions[CaughtGoldIndex] - HookPosition) : Vector2.zero);
			State = Phase.Retracting;
		}
		float value = smallReturnSpeed;
		if (CaughtGoldIndex >= 0)
		{
			switch (GoldSizes[CaughtGoldIndex])
			{
			case GoldSize.Medium:
				value = mediumReturnSpeed;
				break;
			case GoldSize.Large:
				value = largeReturnSpeed;
				break;
			}
		}
		RopeLength = Mathf.Max(24f, RopeLength - Mathf.Clamp(value, 50f, 1500f) * deltaTime);
		if (!(RopeLength > 24f))
		{
			if (CaughtGoldIndex >= 0)
			{
				GoldActive[CaughtGoldIndex] = false;
				RemainingGold--;
				CollectedCount = 1;
				CollectedSize = GoldSizes[CaughtGoldIndex];
				CollectedItemCount = (ItemGold[CaughtGoldIndex] ? 1 : 0);
				ItemGold[CaughtGoldIndex] = false;
			}
			CaughtGoldIndex = -1;
			_targetGold = -1;
			_caughtOffset = Vector2.zero;
			State = ((RemainingGold != 0) ? Phase.Swinging : Phase.Complete);
		}
	}
}
