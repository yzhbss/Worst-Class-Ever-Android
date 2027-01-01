using System;
using System.Text.RegularExpressions;
using UnityEngine;

namespace WorstClassEver.Modding
{
	public static class ModGameVersion
	{
		public static Version Current
		{
			get
			{
				Match match = Regex.Match(((GameRoot.Inst != null) ? GameRoot.Inst.VersionID : Application.version) ?? string.Empty, "(?<![0-9.])[0-9]+\\.[0-9]+\\.[0-9]+(?![0-9.])");
				if (!match.Success)
				{
					return null;
				}
				return Parse(match.Value);
			}
		}

		public static Version Parse(string value)
		{
			value = (value ?? string.Empty).Trim();
			if (!Regex.IsMatch(value, "\\A[0-9]+\\.[0-9]+\\.[0-9]+\\z") || !Version.TryParse(value, out var result))
			{
				return null;
			}
			return result;
		}

		public static bool IsOutdated(ModInfo info)
		{
			Version version = Parse(info.Manifest?.supportedGameVersion);
			Version current = Current;
			if (version != null && current != null)
			{
				return version.CompareTo(current) < 0;
			}
			return false;
		}

		public static string Display(ModInfo info)
		{
			return Parse(info.Manifest?.supportedGameVersion)?.ToString(3) ?? ModText.Get("UnknownVersion");
		}
	}
}
