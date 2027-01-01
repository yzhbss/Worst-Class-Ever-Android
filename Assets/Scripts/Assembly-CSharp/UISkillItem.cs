using UnityEngine;
using UnityEngine.UI;

public class UISkillItem : UICtrl
{
	[SerializeField]
	private GameObject mSelectRoot;

	[SerializeField]
	private GameObject mUnSelectRoot;

	[SerializeField]
	private GameObject mPassiveBg;

	[SerializeField]
	private GameObject mDarkMask;

	[SerializeField]
	private Text mNameTxt;

	[SerializeField]
	private Image mIconImg;

	[SerializeField]
	private Slider mProgress;

	public GameObject keyNode;

	[SerializeField]
	private Text mKeyText;

	private int mSlotIndex;

	public void Init(int slotIndex)
	{
		mSlotIndex = slotIndex;
		mKeyText.SetText((slotIndex + 1).ToString());
		UpdateSelectSkill(-1);
	}

	public void UpdateSelectSkill(int selectIndex)
	{
		if (selectIndex == -1)
		{
			mProgress.SafeSetActive(active: false);
			mSelectRoot.SafeSetActive(isActive: false);
			mUnSelectRoot.SafeSetActive(isActive: true);
			mNameTxt.SetActive(active: false);
		}
		else
		{
			mSelectRoot.SafeSetActive(mSlotIndex == selectIndex);
			mUnSelectRoot.SafeSetActive(mSlotIndex != selectIndex);
			mNameTxt.SetActive(mSlotIndex == selectIndex);
			mProgress.SafeSetActive(mSlotIndex == selectIndex);
		}
	}
}
