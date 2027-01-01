using System;
using UnityEngine;

public sealed class StudentNPCLookConveyorItemBehavior : StudentNPCBehaviorBase
{
	public enum LookMode
	{
		Random = 0,
		SweepSlots = 1,
		NearestSlot = 2,
		FollowItem = 3
	}

	[Serializable]
	public sealed class Configuration
	{
		public LookMode mode;

		[Range(0f, 90f)]
		public float maxAngle = 70f;

		[Min(0.1f)]
		public float itemDistance = 2f;

		[Min(0.1f)]
		public float slotDistance = 6f;

		[Min(1f)]
		public float turnSpeed = 100f;

		[Min(0.2f)]
		public float glanceDuration = 1f;

		[Range(0f, 5f)]
		public float noiseAngle = 0.5f;

		[Tooltip("随机微调间隔（秒），避免高频抖头。")]
		public Vector2 noiseInterval = new Vector2(0.7f, 1.4f);

		[Min(0.05f)]
		public float noiseSmoothTime = 0.3f;

		[Range(0f, 1f)]
		public float pauseChance = 0.12f;

		[Range(0f, 1f)]
		public float reverseChance = 0.08f;
	}

	private Configuration settings;

	private LookMode mode;

	private Unit target;

	private ConveyorBeltComponent belt;

	private int slot;

	private float minimumYaw;

	private float maximumYaw;

	private float sweep;

	private float sweepSign;

	private float phase;

	private float elapsed;

	private float phaseDuration;

	private float sweepSpeedScale;

	private float noiseTimer;

	private float decisionTimer;

	private float pause;

	private float reverse;

	private Vector2 noise;

	private Vector2 targetNoise;

	private Vector2 noiseVelocity;

	private bool looking = true;

	private ConveyorBeltComponent targetBelt;

	private int targetSlot;

	private ulong targetUID;

	private ulong beltUID;

	public override StudentNPCBehaviorType BehaviorType => StudentNPCBehaviorType.LookConveyorItem;

	public static Unit FindTarget(Unit npc)
	{
		int slotIndex;
		return FindNearbyBelt(npc, out slotIndex)?.owner;
	}

	internal static ConveyorBeltComponent FindNearbyBelt(Unit npc, out int slotIndex)
	{
		slotIndex = -1;
		if (npc?.transform == null || !MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return null;
		}
		Vector3 position = npc.Position;
		foreach (Unit npcConveyor in MonoSingletonT<UnitManager>.Instance.NpcConveyors)
		{
			ConveyorBeltComponent component = npcConveyor.GetComponent<ConveyorBeltComponent>();
			if (component == null)
			{
				continue;
			}
			for (int i = 0; i < component.ObservationSlotCount; i++)
			{
				if (IsNearbySlot(component, i, position))
				{
					slotIndex = i;
					return component;
				}
			}
		}
		return null;
	}

	internal static bool IsNearbySlot(ConveyorBeltComponent conveyor, int index, Vector3 origin)
	{
		if (conveyor != null && conveyor.TryGetObservationSlot(index, out var position) && Mathf.Abs(position.y - origin.y) < 2f)
		{
			return (position - origin).sqrMagnitude < 36f;
		}
		return false;
	}

	private bool IsItemInView(Unit item)
	{
		if (item?.transform != null && !item.IsDead && (item.Position - base.Context.Owner.Position).sqrMagnitude < settings.itemDistance * settings.itemDistance)
		{
			return base.Context.IsHeadTargetWithinAngle(item.Position, settings.maxAngle);
		}
		return false;
	}

	public override void Start(StudentNPCBehaviorContext context)
	{
		base.Start(context);
		settings = context.Definition.conveyorLook ?? new Configuration();
		float num = settings.slotDistance * settings.slotDistance;
		float num2 = settings.itemDistance * settings.itemDistance;
		LookMode lookMode = settings.mode;
		bool flag = lookMode == LookMode.Random || lookMode == LookMode.FollowItem;
		foreach (Unit npcConveyor in MonoSingletonT<UnitManager>.Instance.NpcConveyors)
		{
			ConveyorBeltComponent conveyorBeltComponent = npcConveyor?.GetComponent<ConveyorBeltComponent>();
			if (conveyorBeltComponent == null)
			{
				continue;
			}
			for (int i = 0; i < conveyorBeltComponent.ObservationSlotCount; i++)
			{
				Unit unit = (flag ? conveyorBeltComponent.GetObservationItem(i) : null);
				if (unit?.transform != null)
				{
					float sqrMagnitude = (unit.Position - context.Owner.Position).sqrMagnitude;
					if (!unit.IsDead && sqrMagnitude < num2 && context.IsHeadTargetWithinAngle(unit.Position, settings.maxAngle))
					{
						num2 = sqrMagnitude;
						target = unit;
						targetUID = unit.UID;
						targetBelt = conveyorBeltComponent;
						targetSlot = i;
					}
				}
				if (conveyorBeltComponent.TryGetObservationSlot(i, out var position) && !(Mathf.Abs(position.y - context.Owner.Position.y) >= 2f) && context.IsHeadTargetWithinAngle(position, settings.maxAngle))
				{
					float sqrMagnitude2 = (position - context.Owner.Position).sqrMagnitude;
					if (!(sqrMagnitude2 >= num))
					{
						num = sqrMagnitude2;
						belt = conveyorBeltComponent;
						slot = i;
					}
				}
			}
		}
		minimumYaw = settings.maxAngle;
		maximumYaw = 0f - settings.maxAngle;
		if (belt != null)
		{
			for (int j = 0; j < belt.ObservationSlotCount; j++)
			{
				if (belt.TryGetObservationSlot(j, out var position2) && !((position2 - context.Owner.Position).sqrMagnitude > settings.slotDistance * settings.slotDistance))
				{
					Vector3 vector = context.Owner.transform.InverseTransformDirection(position2 - context.Owner.Position);
					float num3 = Mathf.Atan2(vector.x, vector.z) * 57.29578f;
					if (!(Mathf.Abs(num3) > settings.maxAngle))
					{
						minimumYaw = Mathf.Min(minimumYaw, num3);
						maximumYaw = Mathf.Max(maximumYaw, num3);
					}
				}
			}
		}
		beltUID = belt?.owner.UID ?? 0;
		mode = ((settings.mode == LookMode.Random) ? ((LookMode)UnityEngine.Random.Range(1, (target == null) ? 3 : 4)) : settings.mode);
		sweepSign = ((UnityEngine.Random.value < 0.5f) ? 1f : (-1f));
		sweep = ((sweepSign > 0f) ? minimumYaw : maximumYaw);
		looking = true;
		phase = (elapsed = (noiseTimer = (decisionTimer = (pause = (reverse = 0f)))));
		phaseDuration = SampleGlanceDuration();
		sweepSpeedScale = 1f;
		noise = (targetNoise = (noiseVelocity = Vector2.zero));
	}

	public override void Update(float dt)
	{
		if (base.Context == null)
		{
			return;
		}
		if (mode != LookMode.FollowItem && (belt?.owner == null || belt.owner.UID != beltUID || !belt.IsActive || belt.ObservationSlotCount == 0))
		{
			base.Context.CompleteCurrentBehavior();
			return;
		}
		elapsed += dt;
		phase += dt;
		bool flag = elapsed >= Mathf.Max(0f, base.Context.Duration - 0.6f);
		Vector3 vector = ((base.Context.HeadTransform != null) ? base.Context.HeadTransform.position : (base.Context.Owner.Position + Vector3.up));
		Vector3 forward = base.Context.Owner.transform.forward;
		Vector3 vector2 = forward;
		if (!flag)
		{
			if (mode == LookMode.SweepSlots)
			{
				if (belt == null || minimumYaw > maximumYaw)
				{
					base.Context.CompleteCurrentBehavior();
					return;
				}
				decisionTimer -= dt;
				if (decisionTimer <= 0f)
				{
					decisionTimer = UnityEngine.Random.Range(0.4f, 0.8f);
					sweepSpeedScale = UnityEngine.Random.Range(0.75f, 1.25f);
					if (UnityEngine.Random.value < settings.pauseChance)
					{
						pause = UnityEngine.Random.Range(0.1f, 0.3f);
					}
					else if (UnityEngine.Random.value < settings.reverseChance)
					{
						reverse = UnityEngine.Random.Range(0.1f, 0.2f);
					}
				}
				if (pause > 0f)
				{
					pause -= dt;
				}
				else
				{
					float num = (maximumYaw - minimumYaw) / Mathf.Max(0.5f, base.Context.Duration - 0.6f);
					sweep += num * sweepSpeedScale * dt * sweepSign * ((reverse > 0f) ? (-0.5f) : 1f);
					reverse -= dt;
					sweep = Mathf.Clamp(sweep, minimumYaw, maximumYaw);
				}
				vector2 = Quaternion.AngleAxis(sweep, base.Context.Owner.transform.up) * forward;
			}
			else
			{
				if (phase >= phaseDuration)
				{
					phase = 0f;
					looking = !looking;
					phaseDuration = SampleGlanceDuration();
				}
				if (looking)
				{
					Vector3 position;
					if (mode == LookMode.FollowItem)
					{
						if (target == null || target.UID != targetUID || targetBelt?.GetObservationItem(targetSlot) != target || !IsItemInView(target))
						{
							base.Context.CompleteCurrentBehavior();
							return;
						}
						position = target.Position;
					}
					else if (belt == null || !belt.TryGetObservationSlot(slot, out position))
					{
						base.Context.CompleteCurrentBehavior();
						return;
					}
					if (!base.Context.IsHeadTargetWithinAngle(position, settings.maxAngle))
					{
						base.Context.CompleteCurrentBehavior();
						return;
					}
					vector2 = (position - vector).normalized;
				}
			}
		}
		noiseTimer -= dt;
		if (noiseTimer <= 0f)
		{
			float num2 = Mathf.Max(0.2f, Mathf.Min(settings.noiseInterval.x, settings.noiseInterval.y));
			float maxInclusive = Mathf.Max(num2, Mathf.Max(settings.noiseInterval.x, settings.noiseInterval.y));
			noiseTimer = UnityEngine.Random.Range(num2, maxInclusive);
			targetNoise = UnityEngine.Random.insideUnitCircle * Mathf.Max(0f, settings.noiseAngle);
		}
		if (flag)
		{
			targetNoise = Vector2.zero;
		}
		noise = Vector2.SmoothDamp(noise, targetNoise, ref noiseVelocity, Mathf.Max(0.05f, settings.noiseSmoothTime), float.PositiveInfinity, dt);
		vector2 = Quaternion.AngleAxis(noise.x, base.Context.Owner.transform.up) * Quaternion.AngleAxis(noise.y, base.Context.Owner.transform.right) * vector2;
		vector2 = Vector3.RotateTowards(forward, vector2, Mathf.Clamp(settings.maxAngle, 0f, 90f) * (MathF.PI / 180f), 0f);
		RotateHeadTowards(vector + vector2 * 3f, Mathf.Max(1f, settings.turnSpeed), settings.maxAngle, dt);
	}

	private float SampleGlanceDuration()
	{
		return Mathf.Max(0.2f, settings.glanceDuration * UnityEngine.Random.Range(0.5f, 1.7f));
	}

	public override void Stop(bool interrupted)
	{
		target = null;
		targetBelt = null;
		belt = null;
		base.Stop(interrupted);
	}
}
