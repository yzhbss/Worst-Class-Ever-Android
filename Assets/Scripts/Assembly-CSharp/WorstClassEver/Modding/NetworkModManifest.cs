using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Mirror;

namespace WorstClassEver.Modding
{
	internal static class NetworkModManifest
	{
		private sealed class Entry
		{
			public string Id;

			public string Name;

			public string Version;

			public string Label
			{
				get
				{
					if (!(Name == Id))
					{
						return Name.Replace('\r', ' ').Replace('\n', ' ') + " (" + Id + ")";
					}
					return Id;
				}
			}
		}

		private static Entry[] GetLocalEntries()
		{
			return (from mod in ModRuntime.GetActiveNetworkMods()
				select new Entry
				{
					Id = mod.Id,
					Name = mod.Manifest.name,
					Version = Version.Parse(mod.Version).ToString()
				}).ToArray();
		}

		internal static string CreatePayload(RoomRuleSettings_S2C response)
		{
			JSONArray jSONArray = new JSONArray();
			Entry[] localEntries = GetLocalEntries();
			foreach (Entry entry in localEntries)
			{
				jSONArray.Add(new JSONObject
				{
					["id"] = entry.Id,
					["name"] = entry.Name,
					["version"] = entry.Version
				});
			}
			string text = jSONArray.ToString();
			if (Encoding.UTF8.GetByteCount(text) > 65534)
			{
				return null;
			}
			using NetworkWriterPooled networkWriterPooled = NetworkWriterPool.Get();
			response.NetworkModManifest = text;
			networkWriterPooled.WriteRoomRuleSettings(response);
			return (networkWriterPooled.Position + 2 <= NetworkMessages.MaxMessageSize(0)) ? text : null;
		}

		internal static string GetWarning(string payload)
		{
			if (payload == null)
			{
				return null;
			}
			JSONArray jSONArray;
			try
			{
				jSONArray = JSON.Parse(payload) as JSONArray;
			}
			catch (Exception)
			{
				return null;
			}
			if (jSONArray == null)
			{
				return null;
			}
			List<Entry> list = new List<Entry>(jSONArray.Count);
			Dictionary<string, Entry> hostById = new Dictionary<string, Entry>(StringComparer.Ordinal);
			foreach (JSONNode child in jSONArray.Children)
			{
				if (!(child is JSONObject) || !child["id"].IsString || !child["name"].IsString || !child["version"].IsString || !ModCatalog.IsValidId(child["id"].Value) || string.IsNullOrWhiteSpace(child["name"].Value) || child["name"].Value.Length > 128 || !Version.TryParse(child["version"].Value, out var result))
				{
					return null;
				}
				Entry entry = new Entry
				{
					Id = child["id"].Value,
					Name = child["name"].Value,
					Version = result.ToString()
				};
				if (!hostById.TryAdd(entry.Id, entry))
				{
					return null;
				}
				list.Add(entry);
			}
			Entry[] localEntries = GetLocalEntries();
			Dictionary<string, Entry> localById = localEntries.ToDictionary((Entry entry2) => entry2.Id, StringComparer.Ordinal);
			List<string> list2 = new List<string>();
			foreach (Entry item in list)
			{
				if (!localById.TryGetValue(item.Id, out var value))
				{
					list2.Add(ModText.Get("NetworkMissing", item.Label, item.Version));
				}
				else if (item.Version != value.Version)
				{
					list2.Add(ModText.Get("NetworkVersion", item.Label, item.Version, value.Version));
				}
			}
			foreach (Entry item2 in localEntries.Where((Entry entry2) => !hostById.ContainsKey(entry2.Id)))
			{
				list2.Add(ModText.Get("NetworkExtra", item2.Label, item2.Version));
			}
			IEnumerable<string> enumerable = from entry2 in list
				where localById.ContainsKey(entry2.Id)
				select entry2.Id;
			IEnumerable<string> enumerable2 = from entry2 in localEntries
				where hostById.ContainsKey(entry2.Id)
				select entry2.Id;
			if (!enumerable.SequenceEqual(enumerable2, StringComparer.Ordinal))
			{
				list2.Add(ModText.Get("NetworkOrder", string.Join(", ", enumerable), string.Join(", ", enumerable2)));
			}
			if (list2.Count != 0)
			{
				return ModText.Get("NetworkMismatch") + "\n\n" + string.Join("\n", list2);
			}
			return null;
		}
	}
}
