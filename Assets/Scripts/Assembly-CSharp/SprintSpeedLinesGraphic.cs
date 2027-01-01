using System;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(CanvasRenderer))]
public sealed class SprintSpeedLinesGraphic : MaskableGraphic
{
	private SprintSettings settings;

	private float opacity;

	private float clock;

	public void SetState(SprintSettings value, float alpha, float time)
	{
		settings = value;
		opacity = alpha;
		clock = time;
		SetVerticesDirty();
	}

	protected override void OnPopulateMesh(VertexHelper mesh)
	{
		mesh.Clear();
		if (settings == null || opacity <= 0f)
		{
			return;
		}
		Rect rect = base.rectTransform.rect;
		if (!(rect.width <= 1f) && !(rect.height <= 1f))
		{
			Vector2 vector = rect.size * 0.5f;
			int num = Mathf.Clamp(ConfigManager.SprintSetting.lineCount, 0, 48);
			float num2 = Mathf.Clamp(ConfigManager.SprintSetting.innerRadius, 0.45f, 0.95f);
			float b = Mathf.Max(num2 + 0.05f, ConfigManager.SprintSetting.outerRadius);
			for (int i = 0; i < num; i++)
			{
				float num3 = Mathf.Repeat((float)i * 0.618034f + 0.173f, 1f);
				float f = ((float)i + num3 * 0.4f) / (float)Mathf.Max(1, num) * MathF.PI * 2f;
				Vector2 vector2 = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
				float num4 = Mathf.Min(vector.x / Mathf.Max(0.001f, Mathf.Abs(vector2.x)), vector.y / Mathf.Max(0.001f, Mathf.Abs(vector2.y)));
				float num5 = Mathf.Repeat(num3 + clock * Mathf.Max(0f, ConfigManager.SprintSetting.lineSpeed) * (0.7f + num3 * 0.3f), 1f);
				float num6 = Mathf.Lerp(num2, b, num5);
				float num7 = Mathf.Max(0.001f, Mathf.Lerp(ConfigManager.SprintSetting.lineLength.x, ConfigManager.SprintSetting.lineLength.y, num3));
				Vector2 vector3 = rect.center + vector2 * (num4 * Mathf.Max(num2, num6 - num7));
				Vector2 vector4 = rect.center + vector2 * (num4 * num6);
				float num8 = Mathf.Max(0.0001f, ConfigManager.SprintSetting.lineWidth) * rect.height * (0.65f + num3 * 0.5f);
				float num9 = opacity * Mathf.Clamp01(num5 * 8f) * Mathf.Clamp01((1f - num5) * 6f);
				Color lineOutlineColor = settings.lineOutlineColor;
				lineOutlineColor.a *= num9;
				Color lineColor = settings.lineColor;
				lineColor.a *= num9;
				AddStreak(mesh, vector3, vector4, vector2, num8 * Mathf.Max(1f, ConfigManager.SprintSetting.lineOutlineWidth), lineOutlineColor);
				AddStreak(mesh, vector3, vector4, vector2, num8, lineColor);
				AddStreak(mesh, Vector2.Lerp(vector3, vector4, 0.25f), vector4, vector2, num8 * 0.25f, new Color(1f, 1f, 1f, lineColor.a * 0.75f));
			}
		}
	}

	private static void AddStreak(VertexHelper mesh, Vector2 start, Vector2 end, Vector2 direction, float width, Color color)
	{
		Vector2 vector = new Vector2(0f - direction.y, direction.x) * width * 0.5f;
		Vector2 vector2 = Vector2.Lerp(start, end, 0.65f);
		Color color2 = color;
		color2.a = 0f;
		int currentVertCount = mesh.currentVertCount;
		mesh.AddVert(start, color2, Vector2.zero);
		mesh.AddVert(vector2 + vector, color, Vector2.up);
		mesh.AddVert(end, color2, Vector2.one);
		mesh.AddVert(vector2 - vector, color, Vector2.right);
		mesh.AddTriangle(currentVertCount, currentVertCount + 1, currentVertCount + 2);
		mesh.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 3);
	}
}
