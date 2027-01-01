using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.U2D;
using cfg;
using libx;

internal sealed class DoodlePropPattern
{
	private enum RewardCategory
	{
		Food = 0,
		Normal = 1,
		Powerful = 2
	}

	private Color32[] pixels;

	private readonly Sprite source;

	private readonly int[] rowTotals;

	private Texture2D iconPreview;

	internal readonly byte[] CoverageBits;

	internal readonly ushort[] InkRowBounds;

	internal readonly int TargetPixels;

	internal Texture2D PreviewTexture
	{
		get
		{
			if (source != null)
			{
				return source.texture;
			}
			if (iconPreview != null)
			{
				return iconPreview;
			}
			iconPreview = new Texture2D(768, 576, TextureFormat.RGBA32, mipChain: true);
			iconPreview.wrapMode = TextureWrapMode.Clamp;
			NativeArray<Color32> pixelData = iconPreview.GetPixelData<Color32>(0);
			for (int i = 0; i < pixels.Length; i++)
			{
				pixelData[i] = ((pixels[i].a == 0) ? new Color32(byte.MaxValue, byte.MaxValue, byte.MaxValue, byte.MaxValue) : pixels[i]);
			}
			iconPreview.Apply(updateMipmaps: true, makeNoLongerReadable: true);
			return iconPreview;
		}
	}

	internal Color32[] Pixels => pixels ?? (pixels = CopyToCanvas(source));

	internal void ReleasePreview()
	{
		if (iconPreview != null)
		{
			UnityEngine.Object.Destroy(iconPreview);
		}
	}

	internal int RevealEnd(float fill)
	{
		if (fill <= 0f)
		{
			return 0;
		}
		if (fill >= 1f)
		{
			return 442368;
		}
		int num = Mathf.CeilToInt(fill * (float)TargetPixels);
		int num2 = 0;
		int num3 = rowTotals.Length - 1;
		while (num2 < num3)
		{
			int num4 = (num2 + num3) / 2;
			if (rowTotals[num4] < num)
			{
				num2 = num4 + 1;
			}
			else
			{
				num3 = num4;
			}
		}
		return (num2 + 1) * 768;
	}

	private DoodlePropPattern(Color32[] pixels)
	{
		this.pixels = pixels;
		rowTotals = new int[576];
		for (int i = 0; i < rowTotals.Length; i++)
		{
			int num = (i + 1) * 768;
			for (int j = i * 768; j < num; j++)
			{
				if (pixels[j].a != 0)
				{
					TargetPixels++;
				}
			}
			rowTotals[i] = TargetPixels;
		}
	}

	private DoodlePropPattern(DoodleItemArtwork artwork)
	{
		source = artwork.pattern;
		CoverageBits = artwork.CoverageBits;
		InkRowBounds = artwork.InkRowBounds;
		TargetPixels = artwork.TargetPixels;
		rowTotals = artwork.RowTotals;
	}

	internal static int ChooseSubject(DoodleBrushSettings settings, ulong playerUID, int previousSubject = 0)
	{
		Texture2D previousPicture = settings.FindArtwork(previousSubject)?.painting;
		int num = settings.ChoosePrankPicture(previousPicture);
		if (num < 0 && UnityEngine.Random.Range(0, 100) < ConfigManager.GameSetting.ArtPrankPicturePercent)
		{
			return num;
		}
		int num2 = DrawRewardItem(settings, playerUID, previousSubject, previousPicture);
		if (num2 <= 0)
		{
			return num;
		}
		StudentItemWeights.RefreshRefillCooldown(playerUID, num2, "抽到画稿", allowPrepare: true);
		return num2;
	}

	private static int DrawRewardItem(DoodleBrushSettings settings, ulong playerUID, int previousSubject, Texture2D previousPicture)
	{
		RandomPool pool = Tables.TbRandomPool.GetOrDefault(settings.itemPoolID);
		if (pool == null)
		{
			return 0;
		}
		string previousIcon = ((previousSubject <= 0 || !(previousPicture == null)) ? null : Tables.TbItem.GetOrDefault(previousSubject)?.IconPath);
		IReadOnlyDictionary<int, float> foodRefillMultipliers = StudentItemWeights.GetFoodRefillMultipliers(pool, playerUID, StudentItemWeights.GetCurrentMultipliers(includePrepare: true));
		Dictionary<int, float> weights = new Dictionary<int, float>();
		if (foodRefillMultipliers != null)
		{
			foreach (KeyValuePair<int, float> item in foodRefillMultipliers)
			{
				weights.Add(item.Key, item.Value);
			}
		}
		HashSet<int> repeated = new HashSet<int>();
		Filter(pool.Pool);
		Filter(pool.Pool2);
		int num = Draw(weights);
		if (!repeated.Contains(num))
		{
			return num;
		}
		foreach (int item2 in repeated)
		{
			weights[item2] = 0f;
		}
		Dictionary<int, float> dictionary = new Dictionary<int, float>(weights);
		RewardCategory rewardCategory = ItemCategory(num);
		foreach (int item3 in pool.Pool)
		{
			if (ItemCategory(item3) != rewardCategory)
			{
				dictionary[item3] = 0f;
			}
		}
		foreach (int item4 in pool.Pool2)
		{
			if (ItemCategory(item4) != rewardCategory)
			{
				dictionary[item4] = 0f;
			}
		}
		int num2 = Draw(dictionary);
		if (num2 <= 0)
		{
			return Draw(weights);
		}
		return num2;
		int Draw(Dictionary<int, float> multipliers)
		{
			int id = pool.Id;
			IReadOnlyDictionary<int, float> weightMultipliers = multipliers;
			List<int> randomWithCfg = RandomUtil.GetRandomWithCfg(id, 1, null, null, 1f, weightMultipliers);
			randomWithCfg.RemoveAll((int key) => multipliers.TryGetValue(key, out var value) && value <= 0f);
			if (randomWithCfg.Count != 0)
			{
				return randomWithCfg[UnityEngine.Random.Range(0, randomWithCfg.Count)];
			}
			return 0;
		}
		void Filter(List<int> ids)
		{
			foreach (int id2 in ids)
			{
				Item orDefault = Tables.TbItem.GetOrDefault(id2);
				cfg.Unit orDefault2 = Tables.TbUnit.GetOrDefault(id2);
				Texture2D texture2D = settings.FindArtwork(id2)?.painting;
				if (orDefault == null || orDefault2 == null || orDefault2.Type != 6 || string.IsNullOrEmpty(orDefault2.ModelPath) || (texture2D == null && string.IsNullOrEmpty(orDefault.IconPath)))
				{
					weights[id2] = 0f;
				}
				else if (id2 == previousSubject || ((texture2D != null) ? (texture2D == previousPicture) : (orDefault.IconPath == previousIcon)))
				{
					repeated.Add(id2);
				}
			}
		}
	}

	private static RewardCategory ItemCategory(int id)
	{
		GameSetting gameSetting = ConfigManager.GameSetting;
		if (gameSetting.ItemWeightPowerfulItemIds.Contains(id))
		{
			return RewardCategory.Powerful;
		}
		if (!gameSetting.ItemWeightNormalItemIds.Contains(id))
		{
			return RewardCategory.Food;
		}
		return RewardCategory.Normal;
	}

	internal static DoodlePropPattern Load(int itemID, DoodleItemArtwork artwork)
	{
		if (itemID < 0 || artwork != null)
		{
			Sprite sprite = ((artwork != null) ? artwork.pattern : null);
			if ((object)artwork != null && artwork.RowTotals?.Length == 576)
			{
				byte[] coverageBits = artwork.CoverageBits;
				if (coverageBits != null && coverageBits.Length == 55296)
				{
					return new DoodlePropPattern(artwork);
				}
			}
			if (sprite != null && sprite.texture.isReadable && sprite.texture.format == TextureFormat.RGBA32)
			{
				return new DoodlePropPattern(CopyToCanvas(sprite));
			}
			Debug.LogError($"画板题目 {itemID} 的可涂区域需要可读的 RGBA32 Sprite");
			return null;
		}
		string text = Tables.TbItem.GetOrDefault(itemID)?.IconPath;
		if (string.IsNullOrEmpty(text))
		{
			Debug.LogError($"Item {itemID} 未配置图标名");
			return null;
		}
		AssetRequest assetRequest = AssetsMgr.Load<SpriteAtlas>("Assets/Pack/Item/ItemIcons.spriteatlasv2");
		Sprite sprite2 = null;
		try
		{
			SpriteAtlas spriteAtlas = assetRequest?.asset as SpriteAtlas;
			sprite2 = ((spriteAtlas == null) ? null : spriteAtlas.GetSprite(text));
			if (sprite2 == null || sprite2.texture == null || !sprite2.texture.isReadable || sprite2.texture.format != TextureFormat.RGBA32 || sprite2.packingRotation != SpritePackingRotation.None || (sprite2.packed && sprite2.packingMode == SpritePackingMode.Tight))
			{
				Debug.LogError($"Item {itemID} 的画板图标 {text} 无法读取，请检查精灵名及图集的 RGBA32、读写及矩形打包设置");
				return null;
			}
			return new DoodlePropPattern(CopyToCanvas(sprite2));
		}
		finally
		{
			if (sprite2 != null)
			{
				UnityEngine.Object.Destroy(sprite2);
			}
			if (assetRequest != null)
			{
				AssetsMgr.Unload(assetRequest);
			}
		}
	}

	private static Color32[] CopyToCanvas(Sprite sprite)
	{
		Color32[] array = new Color32[442368];
		Texture2D texture = sprite.texture;
		NativeArray<Color32> pixelData = texture.GetPixelData<Color32>(0);
		Rect textureRect = sprite.textureRect;
		Vector2 textureRectOffset = sprite.textureRectOffset;
		int num = Mathf.RoundToInt(textureRect.x);
		int num2 = Mathf.RoundToInt(textureRect.y);
		int num3 = Mathf.RoundToInt(textureRect.width);
		int num4 = Mathf.RoundToInt(textureRect.height);
		float num5 = Mathf.Min(768f / sprite.rect.width, 576f / sprite.rect.height);
		int num6 = Mathf.RoundToInt((768f - sprite.rect.width * num5) / 2f + textureRectOffset.x * num5);
		int num7 = Mathf.RoundToInt((576f - sprite.rect.height * num5) / 2f + textureRectOffset.y * num5);
		int num8 = Mathf.Min(576 - num7, Mathf.RoundToInt((float)num4 * num5));
		int num9 = Mathf.Min(768 - num6, Mathf.RoundToInt((float)num3 * num5));
		Color32[] array2 = new Color32[num3];
		int[] array3 = new int[num9];
		for (int i = 0; i < num9; i++)
		{
			array3[i] = Mathf.Min(num3 - 1, (int)((float)i / num5));
		}
		int num10 = -1;
		for (int j = 0; j < num8; j++)
		{
			int num11 = (num2 + Mathf.Min(num4 - 1, (int)((float)j / num5))) * texture.width + num;
			int num12 = (num7 + j) * 768 + num6;
			if (num5 == 1f)
			{
				NativeArray<Color32>.Copy(pixelData, num11, array, num12, num9);
			}
			else if (num11 == num10)
			{
				Array.Copy(array, num12 - 768, array, num12, num9);
			}
			else
			{
				NativeArray<Color32>.Copy(pixelData, num11, array2, 0, num3);
				for (int k = 0; k < num9; k++)
				{
					array[num12 + k] = array2[array3[k]];
				}
			}
			num10 = num11;
		}
		return array;
	}
}
