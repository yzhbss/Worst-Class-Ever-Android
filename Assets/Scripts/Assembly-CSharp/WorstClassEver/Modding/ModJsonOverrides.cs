using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using cfg;

namespace WorstClassEver.Modding
{
	public sealed class ModJsonOverrides
	{
		public sealed class JsonFile
		{
			public string LogicalPath;

			public string FullPath;

			public string Text;

			public string ModId;

			internal JArray Rows;

			internal Dictionary<(string RowKey, string Name), string> FieldOwners;

			public bool HasContributor(string modId)
			{
				return FieldOwners?.ContainsValue(modId) ?? false;
			}
		}

		public sealed class JsonPatchField
		{
			public string LogicalPath;

			public string RowKey;

			public string Name;

			public JToken Value;

			public string Subject => LogicalPath + ((RowKey == null) ? "" : ("[" + RowKey + "]")) + "." + Name;
		}

		public const string ConfigPath = "Assets/Pack/Data/Config/";

		public const string PackagePath = "Overrides/Assets/Pack/Data/Config/";

		private const string LegacyPatchSuffix = ".patch.json";

		private static readonly Dictionary<string, Type> TableTypes = (from field in typeof(Tables).GetFields(BindingFlags.Static | BindingFlags.Public)
			where field.FieldType.GetConstructor(new Type[1] { typeof(JSONNode) }) != null
			select field).ToDictionary((FieldInfo field) => field.Name.ToLowerInvariant() + ".json", (FieldInfo field) => field.FieldType, StringComparer.Ordinal);

		private readonly Dictionary<string, JsonFile> files = new Dictionary<string, JsonFile>(StringComparer.Ordinal);

		private readonly List<string> dataNotices = new List<string>();

		public int Count => files.Count;

		public IEnumerable<JsonFile> Files => files.Values;

		public IEnumerable<string> DataNotices => dataNotices;

		private static string KeyName(string name)
		{
			switch (name)
			{
			case "tbgamesetting.json":
				return null;
			case "tbfx.json":
				return "ID";
			case "tblevelbalance.json":
				return "FloorId";
			case "tblanguage.json":
			case "tbunit.json":
				return "id";
			default:
				return "Id";
			}
		}

		public static List<JsonFile> ReadPackage(ModInfo info)
		{
			List<JsonFile> list = new List<JsonFile>();
			string path = ModCatalog.ResolvePackagePath(info.DirectoryPath, "Overrides/Assets/Pack/Data/Config/");
			if (!Directory.Exists(path))
			{
				return list;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (string item in Directory.GetFiles(path, "*.json").OrderBy((string result) => result, StringComparer.Ordinal))
			{
				string fileName = Path.GetFileName(item);
				string text = (fileName.EndsWith(".patch.json", StringComparison.Ordinal) ? (fileName.Substring(0, fileName.Length - ".patch.json".Length) + ".json") : fileName);
				if (!TableTypes.ContainsKey(text))
				{
					throw new InvalidDataException(ModText.Get("Error_JsonPath", "Overrides/Assets/Pack/Data/Config/" + fileName));
				}
				if (!hashSet.Add(text))
				{
					throw new InvalidDataException("同一个 Mod 有多份相同的配置表：" + text);
				}
				string text2 = ModCatalog.ResolvePackagePath(info.DirectoryPath, "Overrides/Assets/Pack/Data/Config/" + fileName);
				if (new FileInfo(text2).Length > 33554432)
				{
					throw new InvalidDataException(ModText.Get("Error_JsonSize", fileName));
				}
				try
				{
					string text3 = File.ReadAllText(text2);
					JArray jArray = ParseRows(text3);
					string text4 = KeyName(text);
					if (text4 == null && jArray.Count > 1)
					{
						throw new InvalidDataException("全局设置最多只能有一条记录。");
					}
					HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
					foreach (JToken item2 in jArray)
					{
						string text5 = RowKey(text, item2, text4);
						if (!hashSet2.Add(text5))
						{
							throw new InvalidDataException("记录 ID 重复：" + text5 + "。");
						}
					}
					list.Add(new JsonFile
					{
						LogicalPath = "Assets/Pack/Data/Config/" + text,
						FullPath = text2,
						Text = text3,
						ModId = info.Id,
						Rows = jArray
					});
				}
				catch (Exception ex)
				{
					throw new InvalidDataException(ModText.Get("Error_JsonDecode", text, ex.GetBaseException().Message), ex);
				}
			}
			return list;
		}

		public static JsonPatchField[] GetDeclaredPatchFields(ModInfo info)
		{
			return ReadPackage(info).SelectMany((JsonFile file) =>
			{
				string name = Path.GetFileName(file.LogicalPath);
				string keyName = KeyName(name);
				return file.Rows.SelectMany((JToken row) => from field in Changes(row, keyName)
					select new JsonPatchField
					{
						LogicalPath = file.LogicalPath,
						RowKey = RowKey(name, row, keyName),
						Name = field.Name,
						Value = field.Value
					});
			}).ToArray();
		}

		public static ModJsonOverrides Build(IEnumerable<ModInfo> orderedEnabledMods)
		{
			return Build(orderedEnabledMods, null);
		}

		public static ModJsonOverrides Build(IEnumerable<ModInfo> orderedEnabledMods, Func<ModInfo, bool> canMount, Func<string, string> readBaseTable = null)
		{
			ModJsonOverrides modJsonOverrides = new ModJsonOverrides();
			foreach (ModInfo orderedEnabledMod in orderedEnabledMods)
			{
				if (orderedEnabledMod.Missing || !string.IsNullOrEmpty(orderedEnabledMod.Error) || (canMount != null && !canMount(orderedEnabledMod)))
				{
					continue;
				}
				try
				{
					List<JsonFile> list = ReadPackage(orderedEnabledMod);
					List<JsonFile> list2 = new List<JsonFile>(list.Count);
					List<string> list3 = new List<string>();
					foreach (JsonFile item in list)
					{
						modJsonOverrides.files.TryGetValue(item.LogicalPath, out var value);
						if (ApplyEdits(item, value, readBaseTable, out var addedFields))
						{
							list2.Add(item);
						}
						if (addedFields.Count > 0)
						{
							list3.Add("[Mod:" + orderedEnabledMod.Id + "] " + orderedEnabledMod.Name + " 的 " + Path.GetFileName(item.LogicalPath) + " 新增自定义字段：" + string.Join(", ", addedFields) + "。原版配置代码不会读取这些字段。");
						}
					}
					foreach (JsonFile item2 in list2)
					{
						modJsonOverrides.files[item2.LogicalPath] = item2;
					}
					modJsonOverrides.dataNotices.AddRange(list3);
					orderedEnabledMod.JsonOverrideCount = list.Count;
				}
				catch (Exception ex)
				{
					orderedEnabledMod.Error = ex.Message;
					orderedEnabledMod.Issue = ModIssueKind.Files;
				}
			}
			return modJsonOverrides;
		}

		private static bool ApplyEdits(JsonFile file, JsonFile previous, Func<string, string> readBaseTable, out SortedSet<string> addedFields)
		{
			addedFields = new SortedSet<string>(StringComparer.Ordinal);
			if (file.Rows.Count == 0)
			{
				return false;
			}
			string name = Path.GetFileName(file.LogicalPath);
			string keyName = KeyName(name);
			string text = ((previous != null) ? null : readBaseTable?.Invoke(file.LogicalPath));
			if (previous == null && readBaseTable != null && text == null)
			{
				throw new InvalidDataException("找不到对应的原版配置表：" + name);
			}
			JArray jArray = ((previous != null) ? ((JArray)previous.Rows.DeepClone()) : ((text == null) ? new JArray() : ParseRows(text)));
			Dictionary<string, JToken> dictionary = ((keyName == null) ? null : jArray.ToDictionary((JToken row) => RowKey(name, row, keyName), StringComparer.Ordinal));
			file.FieldOwners = ((previous == null) ? new Dictionary<(string, string), string>() : new Dictionary<(string, string), string>(previous.FieldOwners));
			List<string> list = new List<string>();
			bool flag = false;
			foreach (JToken row in file.Rows)
			{
				string text2 = RowKey(name, row, keyName);
				JToken jToken = ((keyName == null) ? jArray.SingleOrDefault() : (dictionary.TryGetValue(text2, out var value) ? value : null));
				if (jToken == null)
				{
					jArray.Add(row.DeepClone());
					if (text2 != null)
					{
						list.Add(text2);
					}
					flag = true;
				}
				foreach (JProperty item in Changes(row, keyName))
				{
					if (jToken != null)
					{
						if (jToken[item.Name] == null)
						{
							addedFields.Add(item.Name);
						}
						jToken[item.Name] = item.Value.DeepClone();
					}
					file.FieldOwners[(text2, item.Name)] = file.ModId;
					flag = true;
				}
			}
			if (!flag)
			{
				return false;
			}
			file.Rows = jArray;
			file.Text = jArray.ToString();
			try
			{
				JSONNode jSONNode = JSON.Parse(file.Text);
				Activator.CreateInstance(TableTypes[name], new object[1] { jSONNode });
			}
			catch (Exception ex)
			{
				string text3 = ex.GetBaseException().Message;
				if (list.Count > 0)
				{
					text3 = "请检查新增记录 " + string.Join(", ", list.Take(4)) + " 的必填字段。" + text3;
				}
				throw new InvalidDataException(ModText.Get("Error_JsonDecode", name, text3), ex);
			}
			return true;
		}

		private static IEnumerable<JProperty> Changes(JToken row, string keyName)
		{
			return from field in row.Children<JProperty>()
				where field.Name != keyName
				select field;
		}

		private static JArray ParseRows(string text)
		{
			using JsonTextReader jsonTextReader = new JsonTextReader(new StringReader(text))
			{
				DateParseHandling = DateParseHandling.None
			};
			JArray result = JArray.Load(jsonTextReader, new JsonLoadSettings
			{
				DuplicatePropertyNameHandling = DuplicatePropertyNameHandling.Error
			});
			while (jsonTextReader.Read())
			{
				if (jsonTextReader.TokenType != JsonToken.Comment)
				{
					throw new InvalidDataException("JSON 表后有多余内容。");
				}
			}
			return result;
		}

		private static string RowKey(string name, JToken row, string keyName)
		{
			if (row.Type != JTokenType.Object)
			{
				throw new InvalidDataException("配置表的每条记录必须是对象。");
			}
			if (keyName == null)
			{
				return null;
			}
			JToken jToken = row[keyName];
			if (name == "tblanguage.json" && jToken != null && jToken.Type == JTokenType.String)
			{
				return (string?)jToken;
			}
			if (name != "tblanguage.json" && ((jToken != null && jToken.Type == JTokenType.Integer) || (jToken != null && jToken.Type == JTokenType.Float)))
			{
				double num = (double)jToken;
				if (num >= -2147483648.0 && num <= 2147483647.0 && num == Math.Truncate(num))
				{
					return ((int)num).ToString(CultureInfo.InvariantCulture);
				}
			}
			throw new InvalidDataException("记录缺少有效的 " + keyName + "。");
		}

		public bool TryRead(string logicalPath, out string text, out string modId)
		{
			if (logicalPath != null && files.TryGetValue(logicalPath.Replace('\\', '/'), out var value))
			{
				text = value.Text;
				modId = value.ModId;
				return true;
			}
			text = null;
			modId = null;
			return false;
		}
	}
}
