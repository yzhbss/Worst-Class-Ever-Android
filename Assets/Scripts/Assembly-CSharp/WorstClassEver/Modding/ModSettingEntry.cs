using System;
using WorstClassEver.ModAPI;

namespace WorstClassEver.Modding
{
	public sealed class ModSettingEntry : IModSetting
	{
		private readonly ModSettingsSession owner;

		public ModSettingDefinition Definition { get; }

		public string Value { get; private set; }

		internal Action<string> Apply { get; }

		internal int RegistrationOrder { get; }

		internal ModSettingEntry(ModSettingsSession owner, ModSettingDefinition definition, string value, Action<string> apply, int order)
		{
			this.owner = owner;
			Definition = definition;
			Value = value;
			Apply = apply;
			RegistrationOrder = order;
		}

		internal void SetCurrent(string value)
		{
			Value = value;
		}

		public bool TrySetValue(string value, out string errorKey)
		{
			return owner.TrySet(this, value, out errorKey);
		}
	}
}
