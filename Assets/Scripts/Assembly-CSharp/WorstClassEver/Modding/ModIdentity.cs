using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WorstClassEver.Modding
{
	public static class ModIdentity
	{
		public static string LocalFolderKey(string path)
		{
			string fileName = Path.GetFileName(path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
			if (Path.DirectorySeparatorChar != '\\')
			{
				return fileName;
			}
			return fileName.ToLowerInvariant();
		}

		public static ModInfo[] Matches(ModSelection selection, IEnumerable<ModInfo> catalog)
		{
			if (!string.IsNullOrEmpty(selection.packageKey) || selection.workshopId != 0L)
			{
				return catalog.Where((ModInfo info) => info.PackageKey == selection.Key).ToArray();
			}
			IEnumerable<ModInfo> source = catalog.Where((ModInfo info) => info.Id == selection.id);
			if (!string.IsNullOrEmpty(selection.source))
			{
				source = source.Where((ModInfo info) => info.Source == selection.source);
			}
			return source.ToArray();
		}

		public static ModSelection Selection(ModInfo info, bool enabled = false)
		{
			return new ModSelection(info.Id, enabled)
			{
				packageKey = info.PackageKey,
				source = info.Source,
				workshopId = info.WorkshopId
			};
		}
	}
}
