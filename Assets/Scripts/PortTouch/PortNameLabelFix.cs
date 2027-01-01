using System;
using System.Reflection;
using libx;
using TMPro;
using UnityEngine;

/// <summary>
/// 头顶名称显示修复：
/// 1) 运行时清掉异常 TMP margin（学生预制体曾为 8.8，导致名字被裁切/只露半截）；
/// 2) 给动态 SDF 字体绑定原始 Kosefont-JP.ttf，使中文昵称能按需生成字形，不出现缺字/乱码。
/// </summary>
public static class PortNameLabelFix
{
	private const string FontPath = "Assets/Pack/UI/Font/Kosefont-JP.ttf";

	private static Font mSourceFont;
	private static bool mFontRequested;

	public static void Apply(TMP_Text text)
	{
		if (text == null)
		{
			return;
		}
		text.margin = new Vector4(0f, 0f, 0f, 0f);
		text.enableWordWrapping = false;
		if (mSourceFont != null)
		{
			EnsureFontAsset(GetFontAsset(text));
		}
		else if (!mFontRequested)
		{
			mFontRequested = true;
			try
			{
				AssetsMgr.LoadAsync<Font>(FontPath, (AssetRequest req) =>
				{
					Font font = req != null ? req.asset as Font : null;
					if (font == null)
					{
						return;
					}
					mSourceFont = font;
					TMP_Text[] all = Resources.FindObjectsOfTypeAll<TMP_Text>();
					for (int i = 0; i < all.Length; i++)
					{
						Apply(all[i]);
					}
				});
			}
			catch
			{
			}
		}
	}

	private static TMP_FontAsset GetFontAsset(TMP_Text text)
	{
		PropertyInfo prop = FindProperty(typeof(TMP_Text), "font");
		if (prop != null && prop.PropertyType == typeof(TMP_FontAsset))
		{
			return prop.GetValue(text, null) as TMP_FontAsset;
		}
		prop = FindProperty(typeof(TMP_Text), "fontAsset");
		if (prop != null && prop.PropertyType == typeof(TMP_FontAsset))
		{
			return prop.GetValue(text, null) as TMP_FontAsset;
		}
		FieldInfo field = FindField(typeof(TMP_Text), "m_fontAsset");
		if (field != null)
		{
			return field.GetValue(text) as TMP_FontAsset;
		}
		return null;
	}

	private static PropertyInfo FindProperty(Type type, string name)
	{
		for (Type cur = type; cur != null; cur = cur.BaseType)
		{
			PropertyInfo p = cur.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
			if (p != null)
			{
				return p;
			}
		}
		return null;
	}

	private static FieldInfo FindField(Type type, string name)
	{
		for (Type cur = type; cur != null; cur = cur.BaseType)
		{
			FieldInfo f = cur.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
			if (f != null)
			{
				return f;
			}
		}
		return null;
	}

	private static void EnsureFontAsset(TMP_FontAsset fontAsset)
	{
		if (fontAsset == null || mSourceFont == null)
		{
			return;
		}
		FieldInfo field = typeof(TMP_FontAsset).GetField("sourceFontFile", BindingFlags.Public | BindingFlags.Instance);
		if (field != null)
		{
			if (field.GetValue(fontAsset) != mSourceFont)
			{
				field.SetValue(fontAsset, mSourceFont);
			}
			return;
		}
		PropertyInfo prop = typeof(TMP_FontAsset).GetProperty("sourceFontFile", BindingFlags.Public | BindingFlags.Instance);
		if (prop != null && prop.CanWrite && prop.GetValue(fontAsset, null) != mSourceFont)
		{
			prop.SetValue(fontAsset, mSourceFont, null);
		}
	}
}
