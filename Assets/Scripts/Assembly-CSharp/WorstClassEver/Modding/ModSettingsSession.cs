using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using UnityEngine;
using WorstClassEver.ModAPI;

namespace WorstClassEver.Modding
{
	public sealed class ModSettingsSession : IModSettings
	{
		[Serializable]
		private sealed class SavedValue
		{
			public string key;

			public string value;
		}

		[Serializable]
		private sealed class SavedSettings
		{
			public int version = 1;

			public List<SavedValue> values = new List<SavedValue>();
		}

		private readonly ModInfo info;

		private readonly string path;

		private readonly int threadId = Thread.CurrentThread.ManagedThreadId;

		private readonly Dictionary<string, ModSettingEntry> entries = new Dictionary<string, ModSettingEntry>(StringComparer.Ordinal);

		private readonly Dictionary<string, string> saved = new Dictionary<string, string>(StringComparer.Ordinal);

		private bool valid = true;

		private bool changing;

		private string readError;

		private int registrationOrder;

		public string Id => info.Id;

		public string PackageKey => info.PackageKey;

		public string Name => info.Name;

		public bool IsActive { get; private set; }

		public IReadOnlyList<ModSettingEntry> Entries => (from entry in entries.Values
			orderby entry.Definition.Order, entry.RegistrationOrder
			select entry).ToArray();

		internal ModSettingsSession(ModInfo info, string directory)
		{
			this.info = info;
			path = Path.Combine(directory, "settings.json");
			Read();
		}

		private void CheckAccess()
		{
			if (!valid || Thread.CurrentThread.ManagedThreadId != threadId || changing)
			{
				throw new InvalidOperationException("模组设置仅允许有效会话在主线程调用，且不允许在应用回调内重入修改或注册。");
			}
		}

		public IModSetting Register(ModSettingDefinition definition, Action<string> apply = null)
		{
			CheckAccess();
			ModSettingDefinition modSettingDefinition = CopyAndValidate(definition);
			if (entries.ContainsKey(modSettingDefinition.Key))
			{
				throw new ArgumentException("模组设置 Key 重复：" + modSettingDefinition.Key);
			}
			string value = modSettingDefinition.DefaultValue;
			if (saved.TryGetValue(modSettingDefinition.Key, out var value2) && TryNormalize(modSettingDefinition, value2, out var value3))
			{
				value = value3;
			}
			ModSettingEntry modSettingEntry = new ModSettingEntry(this, modSettingDefinition, value, apply, registrationOrder++);
			entries.Add(modSettingDefinition.Key, modSettingEntry);
			if (IsActive)
			{
				ModSettingsRegistry.NotifyChanged();
			}
			return modSettingEntry;
		}

		public bool Unregister(string key)
		{
			CheckAccess();
			bool num = entries.Remove(key);
			if (num && IsActive)
			{
				ModSettingsRegistry.NotifyChanged();
			}
			return num;
		}

		internal void Activate()
		{
			CheckAccess();
			IsActive = true;
		}

		internal void Invalidate()
		{
			valid = false;
			IsActive = false;
		}

		internal bool TrySet(ModSettingEntry entry, string raw, out string errorKey)
		{
			errorKey = null;
			if (!valid || !IsActive || changing || Thread.CurrentThread.ManagedThreadId != threadId || !entries.TryGetValue(entry.Definition.Key, out var value) || value != entry)
			{
				errorKey = "UI_ModSettings_Unavailable";
				return false;
			}
			if (readError != null)
			{
				errorKey = "UI_ModSettings_ReadFailed";
				return false;
			}
			if (!TryNormalize(entry.Definition, raw, out var value2))
			{
				errorKey = "UI_ModSettings_InvalidValue";
				return false;
			}
			if (value2 == entry.Value)
			{
				return true;
			}
			changing = true;
			string value3 = entry.Value;
			bool flag = saved.TryGetValue(entry.Definition.Key, out var value4);
			bool flag2 = false;
			try
			{
				entry.SetCurrent(value2);
				if (entry.Definition.ApplyMode == ModSettingApplyMode.Immediate && entry.Apply != null)
				{
					flag2 = true;
					entry.Apply(value2);
				}
				saved[entry.Definition.Key] = value2;
				Write();
				return true;
			}
			catch (Exception ex)
			{
				errorKey = "UI_ModSettings_ChangeFailed";
				entry.SetCurrent(value3);
				if (flag)
				{
					saved[entry.Definition.Key] = value4;
				}
				else
				{
					saved.Remove(entry.Definition.Key);
				}
				Debug.LogWarning("[Mods] 设置修改失败 " + Id + "/" + entry.Definition.Key + ": " + ex);
				if (flag2)
				{
					try
					{
						entry.Apply(value3);
					}
					catch (Exception ex2)
					{
						errorKey = "UI_ModSettings_RollbackFailed";
						Debug.LogError("[Mods] 设置回滚失败，需要重启恢复：" + ex2);
					}
				}
				return false;
			}
			finally
			{
				changing = false;
			}
		}

		private void Read()
		{
			if (!File.Exists(path))
			{
				return;
			}
			try
			{
				ReadFile(path);
			}
			catch (Exception ex)
			{
				Debug.LogWarning("[Mods] 设置读取失败 " + Id + ": " + ex.Message);
				try
				{
					ReadFile(path + ".bak");
				}
				catch (Exception ex2)
				{
					saved.Clear();
					readError = ex2.Message;
					Debug.LogWarning("[Mods] 设置备份读取失败 " + Id + ": " + ex2.Message);
				}
			}
		}

		private void ReadFile(string file)
		{
			SavedSettings savedSettings = JsonUtility.FromJson<SavedSettings>(File.ReadAllText(file));
			if (savedSettings == null || savedSettings.version != 1 || savedSettings.values == null)
			{
				throw new InvalidDataException("模组设置文件格式无效。");
			}
			Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
			foreach (SavedValue value in savedSettings.values)
			{
				if (value == null || string.IsNullOrEmpty(value.key) || value.value == null || dictionary.ContainsKey(value.key))
				{
					throw new InvalidDataException("模组设置存档包含无效或重复的 Key。");
				}
				dictionary.Add(value.key, value.value);
			}
			saved.Clear();
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				saved.Add(item.Key, item.Value);
			}
		}

		private void Write()
		{
			SavedSettings savedSettings = new SavedSettings();
			foreach (KeyValuePair<string, string> item in saved.OrderBy((KeyValuePair<string, string> pair) => pair.Key, StringComparer.Ordinal))
			{
				savedSettings.values.Add(new SavedValue
				{
					key = item.Key,
					value = item.Value
				});
			}
			ModConfigStore.WriteTextAtomic(path, JsonUtility.ToJson(savedSettings, prettyPrint: true));
		}

		private static ModSettingDefinition CopyAndValidate(ModSettingDefinition source)
		{
			if (source == null || string.IsNullOrEmpty(source.Key) || !Regex.IsMatch(source.Key, "\\A[A-Za-z][A-Za-z0-9_.-]*\\z") || string.IsNullOrEmpty(source.LabelKey) || !Enum.IsDefined(typeof(ModSettingType), source.Type) || !Enum.IsDefined(typeof(ModSettingApplyMode), source.ApplyMode))
			{
				throw new ArgumentException("模组设置需要有效的英文 Key、LabelKey、类型和生效方式。");
			}
			ModSettingDefinition modSettingDefinition = new ModSettingDefinition
			{
				Key = source.Key,
				LabelKey = source.LabelKey,
				DescriptionKey = source.DescriptionKey,
				Type = source.Type,
				DefaultValue = source.DefaultValue,
				Minimum = source.Minimum,
				Maximum = source.Maximum,
				Step = source.Step,
				Order = source.Order,
				ApplyMode = source.ApplyMode
			};
			if (modSettingDefinition.Type == ModSettingType.Toggle)
			{
				modSettingDefinition.Options = new ModSettingOption[2]
				{
					new ModSettingOption
					{
						Value = "true",
						LabelKey = "UI_ModSettings_On"
					},
					new ModSettingOption
					{
						Value = "false",
						LabelKey = "UI_ModSettings_Off"
					}
				};
			}
			else if (modSettingDefinition.Type == ModSettingType.Dropdown)
			{
				if (source.Options == null || source.Options.Length == 0 || source.Options.Any((ModSettingOption option) => option == null || string.IsNullOrEmpty(option.Value) || string.IsNullOrEmpty(option.LabelKey)) || source.Options.Select((ModSettingOption option) => option.Value).Distinct(StringComparer.Ordinal).Count() != source.Options.Length)
				{
					throw new ArgumentException("模组下拉设置需要非空且 Value 唯一的选项。");
				}
				modSettingDefinition.Options = source.Options.Select((ModSettingOption option) => new ModSettingOption
				{
					Value = option.Value,
					LabelKey = option.LabelKey
				}).ToArray();
			}
			else if (!IsFinite(modSettingDefinition.Minimum) || !IsFinite(modSettingDefinition.Maximum) || !IsFinite(modSettingDefinition.Step) || modSettingDefinition.Minimum >= modSettingDefinition.Maximum || modSettingDefinition.Step < 1E-06f || !IsFinite(modSettingDefinition.Maximum - modSettingDefinition.Minimum) || ((double)modSettingDefinition.Maximum - (double)modSettingDefinition.Minimum) / (double)modSettingDefinition.Step > 1000000.0 || (modSettingDefinition.Type == ModSettingType.Integer && ((double)modSettingDefinition.Minimum != Math.Truncate(modSettingDefinition.Minimum) || (double)modSettingDefinition.Maximum != Math.Truncate(modSettingDefinition.Maximum) || (double)modSettingDefinition.Step != Math.Truncate(modSettingDefinition.Step))))
			{
				throw new ArgumentException("模组数值设置范围或步长无效；最多允许一百万档。");
			}
			if (!TryNormalize(modSettingDefinition, modSettingDefinition.DefaultValue, out var value))
			{
				throw new ArgumentException("模组设置默认值无效：" + modSettingDefinition.Key);
			}
			modSettingDefinition.DefaultValue = value;
			return modSettingDefinition;
		}

		internal static bool TryNormalize(ModSettingDefinition definition, string raw, out string value)
		{
			value = null;
			if (definition.Options != null)
			{
				value = definition.Options.FirstOrDefault((ModSettingOption option) => option.Value == raw)?.Value;
				return value != null;
			}
			if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || double.IsNaN(result) || double.IsInfinity(result))
			{
				return false;
			}
			if (result <= (double)definition.Minimum)
			{
				result = definition.Minimum;
			}
			else if (result >= (double)definition.Maximum)
			{
				result = definition.Maximum;
			}
			else
			{
				double num = Math.Round((result - (double)definition.Minimum) / (double)definition.Step, MidpointRounding.AwayFromZero);
				result = Math.Max(definition.Minimum, Math.Min(definition.Maximum, (double)definition.Minimum + num * (double)definition.Step));
			}
			value = result.ToString((definition.Type == ModSettingType.Integer) ? "F0" : "0.######", CultureInfo.InvariantCulture);
			return true;
		}

		private static bool IsFinite(float value)
		{
			if (!float.IsNaN(value))
			{
				return !float.IsInfinity(value);
			}
			return false;
		}
	}
}
