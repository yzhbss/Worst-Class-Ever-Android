using UnityEngine;
using UnityEngine.UI;

public class ItemShortCutItem : UICtrl
{
	[SerializeField]
	private GameObject mSelectRoot;

	[SerializeField]
	private GameObject mUnSelectRoot;

	[SerializeField]
	private GameObject mDarkMask;

	[SerializeField]
	private Text mNameTxt;

	[SerializeField]
	private Image mIconImg;

	[SerializeField]
	private Image mProgress;

	[SerializeField]
	private Text mCooldownText;

	[SerializeField]
	private GameObject keyNode;

	public void Init(Sprite icon, string itemName)
	{
		mIconImg.sprite = icon;
		mIconImg.preserveAspect = true;
		mNameTxt.SetLocalizedContent(itemName);
		mIconImg.SafeSetActive(active: true);
		mNameTxt.SafeSetActive(active: true);
		keyNode.SafeSetActive(isActive: false);
		UpdateCooldown(0f, 0f);
	}

	public void UpdateCooldown(float remaining, float duration)
	{
		bool flag = remaining > 0f;
		mSelectRoot.SafeSetActive(!flag);
		mUnSelectRoot.SafeSetActive(flag);
		mDarkMask.SafeSetActive(flag);
		mProgress.SafeSetActive(flag);
		mCooldownText.SafeSetActive(flag);
		if (mProgress != null)
		{
			mProgress.fillAmount = (flag ? Mathf.Clamp01(remaining / Mathf.Max(0.1f, duration)) : 0f);
		}
		if (flag)
		{
			mCooldownText.text = Mathf.CeilToInt(remaining).ToString();
		}
	}
}
