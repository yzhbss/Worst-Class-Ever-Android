using System.Collections.Generic;
using UnityEngine;

public sealed class StudentNPCCheckDrawerBehavior : StudentNPCBehaviorBase
{
	private const float ItemLookSpeed = 180f;

	private const float ItemLookMaxAngle = 70f;

	private DrawerComponent drawer;

	private List<Transform> itemPositions;

	private Transform currentItemPosition;

	private float itemLookTimeRemaining;

	private bool drawerOpened;

	private bool drawerOpenAnimationStarted;

	private bool drawerIdleTriggered;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.CheckDrawer;

	internal bool IsLookingAtItem
	{
		get
		{
			if (drawerOpened)
			{
				return currentItemPosition != null;
			}
			return false;
		}
	}

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		drawerOpenAnimationStarted = false;
		drawerIdleTriggered = false;
		drawer = FindCurrentSeatDrawer();
		itemPositions = FindItemPositions();
		drawerOpened = drawer != null;
		drawer?.OpenDrawer(isLocalPlayer: false);
		base.Context.PlayTrigger("DrawerOpen");
		SelectNextItemPosition();
	}

	public override void Update(float deltaTime)
	{
		if (drawerOpened)
		{
			UpdateDrawerIdleAnimation();
			UpdateItemLooking(deltaTime);
		}
	}

	public override void Stop(bool interrupted)
	{
		if (drawerOpened)
		{
			drawer?.CloseDrawer(isLocalPlayer: false);
			if (!interrupted)
			{
				base.Context.PlayTrigger("DrawerClose");
			}
		}
		if (interrupted)
		{
			base.Context?.Animation?.ResetToSitIdleAnim();
		}
		drawer = null;
		itemPositions = null;
		currentItemPosition = null;
		itemLookTimeRemaining = 0f;
		drawerOpened = false;
		base.Stop(interrupted);
	}

	private void UpdateDrawerIdleAnimation()
	{
		Animator animator = base.Context.Animation?.animator;
		if (drawerIdleTriggered || animator == null)
		{
			return;
		}
		int layerIndex = animator.GetLayerIndex("SitAction");
		if (layerIndex >= 0)
		{
			AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(layerIndex);
			bool flag = currentAnimatorStateInfo.IsName("SitAction.DrawerOpen");
			bool flag2 = animator.IsInTransition(layerIndex);
			bool flag3 = flag2 && animator.GetNextAnimatorStateInfo(layerIndex).IsName("SitAction.DrawerOpen");
			drawerOpenAnimationStarted |= flag | flag3;
			if (!(!drawerOpenAnimationStarted | flag3) && (!flag || flag2 || !(currentAnimatorStateInfo.normalizedTime < 1f)))
			{
				drawerIdleTriggered = true;
				base.Context.PlayTrigger("DrawIdle");
			}
		}
	}

	private DrawerComponent FindCurrentSeatDrawer()
	{
		return ((base.Context?.NPC?.TargetChair)?.GetDrawerUnit())?.GetComponent<DrawerComponent>();
	}

	private List<Transform> FindItemPositions()
	{
		if (base.Context?.NPC?.TargetChair is ToiletComponent)
		{
			return null;
		}
		return drawer?.GetItemTransforms();
	}

	private void UpdateItemLooking(float deltaTime)
	{
		if (currentItemPosition != null)
		{
			RotateHeadTowards(currentItemPosition.position, 180f, 70f, deltaTime);
		}
		itemLookTimeRemaining -= deltaTime;
		if (itemLookTimeRemaining <= 0f)
		{
			SelectNextItemPosition();
		}
	}

	private void SelectNextItemPosition()
	{
		itemLookTimeRemaining = Random.Range(0.55f, 1.8f);
		if (itemPositions == null || itemPositions.Count == 0)
		{
			currentItemPosition = null;
		}
		else
		{
			currentItemPosition = itemPositions[Random.Range(0, itemPositions.Count)];
		}
	}
}
