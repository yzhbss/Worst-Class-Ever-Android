using System.Collections.Generic;
using UnityEngine;

public class ItemShortCutItemPanel : UIPanel
{
	[SerializeField]
	private GameObject mRoot;

	[SerializeField]
	private List<ItemShortCutItem> mItemShortCutItems;

	[SerializeField]
	private Sprite balloonIcon;

	private bool opened;

	protected override void OnActive()
	{
		base.OnActive();
		if (opened)
		{
			RefreshItems();
			return;
		}
		opened = true;
		MsgCenter.Register(332, RefreshItems);
		RefreshItems();
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		if (opened)
		{
			RefreshItems();
		}
	}

	private void RefreshItems()
	{
		MouthItemUseComponent mouthItemUseComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<MouthItemUseComponent>();
		bool flag = mouthItemUseComponent != null && mouthItemUseComponent.BalloonAvailable && MonoSingletonT<InputManager>.Instance.PlayerInputContext == null;
		mRoot.SafeSetActive(flag);
		if (!flag)
		{
			return;
		}
		float duration = Mathf.Max(0f, SingletonT<RoomRuleDataManager>.Instance.GetCurrentFloatValue(ERoomRuleId.StudentQQLQCL));
		foreach (ItemShortCutItem mItemShortCutItem in mItemShortCutItems)
		{
			if (mItemShortCutItem != null)
			{
				mItemShortCutItem.UpdateCooldown(mouthItemUseComponent.BalloonCooldownRemaining, duration);
			}
		}
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		opened = false;
		MsgCenter.UnRegister(332, this);
		mRoot.SafeSetActive(isActive: false);
	}
}
