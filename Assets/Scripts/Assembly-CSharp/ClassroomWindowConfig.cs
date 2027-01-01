using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class ClassroomWindowConfig : MonoBehaviour
{
	[Serializable]
	public class GlassRenderer
	{
		public Renderer renderer;

		[Min(0f)]
		[Tooltip("玻璃对应的材质槽，从 0 开始；不要填窗框的材质槽")]
		public int materialIndex;
	}

	public List<GlassRenderer> rendererList = new List<GlassRenderer>();

	[Tooltip("URP Lit 的 Base Map 颜色属性是 _BaseColor")]
	public string colorProperty = "_BaseColor";

	[Tooltip("正式上课时的透明度")]
	[Range(0f, 255f)]
	public int classAlpha = 180;

	[Tooltip("默认透明度，下课后恢复这个值")]
	[Range(0f, 255f)]
	public int idleAlpha = 255;
}
