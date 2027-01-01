using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace WorstClassEver.Modding
{
	public static class ModSettingsRegistry
	{
		private static readonly List<ModSettingsSession> sessions = new List<ModSettingsSession>();

		public static IReadOnlyList<ModSettingsSession> Available => sessions.Where((ModSettingsSession session) => session.IsActive && session.Entries.Count > 0).ToArray();

		public static event Action Changed;

		internal static ModSettingsSession Begin(ModInfo info, string directory)
		{
			return new ModSettingsSession(info, directory);
		}

		internal static void Publish(ModSettingsSession session)
		{
			session.Activate();
			sessions.Add(session);
			NotifyChanged();
		}

		internal static void NotifyChanged()
		{
			if (Changed == null)
			{
				return;
			}
			Delegate[] invocationList = Changed.GetInvocationList();
			for (int i = 0; i < invocationList.Length; i++)
			{
				Action action = (Action)invocationList[i];
				try
				{
					action();
				}
				catch (Exception ex)
				{
					Debug.LogWarning("[Mods] 设置变更监听失败：" + ex);
				}
			}
		}

		internal static void Clear()
		{
			foreach (ModSettingsSession session in sessions)
			{
				session.Invalidate();
			}
			sessions.Clear();
			NotifyChanged();
		}
	}
}
