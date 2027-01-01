public static class RenderingLayerUtil
{
	public static readonly string[] RenderingLayerNames;

	public static bool IsHaveLayer => RenderingLayerNames.Length != 0;

	static RenderingLayerUtil()
	{
		RenderingLayerNames = typeof(ERenderingLayer).GetEnumNames();
	}
}
