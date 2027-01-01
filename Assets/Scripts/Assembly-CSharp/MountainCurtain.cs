using System;
using UnityEngine;
using UnityEngine.UI;

internal static class MountainCurtain
{
	private static readonly Color Gold = new Color(1f, 0.79f, 0.42f);

	internal static void DrawIris(VertexHelper mesh, Rect r, float closed)
	{
		if (closed >= 1f)
		{
			Quad(mesh, r.min, r.max, Color.black, Color.black);
			return;
		}
		float num = Mathf.Min(r.width / 1920f, r.height / 1080f);
		float num2 = r.size.magnitude * 0.51f;
		float num3 = num2 * (1f - closed);
		Ring(mesh, r.center, num3, num2 + 5f, Color.black, Color.black);
		Ring(mesh, r.center, num3 - 5f * num, num3, Color.clear, Color.black);
		Ring(mesh, r.center, num3, num3 + 2f * num, Gold, Gold);
	}

	private static void Quad(VertexHelper m, Vector2 a, Vector2 b, Color first, Color last)
	{
		Strip(m, a, new Vector2(b.x, a.y), new Vector2(a.x, b.y), b, first, last);
	}

	private static void Ring(VertexHelper m, Vector2 c, float inner, float outer, Color inside, Color outside, float angle = 0f, float arc = MathF.PI * 2f)
	{
		int num = ((outer > 100f) ? 160 : 56);
		inner = Mathf.Max(0f, inner);
		Vector2 vector = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
		for (int i = 1; i <= num; i++)
		{
			float f = angle + arc * (float)i / (float)num;
			Vector2 vector2 = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
			Strip(m, c + vector * inner, c + vector * outer, c + vector2 * inner, c + vector2 * outer, inside, outside);
			vector = vector2;
		}
	}

	private static void Strip(VertexHelper m, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color x, Color y)
	{
		int currentVertCount = m.currentVertCount;
		m.AddVert(a, x, Vector2.zero);
		m.AddVert(b, y, Vector2.zero);
		m.AddVert(c, x, Vector2.zero);
		m.AddVert(d, y, Vector2.zero);
		m.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 1);
		m.AddTriangle(currentVertCount + 1, currentVertCount + 2, currentVertCount + 3);
	}
}
