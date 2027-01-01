using System;
using System.Globalization;

public static class EdgegapJson
{
	public static JSONObject Object(JSONNode node)
	{
		return (node as JSONObject) ?? throw new EdgegapApiException("INVALID_RESPONSE", 0L);
	}

	public static string String(JSONNode node, string name, int maxLength = 16384)
	{
		JSONNode jSONNode = node[name];
		if (jSONNode == null || !jSONNode.IsString || string.IsNullOrEmpty(jSONNode.Value) || jSONNode.Value.Length > maxLength)
		{
			throw new EdgegapApiException("INVALID_RESPONSE", 0L);
		}
		return jSONNode.Value;
	}

	public static long Integer(JSONNode node, string name, long minimum = 0L, long maximum = 9007199254740991L)
	{
		JSONNode jSONNode = node[name];
		if (jSONNode == null || !jSONNode.IsNumber || !long.TryParse(jSONNode.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result < minimum || result > maximum)
		{
			throw new EdgegapApiException("INVALID_RESPONSE", 0L);
		}
		return result;
	}

	public static uint UInt32(JSONNode node, string name)
	{
		return (uint)Integer(node, name, 0L, 4294967295L);
	}

	public static JSONObject Parse(string text)
	{
		try
		{
			if (string.IsNullOrEmpty(text) || text.Length > 1048576)
			{
				throw new FormatException();
			}
			return Object(JSON.Parse(text));
		}
		catch (Exception)
		{
			throw new EdgegapApiException("INVALID_RESPONSE", 0L);
		}
	}
}
