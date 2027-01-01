using UnityEngine;

public class PlayerRunwayComponent : UnitComponent
{
	private static readonly int RunwayHash = Animator.StringToHash("IsOnRunway");

	private AnimationComponent animationComponent;

	private PlayerSpeedBoostComponent speedBoost;

	private Transform playerTransform;

	private Vector3 checkedPosition;

	private int checkedRegionVersion = -1;

	private float nextStationaryCheck;

	public bool IsOnRunway { get; private set; }

	public float MoveSpeedMultiplier
	{
		get
		{
			if (!IsOnRunway)
			{
				return 1f;
			}
			if (!base.owner.IsTeacher)
			{
				return ConfigManager.MovementSetting.studentRunwayFactor;
			}
			return ConfigManager.MovementSetting.teacherRunwayFactor;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		checkedRegionVersion = -1;
		playerTransform = base.owner.transform;
		animationComponent = base.owner.GetComponent<AnimationComponent>();
		speedBoost = base.owner.GetComponent<PlayerSpeedBoostComponent>();
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (!base.IsActive || playerTransform == null)
		{
			return;
		}
		if (!PlaygroundComponent.HasRunway)
		{
			IsOnRunway = false;
		}
		else
		{
			Vector3 position = playerTransform.position;
			if (checkedRegionVersion != PlaygroundComponent.RegionVersion || !checkedPosition.Equals(position) || Time.time >= nextStationaryCheck)
			{
				IsOnRunway = PlaygroundComponent.IsPositionOnRunway(position);
				checkedPosition = position;
				checkedRegionVersion = PlaygroundComponent.RegionVersion;
				nextStationaryCheck = Time.time + 0.2f;
			}
		}
		int runAnimation;
		if (!IsOnRunway)
		{
			PlayerSpeedBoostComponent playerSpeedBoostComponent = speedBoost;
			runAnimation = ((playerSpeedBoostComponent != null && playerSpeedBoostComponent.ActiveBonus > 0f) ? 1 : 0);
		}
		else
		{
			runAnimation = 1;
		}
		SetRunAnimation((byte)runAnimation != 0);
	}

	private void SetRunAnimation(bool value)
	{
		if (base.owner != null && base.owner.IsStudent && !(animationComponent?.animator == null) && animationComponent.animator.GetBool(RunwayHash) != value)
		{
			animationComponent.PlayAnim(RunwayHash, ESyncAnimType.Bool, 0, 0f, value);
		}
	}

	private void ClearRunwayState()
	{
		checkedRegionVersion = -1;
		IsOnRunway = false;
		SetRunAnimation(value: false);
	}

	public override void OnResetData()
	{
		ClearRunwayState();
		base.OnResetData();
	}

	public override void OnPassive()
	{
		ClearRunwayState();
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ClearRunwayState();
		playerTransform = null;
		animationComponent = null;
		speedBoost = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		IsOnRunway = false;
		playerTransform = null;
		animationComponent = null;
		speedBoost = null;
		base.owner = null;
		base.OnRecycle();
	}
}
