using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.UI;
using cfg;
using libx;

public class LocalizationMgr : SingletonT<LocalizationMgr>
{
	private sealed class FontState
	{
		public Font Original;

		public Font Applied;
	}

	private const string LocalizedFontDirectory = "Assets/Pack/UI/Font/Localization/";

	private readonly HashSet<TextEx> mTextComponents = new HashSet<TextEx>();

	private readonly HashSet<ImageEx> mImageComponents = new HashSet<ImageEx>();

	private readonly Dictionary<string, (Font Font, string Coverage)> localizedFonts = new Dictionary<string, (Font, string)>();

	private readonly List<AssetRequest> localizedFontRequests = new List<AssetRequest>();

	private readonly ConditionalWeakTable<Text, FontState> fontStates = new ConditionalWeakTable<Text, FontState>();

	private TbLanguage fallbackLanguage;

	public static bool IsInitialized { get; private set; }

	public void SetFallbackLanguage(TbLanguage table)
	{
		fallbackLanguage = table;
	}

	protected override void OnInit()
	{
		base.OnInit();
		IsInitialized = true;
		InitEvent();
	}

	public void InitEvent()
	{
		MsgCenter.Register<ESettingType, string>(1001, OnSettingChanged);
	}

	public void UnInitEvent()
	{
		MsgCenter.UnRegister(1001, this);
	}

	protected override void OnDestroy()
	{
		base.OnDestroy();
		IsInitialized = false;
		UnInitEvent();
		mTextComponents.Clear();
		mImageComponents.Clear();
		localizedFonts.Clear();
		foreach (AssetRequest localizedFontRequest in localizedFontRequests)
		{
			AssetsMgr.Unload(localizedFontRequest);
		}
		localizedFontRequests.Clear();
	}

	public void Register(TextEx textEx)
	{
		if (!(textEx == null))
		{
			mTextComponents.Add(textEx);
		}
	}

	public void UnRegister(TextEx textEx)
	{
		if (!(textEx == null))
		{
			mTextComponents.Remove(textEx);
		}
	}

	public void RegisterImage(ImageEx imageEx)
	{
		if (!(imageEx == null))
		{
			mImageComponents.Add(imageEx);
		}
	}

	public void UnRegisterImage(ImageEx imageEx)
	{
		if (!(imageEx == null))
		{
			mImageComponents.Remove(imageEx);
		}
	}

	public string GetPlayerDisplayName(ulong uid, string name)
	{
		if (!SettingManager.BlurPlayerNames)
		{
			return name;
		}
		return string.Format(GetText("UI_Player_Alias"), UnitUID.GetJoinId(uid));
	}

	public string GetText(string key)
	{
		return GetText(key, GetCurrentLanguage());
	}

	internal string GetText(string key, ELanguage language)
	{
		if (string.IsNullOrEmpty(key))
		{
			return key;
		}
		Language language2 = Tables.TbLanguage?.GetOrDefault(key) ?? fallbackLanguage?.GetOrDefault(key);
		if (language2 == null)
		{
			return key;
		}
		string text = GetTextByLanguage(language2, language);
		if (string.IsNullOrEmpty(text))
		{
			text = language2.English;
		}
		if (string.IsNullOrEmpty(text))
		{
			text = language2.Chinese;
		}
		if (!string.IsNullOrEmpty(text))
		{
			return text.Replace("\\n", "\n");
		}
		return key;
	}

	public Sprite GetSprite(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (Tables.TbLanguage == null)
		{
			return null;
		}
		Language orDefault = Tables.TbLanguage.GetOrDefault(key);
		if (orDefault == null)
		{
			DebugUtil.LogE("languageData is nil,key:" + key);
			return null;
		}
		string spriteByLanguage = GetSpriteByLanguage(orDefault, GetCurrentLanguage());
		Sprite spriteFromAtlas = SingletonT<UIManager>.Instance.GetSpriteFromAtlas(spriteByLanguage, EUIAtlasType.Language);
		if (spriteFromAtlas == null)
		{
			DebugUtil.LogE($"LocalizationMgr: Cannot find sprite for key '{key}' with language '{GetCurrentLanguage()}' at path '{spriteByLanguage}'");
		}
		return spriteFromAtlas;
	}

	private void OnSettingChanged(ESettingType type, string value)
	{
		if (type == ESettingType.Language)
		{
			RefreshAll();
		}
	}

	private void RefreshAll()
	{
		mTextComponents.RemoveWhere((TextEx textEx) => textEx == null);
		foreach (TextEx mTextComponent in mTextComponents)
		{
			mTextComponent.SetText();
		}
		mImageComponents.RemoveWhere((ImageEx imageEx) => imageEx == null);
		foreach (ImageEx mImageComponent in mImageComponents)
		{
			mImageComponent.SetImage();
		}
	}

	public ELanguage GetCurrentLanguage()
	{
		return ReadCurrentLanguage();
	}

	internal static ELanguage ReadCurrentLanguage()
	{
		if (!Application.isPlaying)
		{
			return ELanguage.zh;
		}
		if (int.TryParse(PlayerPrefs.GetString("pp_settingKey_" + 0, 0.ToString()), out var result) && Enum.IsDefined(typeof(ELanguage), result))
		{
			return (ELanguage)result;
		}
		return ELanguage.zh;
	}

	internal Font GetLocalizedFont(ELanguage language, string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		string family;
		switch (language)
		{
		case ELanguage.vi:
			family = "NotoSansExtraCondensed";
			break;
		case ELanguage.ko:
			family = "FZJTCuYuan";
			break;
		case ELanguage.th:
			family = "NotoSansThai";
			break;
		case ELanguage.hi:
			family = "NotoSansDevanagari";
			break;
		case ELanguage.en:
		case ELanguage.ru:
		case ELanguage.fr:
		case ELanguage.de:
		case ELanguage.id:
		case ELanguage.ms:
		case ELanguage.fil:
		case ELanguage.es:
		case ELanguage.ptBR:
		case ELanguage.pl:
		case ELanguage.it:
		case ELanguage.es419:
		case ELanguage.uk:
			family = "PTSansNarrow";
			break;
		default:
			return null;
		}
		(Font, string) tuple = LoadLocalizedFont(family);
		if (tuple.Item1 == null || string.IsNullOrEmpty(tuple.Item2))
		{
			return null;
		}
		foreach (char c in value)
		{
			if (!char.IsWhiteSpace(c) && !char.IsControl(c) && tuple.Item2.IndexOf(c) < 0)
			{
				return null;
			}
		}
		return tuple.Item1;
	}

	private (Font Font, string Coverage) LoadLocalizedFont(string family)
	{
		if (!localizedFonts.TryGetValue(family, out (Font, string) value))
		{
			string text = "Assets/Pack/UI/Font/Localization/" + family;
			value = ((!(family == "FZJTCuYuan")) ? LoadFontAsset<Font>(text + "-Regular.ttf") : LoadFontAsset<LocalizedFontReference>(text + ".asset")?.Font, LoadFontAsset<TextAsset>(text + "-Coverage.txt")?.text);
			localizedFonts.Add(family, value);
		}
		return value;
	}

	private T LoadFontAsset<T>(string path) where T : UnityEngine.Object
	{
		AssetRequest assetRequest = AssetsMgr.Load<T>(path);
		if (assetRequest != null)
		{
			localizedFontRequests.Add(assetRequest);
		}
		return assetRequest?.asset as T;
	}

	internal Font GetLanguageMenuFont()
	{
		return LoadLocalizedFont("NotoSansExtraCondensed").Font;
	}

	internal void ApplyLocalizedTextStyle(Text label, string value)
	{
		ApplyLocalizedTextStyle(label, GetCurrentLanguage(), value);
	}

	internal void ApplyLocalizedTextStyle(Text label, ELanguage language, string value)
	{
		ApplyLocalizedTextStyle(label, value, GetLocalizedFont(language, value));
	}

	internal void ApplyLocalizedTextStyle(Text label, string value, Font replacement)
	{
		if (!string.IsNullOrEmpty(value))
		{
			label.resizeTextForBestFit = false;
		}
		if (!fontStates.TryGetValue(label, out var value2))
		{
			if (replacement == null)
			{
				return;
			}
			value2 = fontStates.GetValue(label, (Text _) => new FontState());
		}
		if (value2.Applied == null || label.font != value2.Applied)
		{
			value2.Original = label.font;
		}
		value2.Applied = replacement;
		label.font = ((replacement != null) ? replacement : value2.Original);
	}

	private string GetTextByLanguage(Language languageData, ELanguage language)
	{
		return language switch
		{
			ELanguage.en => languageData.English, 
			ELanguage.ja => languageData.Japanese, 
			ELanguage.ru => languageData.Russian, 
			ELanguage.fr => languageData.French, 
			ELanguage.ko => languageData.Korean, 
			ELanguage.de => languageData.German, 
			ELanguage.zht => languageData.Tchinese, 
			ELanguage.vi => languageData.Vietnamese, 
			ELanguage.id => languageData.Indonesian, 
			ELanguage.th => languageData.Thai, 
			ELanguage.ms => languageData.Malay, 
			ELanguage.fil => languageData.Filipino, 
			ELanguage.hi => languageData.Hindi, 
			ELanguage.es => languageData.SpanishSpain, 
			ELanguage.ptBR => languageData.PortugueseBrazil, 
			ELanguage.pl => languageData.Polish, 
			ELanguage.it => languageData.Italian, 
			ELanguage.es419 => languageData.SpanishLatinAmerica, 
			ELanguage.uk => languageData.Ukrainian, 
			_ => languageData.Chinese, 
		};
	}

	private string GetSpriteByLanguage(Language languageData, ELanguage language)
	{
		return language switch
		{
			ELanguage.en => languageData.EnglishSprite, 
			ELanguage.ja => languageData.JapaneseSprite, 
			ELanguage.ru => languageData.RussianSprite, 
			ELanguage.fr => languageData.FrenchSprite, 
			ELanguage.ko => languageData.KoreanSprite, 
			ELanguage.de => languageData.GermanSprite, 
			ELanguage.zht => languageData.TchineseSprite, 
			_ => languageData.ChineseSprite, 
		};
	}
}
