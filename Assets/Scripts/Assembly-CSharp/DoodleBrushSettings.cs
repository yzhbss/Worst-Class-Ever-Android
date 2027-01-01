using System;
using UnityEngine;

[CreateAssetMenu(fileName = "DoodleBrushSettings", menuName = "Game/画板笔刷")]
public sealed class DoodleBrushSettings : ScriptableObject
{
	[Serializable]
	public class ItemPicture
	{
		[InspectorName("道具 ID")]
		[Min(1f)]
		public int itemID;

		[InspectorName("画稿（.paperpattern）")]
		public DoodleItemArtwork artwork;
	}

	[Header("正常画")]
	[InspectorName("主页画稿")]
	[Tooltip("首次落座时等概率抽一张，画满后从其他画稿中再抽，换座保留画稿和进度。")]
	public DoodleItemArtwork[] homePictures = Array.Empty<DoodleItemArtwork>();

	[Header("捣蛋页 · 纯捣蛋画")]
	[InspectorName("纯捣蛋画稿")]
	[Tooltip("拖入 .paperpattern 画稿，等概率抽一张，画完增加捣蛋值。")]
	public DoodleItemArtwork[] prankPictures = Array.Empty<DoodleItemArtwork>();

	[Header("捣蛋页 · 道具画")]
	[InspectorName("道具随机池 ID")]
	[Min(1f)]
	public int itemPoolID = 20004;

	[InspectorName("道具 ID 对应画稿")]
	[Tooltip("随机池抽中的道具按 ID 查找画稿，画完后抽屉生成同一 ID。未配置专用画稿时使用 Item 图标。")]
	public ItemPicture[] itemPictures = Array.Empty<ItemPicture>();

	[Header("涂色与准星")]
	[InspectorName("笔触类型")]
	[Tooltip("用于玩家在两页上的涂色。运行时可切换，已画的区域保留原笔触。")]
	public DoodleBrushStyle brushStyle;

	[InspectorName("笔刷半径（画布像素）")]
	[Range(1f, 64f)]
	[Tooltip("所有笔触共用的粗细，切换笔触类型时保持当前半径。")]
	public int radius = 22;

	[InspectorName("笔触纹理强度")]
	[Range(0f, 0.35f)]
	[Tooltip("调节油画笔的笔毛纹和彩色铅笔的排线明暗。圆头水粉笔和马克笔为实色平涂。")]
	public float bristleContrast = 0.18f;

	[InspectorName("准星移动灵敏度（画布像素/输入单位）")]
	[Min(0.1f)]
	public float cursorPixelsPerInputUnit = 8f;

	[InspectorName("鼠标绘画灵敏度倍率")]
	[Min(0.1f)]
	public float mouseSensitivityMultiplier = 1.5f;

	[InspectorName("每秒准星采样次数")]
	[Range(1f, 60f)]
	public int samplesPerSecond = 60;

	[Header("画笔音效与绘画动作速度")]
	[InspectorName("速度 0 对应的移速（画布像素/秒）")]
	[Min(0f)]
	public float audioMinSpeed;

	[InspectorName("速度 1 对应的移速（画布像素/秒）")]
	[Min(0.01f)]
	public float audioMaxSpeed = 768f;

	internal byte BrushRadius => (byte)Mathf.Clamp(radius, 1, 64);

	internal int ChooseHomePicture(int previous = 0)
	{
		return ChoosePicture(homePictures, GetHomePicture(previous)?.painting);
	}

	internal DoodleItemArtwork GetHomePicture(int id)
	{
		if (id <= 0 || homePictures == null || id > homePictures.Length)
		{
			return null;
		}
		return homePictures[id - 1];
	}

	internal DoodleItemArtwork FindArtwork(int subject)
	{
		if (subject < 0)
		{
			int num = ~subject;
			if (prankPictures == null || (uint)num >= (uint)prankPictures.Length)
			{
				return null;
			}
			return prankPictures[num];
		}
		if (subject == 0 || itemPictures == null)
		{
			return null;
		}
		ItemPicture[] array = itemPictures;
		foreach (ItemPicture itemPicture in array)
		{
			if (itemPicture != null && itemPicture.itemID == subject && itemPicture.artwork != null && itemPicture.artwork.pattern != null && itemPicture.artwork.sketch != null && itemPicture.artwork.painting != null)
			{
				return itemPicture.artwork;
			}
		}
		return null;
	}

	internal int ChoosePrankPicture(Texture2D previousPicture)
	{
		return -ChoosePicture(prankPictures, previousPicture);
	}

	private static int ChoosePicture(DoodleItemArtwork[] pictures, Texture2D previousPicture)
	{
		if (pictures == null)
		{
			return 0;
		}
		int num = 0;
		int result = 0;
		for (int i = 0; i < pictures.Length; i++)
		{
			DoodleItemArtwork doodleItemArtwork = pictures[i];
			if (!(doodleItemArtwork == null) && !(doodleItemArtwork.painting == null) && !(doodleItemArtwork.painting == previousPicture) && UnityEngine.Random.Range(0, ++num) == 0)
			{
				result = i + 1;
			}
		}
		return result;
	}

	internal float NormalizeBrushSpeed(float pixelsPerSecond)
	{
		float num = Mathf.Max(0f, audioMinSpeed);
		return Mathf.InverseLerp(num, Mathf.Max(num + 0.01f, audioMaxSpeed), pixelsPerSecond);
	}
}
