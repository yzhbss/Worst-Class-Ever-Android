using UnityEngine;

public sealed class DoodleItemArtwork : ScriptableObject
{
	[InspectorName("线稿")]
	public Texture2D sketch;

	[InspectorName("彩稿")]
	public Texture2D painting;

	[InspectorName("笔序图")]
	public Texture2D strokeOrder;

	[InspectorName("可涂区域")]
	public Sprite pattern;

	public const int CanvasWidth = 768;

	public const int CanvasHeight = 576;

	[SerializeField]
	[HideInInspector]
	private byte[] coverageBits;

	[SerializeField]
	[HideInInspector]
	private ushort[] inkRowBounds;

	[SerializeField]
	[HideInInspector]
	private int targetPixels;

	[SerializeField]
	[HideInInspector]
	private int[] rowTotals;

	internal byte[] CoverageBits => coverageBits;

	internal ushort[] InkRowBounds => inkRowBounds;

	internal int[] RowTotals => rowTotals;

	internal int TargetPixels => targetPixels;
}
