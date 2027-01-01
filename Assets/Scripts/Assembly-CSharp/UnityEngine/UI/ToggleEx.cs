namespace UnityEngine.UI
{
	[AddComponentMenu("UI/ToggleEx", 12)]
	public class ToggleEx : Toggle
	{
		[SerializeField]
		[Tooltip("Toggle 选中时显示的对象。")]
		private GameObject mSelected;

		[SerializeField]
		[Tooltip("Toggle 未选中时显示的对象。")]
		private GameObject mUnSelected;

		protected override void OnEnable()
		{
			base.OnEnable();
			onValueChanged.AddListener(OnToggleValueChanged);
			RefreshDisplay();
		}

		protected override void OnDisable()
		{
			onValueChanged.RemoveListener(OnToggleValueChanged);
			base.OnDisable();
		}

		private void OnToggleValueChanged(bool _)
		{
			RefreshDisplay();
		}

		public void RefreshDisplay()
		{
			if (mSelected != null)
			{
				mSelected.SafeSetActive(base.isOn);
			}
			if (mUnSelected != null)
			{
				mUnSelected.SafeSetActive(!base.isOn);
			}
		}

		private void OnValidate()
		{
			RefreshDisplay();
		}
	}
}
