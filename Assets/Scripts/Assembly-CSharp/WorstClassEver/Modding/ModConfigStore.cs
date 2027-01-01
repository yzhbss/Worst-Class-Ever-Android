using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace WorstClassEver.Modding
{
	public static class ModConfigStore
	{
		public static ModConfiguration Read(string path, out string error)
		{
			error = null;
			if (!File.Exists(path))
			{
				return new ModConfiguration();
			}
			try
			{
				return Parse(File.ReadAllText(path));
			}
			catch (Exception ex)
			{
				error = ModText.Get("Error_ConfigRead", ex.Message);
				try
				{
					ModConfiguration result = Parse(File.ReadAllText(path + ".bak"));
					error = error + " " + ModText.Get("ConfigRecovered");
					return result;
				}
				catch
				{
					return new ModConfiguration();
				}
			}
		}

		private static ModConfiguration Parse(string json)
		{
			ModConfiguration modConfiguration = JsonUtility.FromJson<ModConfiguration>(json);
			if (modConfiguration == null || (modConfiguration.version != 1 && modConfiguration.version != 2) || modConfiguration.mods == null)
			{
				throw new InvalidDataException(ModText.Get("Error_ConfigFormat"));
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (ModSelection mod in modConfiguration.mods)
			{
				if (mod == null || !ModCatalog.IsValidId(mod.id) || !hashSet.Add(mod.Key))
				{
					throw new InvalidDataException(ModText.Get("Error_Selection"));
				}
			}
			return modConfiguration;
		}

		public static void Write(string path, ModConfiguration config)
		{
			WriteTextAtomic(path, JsonUtility.ToJson(config, prettyPrint: true));
		}

		public static void WriteTextAtomic(string path, string text)
		{
			Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
			string text2 = path + ".tmp";
			try
			{
				using (FileStream fileStream = new FileStream(text2, FileMode.Create, FileAccess.Write, FileShare.None))
				{
					using StreamWriter streamWriter = new StreamWriter(fileStream, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
					streamWriter.Write(text);
					streamWriter.Flush();
					fileStream.Flush(flushToDisk: true);
				}
				if (File.Exists(path))
				{
					File.Replace(text2, path, path + ".bak");
				}
				else
				{
					File.Move(text2, path);
				}
			}
			finally
			{
				if (File.Exists(text2))
				{
					File.Delete(text2);
				}
			}
		}
	}
}
