using System;
using UnityEngine;

public sealed class BreakoutGame
{
	public const int Columns = 10;

	public const int Rows = 7;

	public const int MaxItemBricksPerRow = 2;

	public const float HalfWidth = 220f;

	public const float HalfHeight = 220f;

	public const float BrickWidth = 38f;

	public const float BrickHeight = 18f;

	public const float PaddleWidth = 80f;

	public const float PaddleHeight = 12f;

	public const float PaddleY = -185f;

	public const float BallRadius = 5f;

	public readonly bool[] Bricks = new bool[70];

	public readonly bool[] ItemBricks = new bool[70];

	private readonly System.Random _random = new System.Random();

	public Vector2 BallPosition { get; private set; }

	public Vector2 BallVelocity { get; private set; }

	public float PaddleX { get; private set; }

	public bool IsStarted { get; private set; }

	public bool IsLaunched { get; private set; }

	public bool IsFinished
	{
		get
		{
			if (IsStarted)
			{
				if (Lives > 0)
				{
					return RemainingBricks == 0;
				}
				return true;
			}
			return false;
		}
	}

	public int Lives { get; private set; }

	public int RemainingBricks { get; private set; }

	public int HitCount { get; private set; }

	public int ItemHitCount { get; private set; }

	public static Vector2 GetBrickPosition(int index)
	{
		return new Vector2(-189f + (float)(index % 10) * 42f, 160f - (float)(index / 10) * 24f);
	}

	public void Reset()
	{
		Array.Clear(Bricks, 0, Bricks.Length);
		Array.Clear(ItemBricks, 0, ItemBricks.Length);
		IsStarted = false;
		IsLaunched = false;
		Lives = 0;
		RemainingBricks = 0;
		HitCount = 0;
		ItemHitCount = 0;
		PaddleX = 0f;
		BallVelocity = Vector2.zero;
		AttachBall();
	}

	public void StartOrResume(float itemChance)
	{
		if (IsStarted && !IsFinished)
		{
			return;
		}
		Reset();
		IsStarted = true;
		Lives = 3;
		RemainingBricks = Bricks.Length;
		int[] array = new int[10];
		for (int i = 0; i < 7; i++)
		{
			int num = 0;
			for (int j = 0; j < 10; j++)
			{
				int num2 = i * 10 + j;
				Bricks[num2] = true;
				if (i < 5 && _random.NextDouble() < (double)Mathf.Clamp01(itemChance))
				{
					array[num++] = num2;
				}
			}
			for (int k = 0; k < Math.Min(2, num); k++)
			{
				int num3 = _random.Next(k, num);
				int num4 = array[num3];
				array[num3] = array[k];
				array[k] = num4;
				ItemBricks[num4] = true;
			}
		}
	}

	public void Launch(float speed)
	{
		if (IsStarted && !IsFinished && !IsLaunched)
		{
			IsLaunched = true;
			BallVelocity = new Vector2(0.35f, 1f).normalized * Mathf.Clamp(speed, 50f, 1000f);
		}
	}

	public void Step(float deltaTime, float direction, float ballSpeed, float paddleSpeed)
	{
		HitCount = 0;
		ItemHitCount = 0;
		if (!IsStarted || IsFinished || deltaTime <= 0f)
		{
			return;
		}
		float num = Mathf.Clamp(ballSpeed, 50f, 1000f);
		if (IsLaunched)
		{
			BallVelocity = BallVelocity.normalized * num;
		}
		while (deltaTime > 0f && !IsFinished)
		{
			float num2 = Mathf.Min(deltaTime, 1f / 120f);
			deltaTime -= num2;
			PaddleX = Mathf.Clamp(PaddleX + Mathf.Clamp(direction, -1f, 1f) * Mathf.Clamp(paddleSpeed, 50f, 1500f) * num2, -180f, 180f);
			if (!IsLaunched)
			{
				AttachBall();
			}
			else
			{
				MoveBall(num2, num);
			}
		}
	}

	private void AttachBall()
	{
		BallPosition = new Vector2(PaddleX, -173f);
	}

	private void MoveBall(float dt, float speed)
	{
		for (int i = 0; i < 8; i++)
		{
			if (!(dt > 0f))
			{
				break;
			}
			if (!IsLaunched)
			{
				break;
			}
			Vector2 vector = BallVelocity * dt;
			float closest = 1f;
			Vector2 normal = Vector2.zero;
			int hit = -3;
			Consider(new Rect(-240f, -260f, 20f, 500f), -1, vector, ref closest, ref normal, ref hit);
			Consider(new Rect(220f, -260f, 20f, 500f), -1, vector, ref closest, ref normal, ref hit);
			Consider(new Rect(-240f, 220f, 480f, 20f), -1, vector, ref closest, ref normal, ref hit);
			if (BallVelocity.y < 0f && BallPosition.y >= -174.01f)
			{
				Consider(new Rect(PaddleX - 40f, -191f, 80f, 12f), -2, vector, ref closest, ref normal, ref hit);
			}
			for (int j = 0; j < Bricks.Length; j++)
			{
				if (Bricks[j])
				{
					Vector2 brickPosition = GetBrickPosition(j);
					Consider(new Rect(brickPosition.x - 19f, brickPosition.y - 9f, 38f, 18f), j, vector, ref closest, ref normal, ref hit);
				}
			}
			BallPosition += vector * closest;
			if (hit == -3)
			{
				if (BallPosition.y < -225f)
				{
					Lives--;
					IsLaunched = false;
					BallVelocity = Vector2.zero;
					AttachBall();
				}
				break;
			}
			if (hit >= 0)
			{
				Bricks[hit] = false;
				RemainingBricks--;
				HitCount++;
				if (ItemBricks[hit])
				{
					ItemHitCount++;
					ItemBricks[hit] = false;
				}
				if (RemainingBricks == 0)
				{
					IsLaunched = false;
					BallVelocity = Vector2.zero;
					break;
				}
			}
			if (hit == -2)
			{
				float num = Mathf.Clamp((BallPosition.x - PaddleX) / 40f, -1f, 1f) * 0.85f;
				if (Mathf.Abs(num) < 0.12f)
				{
					num = ((BallVelocity.x < 0f) ? (-0.12f) : 0.12f);
				}
				BallVelocity = new Vector2(num, Mathf.Sqrt(1f - num * num)) * speed;
				normal = Vector2.up;
			}
			else
			{
				BallVelocity = Vector2.Reflect(BallVelocity, normal);
			}
			BallPosition += normal * 0.01f;
			dt *= 1f - closest;
		}
	}

	private void Consider(Rect rect, int index, Vector2 delta, ref float closest, ref Vector2 normal, ref int hit)
	{
		float enter = float.MinValue;
		float exit = float.MaxValue;
		Vector2 normal2 = Vector2.zero;
		if (SweepAxis(BallPosition.x, delta.x, rect.xMin - 5f, rect.xMax + 5f, Vector2.right, ref enter, ref exit, ref normal2) && SweepAxis(BallPosition.y, delta.y, rect.yMin - 5f, rect.yMax + 5f, Vector2.up, ref enter, ref exit, ref normal2) && !(enter < -1E-05f) && !(enter > closest) && !(exit < 0f))
		{
			closest = Mathf.Max(0f, enter);
			normal = normal2;
			hit = index;
		}
	}

	private static bool SweepAxis(float origin, float delta, float min, float max, Vector2 axis, ref float enter, ref float exit, ref Vector2 normal)
	{
		if (Mathf.Abs(delta) < 1E-06f)
		{
			if (origin >= min)
			{
				return origin <= max;
			}
			return false;
		}
		float num = (min - origin) / delta;
		float num2 = (max - origin) / delta;
		Vector2 vector = -axis;
		if (num > num2)
		{
			float num3 = num;
			num = num2;
			num2 = num3;
			vector = axis;
		}
		if (num > enter)
		{
			enter = num;
			normal = vector;
		}
		exit = Mathf.Min(exit, num2);
		return enter <= exit;
	}
}
