using System.Globalization;

namespace UnityEngine.UI
{
	public class TextEx : Text
	{
		public string Key;

		[SerializeField]
		private string[] mDefaultArguments;

		private object[] formatArguments;

		public void SetKey(string key)
		{
			SetKey(key, null);
		}

		public void SetKey(string key, params object[] arguments)
		{
			formatArguments = arguments;
			bool flag = !string.IsNullOrEmpty(Key);
			bool flag2 = !string.IsNullOrEmpty(key);
			Key = key;
			if (base.isActiveAndEnabled)
			{
				if (flag && !flag2)
				{
					if (LocalizationMgr.IsInitialized)
					{
						SingletonT<LocalizationMgr>.Instance.UnRegister(this);
					}
				}
				else if (flag2)
				{
					SingletonT<LocalizationMgr>.Instance.Register(this);
				}
			}
			if (flag2)
			{
				SetText();
				return;
			}
			if (LocalizationMgr.IsInitialized)
			{
				SingletonT<LocalizationMgr>.Instance.ApplyLocalizedTextStyle(this, null);
			}
			text = string.Empty;
		}

		public void SetText()
		{
			if (!string.IsNullOrEmpty(Key))
			{
				LocalizationMgr instance = SingletonT<LocalizationMgr>.Instance;
				string text = instance.GetText(Key);
				object[] array = formatArguments ?? mDefaultArguments;
				text = ((array == null || array.Length == 0) ? text : string.Format(CultureInfo.CurrentCulture, text, array));
				instance.ApplyLocalizedTextStyle(this, text);
				this.text = text;
			}
		}

		protected override void OnEnable()
		{
			base.OnEnable();
			if (!string.IsNullOrEmpty(Key))
			{
				SingletonT<LocalizationMgr>.Instance.Register(this);
				SetText();
			}
		}

		protected override void OnDisable()
		{
			base.OnDisable();
			if (!string.IsNullOrEmpty(Key) && LocalizationMgr.IsInitialized)
			{
				SingletonT<LocalizationMgr>.Instance.UnRegister(this);
			}
		}
	}
}
