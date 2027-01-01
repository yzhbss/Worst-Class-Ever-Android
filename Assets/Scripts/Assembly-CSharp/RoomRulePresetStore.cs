using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

internal sealed class RoomRulePresetStore
{
	[Serializable]
	private sealed class PresetFile
	{
		public List<RoomRulePreset> Presets;
	}

	public const int Capacity = 20;

	private readonly string path;

	public RoomRulePresetStore(string path)
	{
		this.path = path;
	}

	public List<RoomRulePreset> Read()
	{
		string json;
		try
		{
			json = File.ReadAllText(path);
		}
		catch (FileNotFoundException)
		{
			return new List<RoomRulePreset>();
		}
		catch (DirectoryNotFoundException)
		{
			return new List<RoomRulePreset>();
		}
		List<RoomRulePreset> list = JsonUtility.FromJson<PresetFile>(json)?.Presets;
		if (list == null || list.Count > 20)
		{
			throw new InvalidDataException("房规预设文件内容无效。");
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (RoomRulePreset item in list)
		{
			if (item == null || string.IsNullOrWhiteSpace(item.Id) || string.IsNullOrWhiteSpace(item.Name) || item.Values == null || !hashSet.Add(item.Id))
			{
				throw new InvalidDataException("房规预设条目无效。");
			}
		}
		return list;
	}

	public List<RoomRulePreset> Update(Func<List<RoomRulePreset>, bool> change)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		using (File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.Write, FileShare.None))
		{
			List<RoomRulePreset> list = Read();
			if (!change(list))
			{
				return list;
			}
			if (list.Count > 20)
			{
				throw new InvalidDataException("房规预设数量超出上限。");
			}
			string sourceFileName = path + ".tmp";
			try
			{
				File.WriteAllText(sourceFileName, JsonUtility.ToJson(new PresetFile
				{
					Presets = list
				}, prettyPrint: true));
				if (File.Exists(path))
				{
					File.Replace(sourceFileName, path, null);
				}
				else
				{
					File.Move(sourceFileName, path);
				}
			}
			finally
			{
				File.Delete(sourceFileName);
			}
			return list;
		}
	}
}
