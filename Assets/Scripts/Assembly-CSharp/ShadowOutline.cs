using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

[AddComponentMenu("UI/Effects/ShadowOutline")]
public class ShadowOutline : Shadow
{
	protected ShadowOutline()
	{
	}

	public override void ModifyMesh(VertexHelper vh)
	{
		if (IsActive())
		{
			List<UIVertex> list = new List<UIVertex>();
			vh.GetUIVertexStream(list);
			int num = list.Count * 9;
			if (list.Capacity < num)
			{
				list.Capacity = num;
			}
			int start = 0;
			int count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, base.effectDistance.x, base.effectDistance.y);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, base.effectDistance.x, 0f - base.effectDistance.y);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, 0f - base.effectDistance.x, base.effectDistance.y);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, 0f - base.effectDistance.x, 0f - base.effectDistance.y);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, base.effectDistance.x, 0f);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, 0f - base.effectDistance.x, 0f);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, 0f, base.effectDistance.y);
			start = count;
			count = list.Count;
			ApplyShadowZeroAlloc(list, base.effectColor, start, count, 0f, 0f - base.effectDistance.y);
			vh.Clear();
			vh.AddUIVertexTriangleStream(list);
		}
	}
}
