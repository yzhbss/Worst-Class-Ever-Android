using UnityEngine;

public sealed class StudentNPCBedDrawerBehavior : StudentNPCBehaviorBase
{
	private BedComponent bed;

	private float gazeRemaining;

	private float turnSpeed;

	private Vector2 drawerOffset;

	private bool lookingAtDrawer;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.CheckDrawer;

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		bed = context.Owner.GetComponent<StudentBedComponent>()?.Bed;
		gazeRemaining = Random.Range(0.12f, 0.65f);
		lookingAtDrawer = false;
		BedComponent bedComponent = bed;
		if (bedComponent != null && bedComponent.Phase == BedPhase.HalfLying)
		{
			bed.Config.Drawer?.OpenDrawer(isLocalPlayer: false);
		}
	}

	public override void Update(float deltaTime)
	{
		if (bed == null || bed.OccupantUID != base.Context.Owner.UID || bed.Phase != BedPhase.HalfLying || base.Context.Owner.IsStun || bed.Config.drawer == null)
		{
			return;
		}
		gazeRemaining -= deltaTime;
		if (gazeRemaining <= 0f)
		{
			lookingAtDrawer = !lookingAtDrawer || Random.value < 0.7f;
			turnSpeed = Random.Range(65f, 110f);
			if (lookingAtDrawer)
			{
				drawerOffset = new Vector2(Random.Range(-0.09f, 0.09f), Random.Range(-0.04f, 0.04f));
				gazeRemaining = Random.Range(0.55f, 1.6f);
			}
			else
			{
				base.Context.RequestHeadReset(turnSpeed);
				gazeRemaining = Random.Range(0.4f, 1.2f);
			}
		}
		if (lookingAtDrawer)
		{
			Vector3 targetPosition = bed.Config.drawer.transform.position + bed.owner.transform.right * drawerOffset.x + Vector3.up * drawerOffset.y;
			RotateHeadTowards(targetPosition, turnSpeed, 70f, deltaTime);
		}
	}

	public override void Stop(bool interrupted)
	{
		if (bed != null && bed.OccupantUID == base.Context.Owner.UID)
		{
			bed.Config.Drawer?.CloseDrawer(isLocalPlayer: false);
		}
		bed = null;
		base.Stop(interrupted);
	}
}
