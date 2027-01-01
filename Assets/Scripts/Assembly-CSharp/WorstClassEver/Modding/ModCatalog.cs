using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace WorstClassEver.Modding
{
	public static class ModCatalog
	{
		private static readonly Regex ValidId = new Regex("\\A[a-z0-9][a-z0-9_.-]{1,127}\\z", RegexOptions.CultureInvariant);

		public static bool IsValidId(string id)
		{
			if (!string.IsNullOrEmpty(id) && ValidId.IsMatch(id) && id != ".")
			{
				return id != "..";
			}
			return false;
		}

		public static List<ModInfo> Discover(string localDirectory, IEnumerable<ModWorkshopFolder> workshopFolders)
		{
			string localError;
			return Discover(localDirectory, workshopFolders, out localError);
		}

		public static List<ModInfo> Discover(string localDirectory, IEnumerable<ModWorkshopFolder> workshopFolders, out string localError)
		{
			List<ModInfo> list = new List<ModInfo>();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			localError = null;
			string[] source = Array.Empty<string>();
			try
			{
				Directory.CreateDirectory(localDirectory);
				source = Directory.GetDirectories(localDirectory);
			}
			catch (Exception ex)
			{
				localError = ex.Message;
			}
			foreach (string item in source.OrderBy((string p) => p, StringComparer.Ordinal))
			{
				if (File.Exists(Path.Combine(item, "mod.json")) && hashSet.Add(Path.GetFullPath(item)))
				{
					list.Add(ReadPackage(item, "本地", 0uL));
				}
			}
			if (workshopFolders != null)
			{
				foreach (ModWorkshopFolder workshopFolder in workshopFolders)
				{
					if (workshopFolder != null && !string.IsNullOrEmpty(workshopFolder.DirectoryPath))
					{
						ModInfo modInfo = ReadPackage(workshopFolder.DirectoryPath, string.IsNullOrEmpty(workshopFolder.Source) ? "创意工坊" : workshopFolder.Source, workshopFolder.PublishedFileId);
						modInfo.WorkshopInstallTime = workshopFolder.InstallTime;
						if (hashSet.Add(modInfo.DirectoryPath))
						{
							list.Add(modInfo);
						}
					}
				}
			}
			return list;
		}

		public static ModInfo ReadPackage(string directory, string source = "本地", ulong workshopId = 0uL)
		{
			ModInfo modInfo = new ModInfo
			{
				DirectoryPath = directory,
				Source = source,
				WorkshopId = workshopId,
				Issue = ModIssueKind.Files
			};
			try
			{
				modInfo.DirectoryPath = Path.GetFullPath(directory);
				CheckDirectory(modInfo.DirectoryPath);
				string text = ResolvePackagePath(modInfo.DirectoryPath, "mod.json");
				if (new FileInfo(text).Length > 65536)
				{
					throw new InvalidDataException(ModText.Get("Error_ManifestSize"));
				}
				modInfo.Manifest = JsonUtility.FromJson<ModManifest>(File.ReadAllText(text));
				ModManifest manifest = modInfo.Manifest;
				if (manifest == null || !IsValidId(manifest.id))
				{
					throw new InvalidDataException(ModText.Get("Error_ModId"));
				}
				if (string.IsNullOrWhiteSpace(manifest.name) || manifest.name.Length > 128)
				{
					throw new InvalidDataException(ModText.Get("Error_ModName"));
				}
				if (manifest.apiVersion != 1)
				{
					modInfo.Issue = ModIssueKind.ApiVersion;
					throw new InvalidDataException(ModText.Get("Error_ApiVersion"));
				}
				if (!Version.TryParse(manifest.version, out var _))
				{
					throw new InvalidDataException(ModText.Get("Error_ModVersion"));
				}
				ModDependencies.ValidateManifest(manifest);
				bool flag = !string.IsNullOrWhiteSpace(manifest.entryType);
				if (modInfo.HasCode != flag)
				{
					throw new InvalidDataException(ModText.Get("Error_EntryFields"));
				}
				if (modInfo.HasCode && !manifest.assembly.EndsWith(".dll", StringComparison.OrdinalIgnoreCase))
				{
					throw new InvalidDataException(ModText.Get("Error_AssemblyPath"));
				}
				modInfo.JsonOverrideCount = ModJsonOverrides.ReadPackage(modInfo).Count;
				if (!modInfo.HasCode && modInfo.JsonOverrideCount == 0)
				{
					throw new InvalidDataException(ModText.Get("Error_EmptyPackage", "Overrides/Assets/Pack/Data/Config/"));
				}
				foreach (string assemblyPath in GetAssemblyPaths(modInfo))
				{
					string name = AssemblyName.GetAssemblyName(assemblyPath).Name;
					if (IsReservedAssemblyName(name))
					{
						throw new InvalidDataException(ModText.Get("Error_HostAssembly", name));
					}
				}
				modInfo.Issue = ModIssueKind.None;
			}
			catch (Exception ex)
			{
				modInfo.Error = ex.Message;
			}
			if (!IsValidId(modInfo.Manifest?.id))
			{
				using SHA256 sHA = SHA256.Create();
				string text2 = BitConverter.ToString(sHA.ComputeHash(Encoding.UTF8.GetBytes(modInfo.DirectoryPath ?? directory ?? string.Empty))).Replace("-", "").Substring(0, 16)
					.ToLowerInvariant();
				string name2 = (directory ?? string.Empty).Replace('\\', '/').TrimEnd('/').Split('/')
					.LastOrDefault();
				modInfo.Manifest = new ModManifest
				{
					id = "invalid." + text2,
					name = name2
				};
			}
			return modInfo;
		}

		public static List<string> GetAssemblyPaths(ModInfo info)
		{
			if (!info.HasCode)
			{
				return new List<string>();
			}
			List<string> list = new List<string> { ResolvePackagePath(info.DirectoryPath, info.Manifest.assembly) };
			if (!File.Exists(list[0]))
			{
				throw new FileNotFoundException(ModText.Get("Error_MainDll"), list[0]);
			}
			string path = Path.Combine(info.DirectoryPath, "libs");
			if (Directory.Exists(path))
			{
				CheckDirectory(path);
				foreach (string item2 in Directory.GetFiles(path, "*.dll").OrderBy((string p) => p, StringComparer.Ordinal))
				{
					string item = ResolvePackagePath(info.DirectoryPath, "libs/" + Path.GetFileName(item2));
					list.Add(item);
				}
			}
			if (list.Count > 128)
			{
				throw new InvalidDataException(ModText.Get("Error_AssemblyCount"));
			}
			return list;
		}

		public static bool IsReservedAssemblyName(string name)
		{
			if (!name.Equals("0Harmony", StringComparison.OrdinalIgnoreCase) && !name.Equals("Mono.Cecil", StringComparison.OrdinalIgnoreCase) && !name.Equals("WorstClassEver.ModAPI", StringComparison.OrdinalIgnoreCase) && !name.Equals("mscorlib", StringComparison.OrdinalIgnoreCase) && !name.Equals("netstandard", StringComparison.OrdinalIgnoreCase) && !name.Equals("System", StringComparison.OrdinalIgnoreCase) && !name.StartsWith("System.", StringComparison.OrdinalIgnoreCase) && !name.StartsWith("Unity", StringComparison.OrdinalIgnoreCase))
			{
				return name.StartsWith("Assembly-CSharp", StringComparison.OrdinalIgnoreCase);
			}
			return true;
		}

		public static string ResolvePackagePath(string directory, string relativePath)
		{
			if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath))
			{
				throw new InvalidDataException(ModText.Get("Error_RelativePath"));
			}
			string text = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
			string fullPath = Path.GetFullPath(Path.Combine(text, relativePath));
			char directorySeparatorChar = Path.DirectorySeparatorChar;
			if (!fullPath.StartsWith(text + directorySeparatorChar, StringComparison.OrdinalIgnoreCase))
			{
				throw new InvalidDataException(ModText.Get("Error_OutsidePackage"));
			}
			string text2 = fullPath;
			while (text2 != null && !string.Equals(text2, text, StringComparison.OrdinalIgnoreCase))
			{
				if ((File.Exists(text2) || Directory.Exists(text2)) && (File.GetAttributes(text2) & FileAttributes.ReparsePoint) != 0)
				{
					throw new InvalidDataException(ModText.Get("Error_PathLink"));
				}
				text2 = Path.GetDirectoryName(text2);
			}
			return fullPath;
		}

		private static void CheckDirectory(string path)
		{
			if (!Directory.Exists(path))
			{
				throw new DirectoryNotFoundException(ModText.Get("Error_DirectoryMissing", path));
			}
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
			{
				throw new InvalidDataException(ModText.Get("Error_DirectoryLink"));
			}
		}
	}
}
