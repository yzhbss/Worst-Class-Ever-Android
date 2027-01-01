using UnityEngine;

internal readonly struct CleaningDrawerArea
{
	internal readonly Vector3 Forward;

	internal readonly Vector3 Right;

	internal readonly Vector3 LeftEnd;

	private readonly float width;

	private readonly float depth;

	internal Vector3 RightEnd => LeftEnd + Right * width;

	internal bool IsValid => width > 0f;

	private CleaningDrawerArea(Vector3 forward, Vector3 right, Vector3 leftEnd, float width, float depth)
	{
		Forward = forward;
		Right = right;
		LeftEnd = leftEnd;
		this.width = width;
		this.depth = depth;
	}

	internal static CleaningDrawerArea FromColliders(Transform drawer, Vector3 closePosition, Vector3 openPosition)
	{
		Vector3 vector = Vector3.ProjectOnPlane(openPosition - closePosition, Vector3.up);
		float magnitude = vector.magnitude;
		if (magnitude <= 0.0001f)
		{
			return default;
		}
		Vector3 vector2 = vector / magnitude;
		Vector3 vector3 = Vector3.Cross(Vector3.up, vector2);
		Vector2 lhs = Vector2.positiveInfinity;
		Vector2 lhs2 = Vector2.negativeInfinity;
		BoxCollider[] components = drawer.GetComponents<BoxCollider>();
		foreach (BoxCollider boxCollider in components)
		{
			if (boxCollider.enabled && !boxCollider.isTrigger)
			{
				Vector3 vector4 = boxCollider.center - boxCollider.size * 0.5f;
				Vector3 vector5 = boxCollider.center + boxCollider.size * 0.5f;
				for (int j = 0; j < 8; j++)
				{
					Vector3 vector6 = new Vector3(((j & 1) == 0) ? vector4.x : vector5.x, ((j & 2) == 0) ? vector4.y : vector5.y, ((j & 4) == 0) ? vector4.z : vector5.z);
					Vector3 lhs3 = drawer.TransformVector(vector6);
					Vector2 rhs = new Vector2(Vector3.Dot(lhs3, vector3), Vector3.Dot(lhs3, vector2));
					lhs = Vector2.Min(lhs, rhs);
					lhs2 = Vector2.Max(lhs2, rhs);
				}
			}
		}
		if (lhs2.x <= lhs.x || lhs2.y <= lhs.y)
		{
			return default;
		}
		Vector3 leftEnd = openPosition + vector3 * lhs.x + vector2 * lhs2.y;
		return new CleaningDrawerArea(vector2, vector3, leftEnd, lhs2.x - lhs.x, magnitude + lhs2.y - lhs.y);
	}

	internal Vector3 ClosestFrontPoint(Vector3 position)
	{
		float value = Vector3.Dot(position - LeftEnd, Right);
		return LeftEnd + Right * Mathf.Clamp(value, 0f, width);
	}

	internal float Clearance(Vector3 position)
	{
		Vector3 lhs = position - LeftEnd;
		float num = Vector3.Dot(lhs, Right);
		float num2 = Vector3.Dot(lhs, Forward);
		float num3 = num - Mathf.Clamp(num, 0f, width);
		float num4 = num2 - Mathf.Clamp(num2, 0f - depth, 0f);
		return Mathf.Sqrt(num3 * num3 + num4 * num4);
	}
}
