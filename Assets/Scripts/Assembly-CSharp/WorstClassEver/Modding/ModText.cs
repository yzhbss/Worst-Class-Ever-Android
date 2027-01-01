using System;
using System.Globalization;
using UnityEngine;
using cfg;
using libx;

namespace WorstClassEver.Modding
{
	public static class ModText
	{
		public const string Prefix = "UI_Mod_";

		public static Func<string, string> ResolverOverride;

		public static string Key(string suffix)
		{
			if (!suffix.StartsWith("UI_Mod_", StringComparison.Ordinal))
			{
				return "UI_Mod_" + suffix;
			}
			return suffix;
		}

		public static string Get(string suffix, params object[] arguments)
		{
			string text = Key(suffix);
			string text2 = ((ResolverOverride != null) ? ResolverOverride(text) : SingletonT<LocalizationMgr>.Instance.GetText(text));
			if (arguments != null && arguments.Length != 0)
			{
				return string.Format(CultureInfo.CurrentCulture, text2, arguments);
			}
			return text2;
		}

		public static string Data(string key, string fallback)
		{
			if (string.IsNullOrEmpty(key))
			{
				return fallback;
			}
			string text = ((ResolverOverride != null) ? ResolverOverride(key) : SingletonT<LocalizationMgr>.Instance.GetText(key));
			if (!string.IsNullOrEmpty(text) && !(text == key))
			{
				return text;
			}
			return fallback;
		}

		public static void Warmup()
		{
			AssetRequest assetRequest = AssetsMgr.Load<TextAsset>("Assets/Pack/Data/Config/tblanguage.json");
			try
			{
				TextAsset textAsset = assetRequest.asset as TextAsset;
				if (textAsset != null)
				{
					SingletonT<LocalizationMgr>.Instance.SetFallbackLanguage(new TbLanguage(JSON.Parse(textAsset.text)));
				}
			}
			finally
			{
				AssetsMgr.Unload(assetRequest);
			}
		}

		[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
		private static void Reset()
		{
			ResolverOverride = null;
		}
	}
}
