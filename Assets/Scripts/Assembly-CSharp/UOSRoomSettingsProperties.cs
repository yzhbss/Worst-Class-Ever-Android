using System.Collections.Generic;
using System.Globalization;

internal static class UOSRoomSettingsProperties
{
	internal static Dictionary<string, string> Copy(Dictionary<string, string> source)
	{
		if (source != null)
		{
			return new Dictionary<string, string>(source);
		}
		return new Dictionary<string, string>();
	}

	internal static Dictionary<string, string> Build(Dictionary<string, string> current, string roomName, int playerLimit)
	{
		Dictionary<string, string> dictionary = Copy(current);
		dictionary["roomName"] = roomName;
		dictionary["playerLimit"] = playerLimit.ToString(CultureInfo.InvariantCulture);
		return dictionary;
	}

	internal static bool Matches(Dictionary<string, string> actual, Dictionary<string, string> expected)
	{
		if (actual == null)
		{
			return expected.Count == 0;
		}
		foreach (KeyValuePair<string, string> item in expected)
		{
			if (!actual.TryGetValue(item.Key, out var value) || value != item.Value)
			{
				return false;
			}
		}
		return true;
	}
}
