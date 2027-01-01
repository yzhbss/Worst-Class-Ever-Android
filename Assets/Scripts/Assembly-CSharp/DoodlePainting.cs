using UnityEngine;

internal sealed class DoodlePainting
{
	internal DoodleState state;

	internal DoodleCanvas homeCanvas;

	internal DoodleCanvas prankCanvas;

	internal float npcSketchSeconds;

	internal DoodleBoardComponent board;

	internal void ClearPrankCanvas()
	{
		if (prankCanvas != null)
		{
			Object.Destroy(prankCanvas.Texture);
		}
		prankCanvas = null;
	}

	internal void ClearHomeCanvas()
	{
		if (homeCanvas != null)
		{
			Object.Destroy(homeCanvas.Texture);
		}
		homeCanvas = null;
	}

	internal void ClearCanvas()
	{
		ClearHomeCanvas();
		ClearPrankCanvas();
	}
}
