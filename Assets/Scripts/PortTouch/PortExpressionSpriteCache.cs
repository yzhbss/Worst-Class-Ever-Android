using System;
using System.Collections.Generic;
using libx;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 表情轮盘图标直载兜底。
/// Android 重建资源包后 Expression.spriteatlas 的 GetSprite 可能拿不到打包 Sprite，
/// 这里按 Manifest 中的原始 PNG 路径直接加载 Sprite（bundle 里实际是 Sprite 对象），
/// 保证轮盘扇形显示表情示范图而不是空白。
/// </summary>
public static class PortExpressionSpriteCache
{
	public static readonly string[] IconNames =
	{
		"Expression_1001", "Expression_1002", "Expression_1003", "Expression_1004",
		"Expression_2001", "Expression_2002", "Expression_2003",
		"Expression_3001", "Expression_3002", "Expression_3004", "Expression_3005",
		"Expression1", "Ellipse 3", "Vector 1"
	};

	private const string IconDir = "Assets/Pack/UI/Atlas/Views/Expression/";

	private static readonly Dictionary<string, Sprite> mCache = new Dictionary<string, Sprite>();
	private static readonly HashSet<string> mRequested = new HashSet<string>();
	private static readonly Dictionary<string, List<Action<Sprite>>> mWaiters = new Dictionary<string, List<Action<Sprite>>>();

	public static void WarmAll()
	{
		for (int i = 0; i < IconNames.Length; i++)
		{
			GetOrLoad(IconNames[i], null);
		}
	}

	public static Sprite GetOrLoad(string spriteName, Action<Sprite> onLoaded)
	{
		if (string.IsNullOrEmpty(spriteName))
		{
			return null;
		}
		Sprite cached;
		if (mCache.TryGetValue(spriteName, out cached) && cached != null)
		{
			return cached;
		}
		if (onLoaded != null)
		{
			List<Action<Sprite>> list;
			if (!mWaiters.TryGetValue(spriteName, out list))
			{
				list = new List<Action<Sprite>>();
				mWaiters[spriteName] = list;
			}
			list.Add(onLoaded);
		}
		if (mRequested.Contains(spriteName))
		{
			return null;
		}
		mRequested.Add(spriteName);
		string path = IconDir + spriteName + ".png";
		try
		{
			AssetsMgr.LoadAsync<Sprite>(path, (AssetRequest req) =>
			{
				Sprite sp = req != null ? req.asset as Sprite : null;
				if (sp == null)
				{
					Texture2D tex = req != null ? req.asset as Texture2D : null;
					if (tex != null)
					{
						try
						{
							sp = Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f));
						}
						catch
						{
							sp = null;
						}
					}
				}
				if (sp == null)
				{
					FallbackTexture(path, spriteName);
				}
				else
				{
					Deliver(spriteName, sp);
				}
			});
		}
		catch
		{
			FallbackTexture(path, spriteName);
		}
		return null;
	}

	private static void FallbackTexture(string path, string spriteName)
	{
		try
		{
			AssetsMgr.LoadAsync<Texture2D>(path, (AssetRequest req) =>
			{
				Texture2D tex = req != null ? req.asset as Texture2D : null;
				if (tex == null)
				{
					mRequested.Remove(spriteName);
					return;
				}
				try
				{
					Deliver(spriteName, Sprite.Create(tex, new Rect(0f, 0f, tex.width, tex.height), new Vector2(0.5f, 0.5f)));
				}
				catch
				{
				}
			});
		}
		catch
		{
		}
	}

	private static void Deliver(string spriteName, Sprite sprite)
	{
		if (sprite == null || string.IsNullOrEmpty(spriteName))
		{
			return;
		}
		mCache[spriteName] = sprite;
		List<Action<Sprite>> list;
		if (mWaiters.TryGetValue(spriteName, out list))
		{
			mWaiters.Remove(spriteName);
			for (int i = 0; i < list.Count; i++)
			{
				try
				{
					list[i](sprite);
				}
				catch
				{
				}
			}
		}
	}

	public static void Bind(Image image, string spriteName, Func<bool> stillValid)
	{
		if (image == null || string.IsNullOrEmpty(spriteName))
		{
			return;
		}
		Sprite cached = GetOrLoad(spriteName, (Sprite sp) =>
		{
			if (stillValid == null || stillValid())
			{
				image.sprite = sp;
			}
		});
		if (cached != null)
		{
			image.sprite = cached;
		}
	}
}
