using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;

public static class EdgegapNetworkInfo
{
	public const string RelayIpProperty = "edgegapRelayIp";

	public const string CountryProperty = "edgegapRelayCountry";

	public static bool IsPublicIpv4(string value)
	{
		if (string.IsNullOrEmpty(value) || value.Length > 15 || !IPAddress.TryParse(value, out var address) || address.AddressFamily != AddressFamily.InterNetwork || address.ToString() != value)
		{
			return false;
		}
		byte[] addressBytes = address.GetAddressBytes();
		int num = addressBytes[0];
		int num2 = addressBytes[1];
		int num3 = addressBytes[2];
		if (num != 0 && num != 10 && num != 127 && num < 224 && (num != 100 || num2 < 64 || num2 > 127) && (num != 169 || num2 != 254) && (num != 172 || num2 < 16 || num2 > 31) && (num != 192 || num2 != 168) && (num != 192 || num2 != 0 || (num3 != 0 && num3 != 2)) && (num != 192 || num2 != 88 || num3 != 99) && (num != 198 || (num2 != 18 && num2 != 19)) && (num != 198 || num2 != 51 || num3 != 100))
		{
			if (num == 203 && num2 == 0)
			{
				return num3 != 113;
			}
			return true;
		}
		return false;
	}

	public static string CountryCode(string value)
	{
		if (value == null || value.Length != 2 || value[0] < 'A' || value[0] > 'Z' || value[1] < 'A' || value[1] > 'Z')
		{
			return string.Empty;
		}
		return value;
	}

	public static void CopyRoomProperties(JSONNode room, Dictionary<string, string> properties)
	{
		properties.Remove("edgegapRelayIp");
		properties.Remove("edgegapRelayCountry");
		if (!(room?["networkInfo"] is JSONObject jSONObject))
		{
			return;
		}
		JSONNode jSONNode = jSONObject["relayIp"];
		if (!(jSONNode == null) && jSONNode.IsString && IsPublicIpv4(jSONNode.Value))
		{
			properties["edgegapRelayIp"] = jSONNode.Value;
			JSONNode jSONNode2 = jSONObject["countryCode"];
			JSONNode jSONNode3 = jSONObject["countrySource"];
			if (jSONNode2 != null && jSONNode2.IsString && jSONNode3 != null && jSONNode3.IsString && jSONNode3.Value == "ip-geolocation")
			{
				properties["edgegapRelayCountry"] = CountryCode(jSONNode2.Value);
			}
		}
	}

	public static List<string> ReadBeaconIps(JSONNode response)
	{
		if (!(response?["beacons"] is JSONArray { Count: <=64 } jSONArray))
		{
			throw new EdgegapApiException("INVALID_BEACON_LIST", 0L);
		}
		List<string> list = new List<string>(jSONArray.Count);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (JSONNode value in jSONArray.Values)
		{
			JSONNode jSONNode = value?["ip"];
			if (jSONNode != null && jSONNode.IsString && IsPublicIpv4(jSONNode.Value) && hashSet.Add(jSONNode.Value))
			{
				list.Add(jSONNode.Value);
			}
		}
		return list;
	}
}
